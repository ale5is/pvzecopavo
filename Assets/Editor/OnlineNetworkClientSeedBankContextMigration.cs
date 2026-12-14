using System;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class OnlineNetworkClientSeedBankContextMigration
    {
        public static void ValidateCurrentProject()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo contextField = typeof(OnlineNetworkClient).GetField(
                "seedBankNetworkContext", privateInstance);
            MethodInfo clientAwake = typeof(OnlineNetworkClient).GetMethod("Awake", privateInstance);
            MethodInfo seedBankAwake = typeof(SeedBank).GetMethod("Awake", privateInstance);
            MethodInfo seedBankOnDestroy = typeof(SeedBank).GetMethod("OnDestroy", privateInstance);

            if (contextField == null || !contextField.IsNotSerialized || clientAwake == null ||
                seedBankAwake == null || seedBankOnDestroy == null ||
                !typeof(ISeedBankNetworkContext).IsAssignableFrom(typeof(SeedBank)))
                throw new InvalidOperationException("OnlineNetworkClient/SeedBank network context contract is incomplete.");

            bool previousRunInBackground = Application.runInBackground;
            GameObject clientFirstObject = new GameObject("OnlineNetworkClient SeedBank Client First");
            GameObject bankSecondObject = new GameObject("OnlineNetworkClient SeedBank Bank Second");
            GameObject bankFirstObject = new GameObject("OnlineNetworkClient SeedBank Bank First");
            GameObject clientSecondObject = new GameObject("OnlineNetworkClient SeedBank Client Second");

            try
            {
                OnlineNetworkClient clientFirst = clientFirstObject.AddComponent<OnlineNetworkClient>();
                clientAwake.Invoke(clientFirst, null);
                SeedBank bankSecond = bankSecondObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankSecond, null);
                AssertBoundContext(contextField, clientFirst, bankSecond,
                    "OnlineNetworkClient Awake before SeedBank Awake");

                seedBankOnDestroy.Invoke(bankSecond, null);
                if (contextField.GetValue(clientFirst) != null)
                    throw new InvalidOperationException("OnlineNetworkClient retained the destroyed SeedBank context.");

                UnityEngine.Object.DestroyImmediate(bankSecondObject);
                UnityEngine.Object.DestroyImmediate(clientFirstObject);

                SeedBank bankFirst = bankFirstObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankFirst, null);
                OnlineNetworkClient clientSecond = clientSecondObject.AddComponent<OnlineNetworkClient>();
                clientAwake.Invoke(clientSecond, null);
                AssertBoundContext(contextField, clientSecond, bankFirst,
                    "SeedBank Awake before OnlineNetworkClient Awake");

                seedBankOnDestroy.Invoke(bankFirst, null);
                if (contextField.GetValue(clientSecond) != null)
                    throw new InvalidOperationException("OnlineNetworkClient did not unbind the matching SeedBank context.");

                Debug.Log("[OnlineNetworkClientSeedBankContextMigration] PASS: client network context binds in either Awake order and unbinds the matching SeedBank.");
            }
            finally
            {
                if (bankSecondObject != null) UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (clientFirstObject != null) UnityEngine.Object.DestroyImmediate(clientFirstObject);
                if (bankFirstObject != null) UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (clientSecondObject != null) UnityEngine.Object.DestroyImmediate(clientSecondObject);
                Application.runInBackground = previousRunInBackground;
            }
        }

        private static void AssertBoundContext(
            FieldInfo contextField,
            OnlineNetworkClient client,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(client), seedBank))
                throw new InvalidOperationException("SeedBank client context was not injected for " + order + ".");
        }
    }
}
