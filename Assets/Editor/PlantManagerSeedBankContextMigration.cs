using System;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class PlantManagerSeedBankContextMigration
    {
        public static void ValidateCurrentProject()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo contextField = typeof(PlantManager).GetField(
                "seedBankPlantTransformationContext", privateInstance);
            FieldInfo cooldownContextField = typeof(PlantManager).GetField(
                "seedBankCooldownContext", privateInstance);
            MethodInfo managerAwake = typeof(PlantManager).GetMethod("Awake", privateInstance);
            MethodInfo bindExisting = typeof(PlantManager).GetMethod(
                "BindExistingSeedBankContexts", privateInstance);
            MethodInfo seedBankAwake = typeof(SeedBank).GetMethod("Awake", privateInstance);
            MethodInfo seedBankOnDestroy = typeof(SeedBank).GetMethod("OnDestroy", privateInstance);

            if (contextField == null || !contextField.IsNotSerialized ||
                cooldownContextField == null || !cooldownContextField.IsNotSerialized || managerAwake == null ||
                bindExisting == null || seedBankAwake == null || seedBankOnDestroy == null ||
                !typeof(IPlantManagerSeedBankContext).IsAssignableFrom(typeof(SeedBank)) ||
                !typeof(ISeedBankPlantTransformationContext).IsAssignableFrom(typeof(SeedBank)) ||
                !typeof(ISeedBankCooldownContext).IsAssignableFrom(typeof(SeedBank)) ||
                !typeof(IPlantPlacementContext).IsAssignableFrom(typeof(ISeedBankPlantTransformationContext)))
            {
                throw new InvalidOperationException("PlantManager/SeedBank plant transformation context contract is incomplete.");
            }

            GameObject managerFirstObject = new GameObject("PlantManager SeedBank Manager First");
            GameObject bankSecondObject = new GameObject("PlantManager SeedBank Bank Second");
            GameObject bankFirstObject = new GameObject("PlantManager SeedBank Bank First");
            GameObject managerSecondObject = new GameObject("PlantManager SeedBank Manager Second");
            IPlantManagerSeedBankContext previousContext = PlantManagerSeedBankContextRegistry.Current;

            try
            {
                PlantManagerSeedBankContextRegistry.Unregister(previousContext);
                PlantManager.Instance = null;
                SeedBank.Instance = null;
                PlantManager managerFirst = managerFirstObject.AddComponent<PlantManager>();
                managerAwake.Invoke(managerFirst, null);
                SeedBank bankSecond = bankSecondObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankSecond, null);
                if (!ReferenceEquals(PlantManagerSeedBankContextRegistry.Current, bankSecond))
                    throw new InvalidOperationException("SeedBank did not register the PlantManager context after PlantManager awakened.");
                AssertBoundContext(contextField, managerFirst, bankSecond,
                    "PlantManager Awake before SeedBank Awake");
                AssertCooldownContext(cooldownContextField, managerFirst, bankSecond,
                    "PlantManager Awake before SeedBank Awake");
                if (!ReferenceEquals(managerFirst.SeedBankPlantTransformationContext, bankSecond))
                    throw new InvalidOperationException("PlantManager did not expose the bound plant transformation context.");
                if (!ReferenceEquals(managerFirst.SeedBankCooldownContext, bankSecond))
                    throw new InvalidOperationException("PlantManager did not expose the bound cooldown context.");

                seedBankOnDestroy.Invoke(bankSecond, null);
                if (PlantManagerSeedBankContextRegistry.Current != null)
                    throw new InvalidOperationException("SeedBank did not unregister the PlantManager context on destruction.");
                UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (contextField.GetValue(managerFirst) != null)
                    throw new InvalidOperationException("PlantManager retained the destroyed SeedBank plant transformation context.");
                if (cooldownContextField.GetValue(managerFirst) != null)
                    throw new InvalidOperationException("PlantManager retained the destroyed SeedBank cooldown context.");
                if (managerFirst.SeedBankPlantTransformationContext != null)
                    throw new InvalidOperationException("PlantManager exposed a destroyed SeedBank plant transformation context.");

                PlantManager.Instance = null;
                SeedBank.Instance = null;
                UnityEngine.Object.DestroyImmediate(managerFirstObject);

                SeedBank bankFirst = bankFirstObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankFirst, null);
                if (!ReferenceEquals(PlantManagerSeedBankContextRegistry.Current, bankFirst))
                    throw new InvalidOperationException("SeedBank did not register the PlantManager context before PlantManager awakened.");
                PlantManager managerSecond = managerSecondObject.AddComponent<PlantManager>();
                managerAwake.Invoke(managerSecond, null);
                AssertBoundContext(contextField, managerSecond, bankFirst,
                    "SeedBank Awake before PlantManager Awake");
                AssertCooldownContext(cooldownContextField, managerSecond, bankFirst,
                    "SeedBank Awake before PlantManager Awake");
                if (!ReferenceEquals(managerSecond.SeedBankPlantTransformationContext, bankFirst))
                    throw new InvalidOperationException("PlantManager did not expose the SeedBank-first plant transformation context.");
                if (!ReferenceEquals(managerSecond.SeedBankCooldownContext, bankFirst))
                    throw new InvalidOperationException("PlantManager did not expose the SeedBank-first cooldown context.");

                seedBankOnDestroy.Invoke(bankFirst, null);
                if (PlantManagerSeedBankContextRegistry.Current != null)
                    throw new InvalidOperationException("SeedBank did not unregister the second PlantManager context on destruction.");
                UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (contextField.GetValue(managerSecond) != null)
                    throw new InvalidOperationException("PlantManager did not unbind the matching SeedBank plant transformation context.");
                if (cooldownContextField.GetValue(managerSecond) != null)
                    throw new InvalidOperationException("PlantManager did not unbind the matching SeedBank cooldown context.");
                if (managerSecond.SeedBankPlantTransformationContext != null)
                    throw new InvalidOperationException("PlantManager exposed the unbound SeedBank plant transformation context.");

                Debug.Log("[PlantManagerSeedBankContextMigration] PASS: plant transformation and cooldown contexts bind in either Awake order and unbind the matching SeedBank.");
            }
            finally
            {
                PlantManager.Instance = null;
                SeedBank.Instance = null;
                PlantManagerSeedBankContextRegistry.Unregister(PlantManagerSeedBankContextRegistry.Current);
                if (previousContext is UnityEngine.Object previousObject && previousObject == null)
                    previousContext = null;
                if (previousContext != null)
                    PlantManagerSeedBankContextRegistry.Register(previousContext);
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
                throw new InvalidOperationException("SeedBank plant transformation context was not injected for " + order + ".");
        }

        private static void AssertCooldownContext(
            FieldInfo contextField,
            PlantManager manager,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(manager), seedBank))
                throw new InvalidOperationException("SeedBank cooldown context was not injected for " + order + ".");
        }
    }
}
