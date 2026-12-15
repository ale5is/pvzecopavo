using System;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class PlantManagerSeedBankCommandContextMigration
    {
        public static void ValidateCurrentProject()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo contextField = typeof(PlantManager).GetField(
                "seedBankCommandContext", privateInstance);
            MethodInfo managerAwake = typeof(PlantManager).GetMethod("Awake", privateInstance);
            MethodInfo bindExisting = typeof(PlantManager).GetMethod(
                "BindExistingSeedBankCommandContext", privateInstance);
            MethodInfo seedBankAwake = typeof(SeedBank).GetMethod("Awake", privateInstance);
            MethodInfo seedBankOnDestroy = typeof(SeedBank).GetMethod("OnDestroy", privateInstance);

            if (contextField == null || !contextField.IsNotSerialized || managerAwake == null ||
                bindExisting == null || seedBankAwake == null || seedBankOnDestroy == null ||
                !typeof(ISeedBankCommandContext).IsAssignableFrom(typeof(SeedBank)))
            {
                throw new InvalidOperationException("PlantManager/SeedBank command context contract is incomplete.");
            }

            GameObject managerFirstObject = new GameObject("PlantManager SeedBank Manager First");
            GameObject bankSecondObject = new GameObject("PlantManager SeedBank Bank Second");
            GameObject bankFirstObject = new GameObject("PlantManager SeedBank Bank First");
            GameObject managerSecondObject = new GameObject("PlantManager SeedBank Manager Second");

            try
            {
                PlantManager.Instance = null;
                SeedBank.Instance = null;
                PlantManager managerFirst = managerFirstObject.AddComponent<PlantManager>();
                managerAwake.Invoke(managerFirst, null);
                SeedBank bankSecond = bankSecondObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankSecond, null);
                AssertBoundContext(contextField, managerFirst, bankSecond,
                    "PlantManager Awake before SeedBank Awake");

                seedBankOnDestroy.Invoke(bankSecond, null);
                UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (contextField.GetValue(managerFirst) != null)
                    throw new InvalidOperationException("PlantManager retained the destroyed SeedBank command context.");

                PlantManager.Instance = null;
                SeedBank.Instance = null;
                UnityEngine.Object.DestroyImmediate(managerFirstObject);

                SeedBank bankFirst = bankFirstObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankFirst, null);
                PlantManager managerSecond = managerSecondObject.AddComponent<PlantManager>();
                managerAwake.Invoke(managerSecond, null);
                AssertBoundContext(contextField, managerSecond, bankFirst,
                    "SeedBank Awake before PlantManager Awake");

                seedBankOnDestroy.Invoke(bankFirst, null);
                UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (contextField.GetValue(managerSecond) != null)
                    throw new InvalidOperationException("PlantManager did not unbind the matching SeedBank command context.");

                Debug.Log("[PlantManagerSeedBankCommandContextMigration] PASS: start-plant placement context binds in either Awake order and unbinds the matching SeedBank.");
            }
            finally
            {
                PlantManager.Instance = null;
                SeedBank.Instance = null;
                if (managerFirstObject != null) UnityEngine.Object.DestroyImmediate(managerFirstObject);
                if (bankSecondObject != null) UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (bankFirstObject != null) UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (managerSecondObject != null) UnityEngine.Object.DestroyImmediate(managerSecondObject);
            }
        }

        private static void AssertBoundContext(
            FieldInfo contextField,
            PlantManager manager,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(manager), seedBank))
                throw new InvalidOperationException("SeedBank command context was not injected for " + order + ".");
        }
    }
}
