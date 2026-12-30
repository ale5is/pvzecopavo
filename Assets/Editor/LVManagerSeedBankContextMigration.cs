using System;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class LVManagerSeedBankContextMigration
    {
        public static void ValidateCurrentProject()
        {
            string bootySource = System.IO.File.ReadAllText("Assets/Scripts/00_Core/Booty.cs");
            if (!bootySource.Contains("CardREderer.transform.localScale = Vector3.one;") ||
                !bootySource.Contains("SunNumText != null"))
                throw new InvalidOperationException("Booty plant rewards must explicitly restore the card visual after pooled money rewards and tolerate an optional amount label.");

            FieldInfo contextField = typeof(LVManager).GetField(
                "seedBankContext", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo cardChooserContextField = typeof(LVManager).GetField(
                "seedBankCardChooserContext", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo seedBankOnDestroy = typeof(SeedBank).GetMethod(
                "OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic);
            if (!typeof(ILevelSeedBankContext).IsAssignableFrom(typeof(SeedBank)) ||
                contextField == null || !contextField.IsNotSerialized ||
                !typeof(ISeedBankCardChooserContext).IsAssignableFrom(typeof(SeedBank)) ||
                cardChooserContextField == null || !cardChooserContextField.IsNotSerialized ||
                seedBankOnDestroy == null)
                throw new InvalidOperationException("LVManager/SeedBank context contract is not a non-serialized runtime dependency.");

            GameObject managerFirstObject = new GameObject("LVManager SeedBank Context Manager First");
            GameObject bankSecondObject = new GameObject("LVManager SeedBank Context Bank Second");
            GameObject bankFirstObject = new GameObject("LVManager SeedBank Context Bank First");
            GameObject managerSecondObject = new GameObject("LVManager SeedBank Context Manager Second");
            ILevelSeedBankContext previousLevelContext = LevelSeedBankContextRegistry.Current;
            ISeedBankCardChooserContext previousCardChooserContext = SeedBankCardChooserContextRegistry.Current;

            try
            {
                LevelSeedBankContextRegistry.Unregister(previousLevelContext);
                SeedBankCardChooserContextRegistry.Unregister(previousCardChooserContext);
                LVManager managerFirst = managerFirstObject.AddComponent<LVManager>();
                typeof(LVManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(managerFirst, null);
                SeedBank bankSecond = bankSecondObject.AddComponent<SeedBank>();
                typeof(SeedBank).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(bankSecond, null);
                if (!ReferenceEquals(LevelSeedBankContextRegistry.Current, bankSecond) ||
                    !ReferenceEquals(SeedBankCardChooserContextRegistry.Current, bankSecond))
                    throw new InvalidOperationException("SeedBank did not register both LVManager capabilities.");
                AssertBoundContext(contextField, managerFirst, bankSecond, "LVManager Awake before SeedBank Awake");
                AssertBoundCardChooserContext(cardChooserContextField, managerFirst, bankSecond,
                    "LVManager Awake before SeedBank Awake");

                seedBankOnDestroy.Invoke(bankSecond, null);
                if (contextField.GetValue(managerFirst) != null)
                    throw new InvalidOperationException("LVManager did not release the destroyed SeedBank context.");
                if (cardChooserContextField.GetValue(managerFirst) != null)
                    throw new InvalidOperationException("LVManager did not release the destroyed SeedBank card chooser context.");
                if (LevelSeedBankContextRegistry.Current != null || SeedBankCardChooserContextRegistry.Current != null)
                    throw new InvalidOperationException("SeedBank did not unregister the LVManager registries on destruction.");

                SeedBank bankFirst = bankFirstObject.AddComponent<SeedBank>();
                typeof(SeedBank).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(bankFirst, null);
                if (!ReferenceEquals(LevelSeedBankContextRegistry.Current, bankFirst) ||
                    !ReferenceEquals(SeedBankCardChooserContextRegistry.Current, bankFirst))
                    throw new InvalidOperationException("SeedBank-first Awake did not register both LVManager capabilities.");
                LVManager managerSecond = managerSecondObject.AddComponent<LVManager>();
                typeof(LVManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(managerSecond, null);
                AssertBoundContext(contextField, managerSecond, bankFirst, "SeedBank Awake before LVManager Awake");
                AssertBoundCardChooserContext(cardChooserContextField, managerSecond, bankFirst,
                    "SeedBank Awake before LVManager Awake");

                seedBankOnDestroy.Invoke(bankFirst, null);
                if (contextField.GetValue(managerSecond) != null ||
                    cardChooserContextField.GetValue(managerSecond) != null)
                    throw new InvalidOperationException("LVManager did not unbind both contexts when SeedBank was destroyed.");

                Debug.Log("[LVManagerSeedBankContextMigration] PASS: context injection works in either Awake order and unbinds the matching instance.");
            }
            finally
            {
                LevelSeedBankContextRegistry.Unregister(LevelSeedBankContextRegistry.Current);
                SeedBankCardChooserContextRegistry.Unregister(SeedBankCardChooserContextRegistry.Current);
                if (previousLevelContext is UnityEngine.Object previousLevelObject && previousLevelObject == null)
                    previousLevelContext = null;
                if (previousCardChooserContext is UnityEngine.Object previousCardObject && previousCardObject == null)
                    previousCardChooserContext = null;
                if (previousLevelContext != null)
                    LevelSeedBankContextRegistry.Register(previousLevelContext);
                if (previousCardChooserContext != null)
                    SeedBankCardChooserContextRegistry.Register(previousCardChooserContext);
                UnityEngine.Object.DestroyImmediate(bankSecondObject);
                UnityEngine.Object.DestroyImmediate(managerFirstObject);
                UnityEngine.Object.DestroyImmediate(bankFirstObject);
                UnityEngine.Object.DestroyImmediate(managerSecondObject);
            }
        }

        private static void AssertBoundCardChooserContext(
            FieldInfo contextField,
            LVManager manager,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(manager), seedBank) ||
                !ReferenceEquals(manager.SeedBankCardChooserContext, seedBank))
                throw new InvalidOperationException("SeedBank card chooser context was not injected for " + order + ".");
        }

        private static void AssertBoundContext(
            FieldInfo contextField,
            LVManager manager,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(manager), seedBank))
                throw new InvalidOperationException("SeedBank context was not injected for " + order + ".");
        }
    }
}
