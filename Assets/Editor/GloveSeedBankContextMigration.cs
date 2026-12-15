using System;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class GloveSeedBankContextMigration
    {
        public static void ValidateCurrentProject()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo contextField = typeof(Glove).GetField("seedBankContext", privateInstance);
            MethodInfo gloveAwake = typeof(Glove).GetMethod("Awake", privateInstance);
            MethodInfo gloveOnDestroy = typeof(Glove).GetMethod("OnDestroy", privateInstance);
            MethodInfo seedBankAwake = typeof(SeedBank).GetMethod("Awake", privateInstance);
            MethodInfo seedBankOnDestroy = typeof(SeedBank).GetMethod("OnDestroy", privateInstance);

            if (contextField == null || !contextField.IsNotSerialized || gloveAwake == null ||
                gloveOnDestroy == null || seedBankAwake == null || seedBankOnDestroy == null ||
                !typeof(IGloveSeedBankContext).IsAssignableFrom(typeof(SeedBank)))
            {
                throw new InvalidOperationException("Glove/SeedBank context contract is incomplete.");
            }

            GameObject gloveFirstObject = new GameObject("Glove SeedBank Glove First");
            GameObject bankSecondObject = new GameObject("Glove SeedBank Bank Second");
            GameObject bankFirstObject = new GameObject("Glove SeedBank Bank First");
            GameObject gloveSecondObject = new GameObject("Glove SeedBank Glove Second");

            try
            {
                Glove.Instance = null;
                SeedBank.Instance = null;
                Glove gloveFirst = gloveFirstObject.AddComponent<Glove>();
                gloveAwake.Invoke(gloveFirst, null);
                SeedBank bankSecond = bankSecondObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankSecond, null);
                AssertBoundContext(contextField, gloveFirst, bankSecond,
                    "Glove Awake before SeedBank Awake");

                seedBankOnDestroy.Invoke(bankSecond, null);
                UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (contextField.GetValue(gloveFirst) != null)
                    throw new InvalidOperationException("Glove retained the destroyed SeedBank context.");

                gloveOnDestroy.Invoke(gloveFirst, null);
                UnityEngine.Object.DestroyImmediate(gloveFirstObject);

                Glove.Instance = null;
                SeedBank.Instance = null;
                SeedBank bankFirst = bankFirstObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankFirst, null);
                Glove gloveSecond = gloveSecondObject.AddComponent<Glove>();
                gloveAwake.Invoke(gloveSecond, null);
                AssertBoundContext(contextField, gloveSecond, bankFirst,
                    "SeedBank Awake before Glove Awake");

                seedBankOnDestroy.Invoke(bankFirst, null);
                UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (contextField.GetValue(gloveSecond) != null)
                    throw new InvalidOperationException("Glove did not unbind the matching SeedBank context.");

                Debug.Log("[GloveSeedBankContextMigration] PASS: Glove cancellation and plant/zombie validation context binds in either Awake order and unbinds the matching SeedBank.");
            }
            finally
            {
                Glove.Instance = null;
                SeedBank.Instance = null;
                if (gloveFirstObject != null) UnityEngine.Object.DestroyImmediate(gloveFirstObject);
                if (bankSecondObject != null) UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (bankFirstObject != null) UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (gloveSecondObject != null) UnityEngine.Object.DestroyImmediate(gloveSecondObject);
            }
        }

        private static void AssertBoundContext(
            FieldInfo contextField,
            Glove glove,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(glove), seedBank))
                throw new InvalidOperationException("SeedBank context was not injected for " + order + ".");
        }
    }
}
