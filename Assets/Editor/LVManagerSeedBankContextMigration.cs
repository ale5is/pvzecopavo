using System;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class LVManagerSeedBankContextMigration
    {
        public static void ValidateCurrentProject()
        {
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

            try
            {
                LVManager managerFirst = managerFirstObject.AddComponent<LVManager>();
                typeof(LVManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(managerFirst, null);
                SeedBank bankSecond = bankSecondObject.AddComponent<SeedBank>();
                typeof(SeedBank).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(bankSecond, null);
                AssertBoundContext(contextField, managerFirst, bankSecond, "LVManager Awake before SeedBank Awake");
                AssertBoundCardChooserContext(cardChooserContextField, managerFirst, bankSecond,
                    "LVManager Awake before SeedBank Awake");

                seedBankOnDestroy.Invoke(bankSecond, null);
                if (contextField.GetValue(managerFirst) != null)
                    throw new InvalidOperationException("LVManager did not release the destroyed SeedBank context.");
                if (cardChooserContextField.GetValue(managerFirst) != null)
                    throw new InvalidOperationException("LVManager did not release the destroyed SeedBank card chooser context.");

                SeedBank bankFirst = bankFirstObject.AddComponent<SeedBank>();
                typeof(SeedBank).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(bankFirst, null);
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
