using System;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class GuestPlayerManagerSeedBankContextMigration
    {
        public static void ValidateCurrentProject()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo contextField = typeof(GuestPlayerManager).GetField(
                "seedBankContext", privateInstance);
            MethodInfo bindExisting = typeof(GuestPlayerManager).GetMethod(
                "BindExistingSeedBankContext", privateInstance);
            MethodInfo seedBankAwake = typeof(SeedBank).GetMethod("Awake", privateInstance);
            MethodInfo seedBankOnDestroy = typeof(SeedBank).GetMethod("OnDestroy", privateInstance);

            if (contextField == null || !contextField.IsNotSerialized || bindExisting == null ||
                seedBankAwake == null || seedBankOnDestroy == null ||
                !typeof(IGuestPlayerSeedBankContext).IsAssignableFrom(typeof(SeedBank)))
            {
                throw new InvalidOperationException("GuestPlayerManager/SeedBank context contract is incomplete.");
            }

            GameObject managerFirstObject = new GameObject("GuestPlayerManager SeedBank Manager First");
            GameObject bankSecondObject = new GameObject("GuestPlayerManager SeedBank Bank Second");
            GameObject bankFirstObject = new GameObject("GuestPlayerManager SeedBank Bank First");
            GameObject managerSecondObject = new GameObject("GuestPlayerManager SeedBank Manager Second");
            IGuestPlayerSeedBankContext previousContext = GuestPlayerSeedBankContextRegistry.Current;

            try
            {
                GuestPlayerSeedBankContextRegistry.Unregister(previousContext);
                GuestPlayerManager.Instance = null;
                SeedBank.Instance = null;
                GuestPlayerManager managerFirst = managerFirstObject.AddComponent<GuestPlayerManager>();
                GuestPlayerManager.Instance = managerFirst;
                bindExisting.Invoke(managerFirst, null);
                SeedBank bankSecond = bankSecondObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankSecond, null);
                if (!ReferenceEquals(GuestPlayerSeedBankContextRegistry.Current, bankSecond))
                    throw new InvalidOperationException("SeedBank did not register the guest-player context.");
                AssertBoundContext(contextField, managerFirst, bankSecond,
                    "GuestPlayerManager composition before SeedBank Awake");

                seedBankOnDestroy.Invoke(bankSecond, null);
                UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (contextField.GetValue(managerFirst) != null)
                    throw new InvalidOperationException("GuestPlayerManager retained the destroyed SeedBank context.");
                if (GuestPlayerSeedBankContextRegistry.Current != null)
                    throw new InvalidOperationException("SeedBank did not unregister the guest-player context on destruction.");

                GuestPlayerManager.Instance = null;
                SeedBank.Instance = null;
                UnityEngine.Object.DestroyImmediate(managerFirstObject);

                SeedBank bankFirst = bankFirstObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankFirst, null);
                if (!ReferenceEquals(GuestPlayerSeedBankContextRegistry.Current, bankFirst))
                    throw new InvalidOperationException("SeedBank-first Awake did not register the guest-player context.");
                GuestPlayerManager managerSecond = managerSecondObject.AddComponent<GuestPlayerManager>();
                GuestPlayerManager.Instance = managerSecond;
                bindExisting.Invoke(managerSecond, null);
                AssertBoundContext(contextField, managerSecond, bankFirst,
                    "SeedBank Awake before GuestPlayerManager composition");

                seedBankOnDestroy.Invoke(bankFirst, null);
                UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (contextField.GetValue(managerSecond) != null)
                    throw new InvalidOperationException("GuestPlayerManager did not unbind the matching SeedBank context.");

                Debug.Log("[GuestPlayerManagerSeedBankContextMigration] PASS: local guest placement and card-list context binds in either initialization order and unbinds the matching SeedBank.");
            }
            finally
            {
                GuestPlayerSeedBankContextRegistry.Unregister(GuestPlayerSeedBankContextRegistry.Current);
                if (previousContext is UnityEngine.Object previousObject && previousObject == null)
                    previousContext = null;
                if (previousContext != null)
                    GuestPlayerSeedBankContextRegistry.Register(previousContext);
                GuestPlayerManager.Instance = null;
                SeedBank.Instance = null;
                if (managerFirstObject != null) UnityEngine.Object.DestroyImmediate(managerFirstObject);
                if (bankSecondObject != null) UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (bankFirstObject != null) UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (managerSecondObject != null) UnityEngine.Object.DestroyImmediate(managerSecondObject);
            }
        }

        private static void AssertBoundContext(
            FieldInfo contextField,
            GuestPlayerManager manager,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(manager), seedBank))
                throw new InvalidOperationException("SeedBank context was not injected for " + order + ".");
        }
    }
}
