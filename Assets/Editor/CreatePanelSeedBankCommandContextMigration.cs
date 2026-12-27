using System;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class CreatePanelSeedBankCommandContextMigration
    {
        public static void ValidateCurrentProject()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo contextField = typeof(CreatePanel).GetField(
                "seedBankCommandContext", privateInstance);
            MethodInfo panelAwake = typeof(CreatePanel).GetMethod("Awake", privateInstance);
            MethodInfo panelOnDestroy = typeof(CreatePanel).GetMethod("OnDestroy", privateInstance);
            MethodInfo seedBankAwake = typeof(SeedBank).GetMethod("Awake", privateInstance);
            MethodInfo seedBankOnDestroy = typeof(SeedBank).GetMethod("OnDestroy", privateInstance);

            if (contextField == null || !contextField.IsNotSerialized || panelAwake == null ||
                panelOnDestroy == null || seedBankAwake == null || seedBankOnDestroy == null ||
                !typeof(ISeedBankCommandContext).IsAssignableFrom(typeof(SeedBank)))
            {
                throw new InvalidOperationException("CreatePanel/SeedBank command context contract is incomplete.");
            }

            GameObject panelFirstObject = new GameObject("CreatePanel SeedBank Panel First");
            GameObject bankSecondObject = new GameObject("CreatePanel SeedBank Bank Second");
            GameObject bankFirstObject = new GameObject("CreatePanel SeedBank Bank First");
            GameObject panelSecondObject = new GameObject("CreatePanel SeedBank Panel Second");
            ISeedBankCommandContext previousContext = SeedBankCommandContextRegistry.Current;

            try
            {
                SeedBankCommandContextRegistry.Unregister(previousContext);
                CreatePanel.Instance = null;
                SeedBank.Instance = null;
                panelFirstObject.AddComponent<CreatePanelSeedBankContextTestView>();
                CreatePanel panelFirst = panelFirstObject.AddComponent<CreatePanel>();
                panelAwake.Invoke(panelFirst, null);
                SeedBank bankSecond = bankSecondObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankSecond, null);
                if (!ReferenceEquals(SeedBankCommandContextRegistry.Current, bankSecond))
                    throw new InvalidOperationException("SeedBank did not register the CreatePanel command context.");
                AssertBoundContext(contextField, panelFirst, bankSecond,
                    "CreatePanel Awake before SeedBank Awake");

                seedBankOnDestroy.Invoke(bankSecond, null);
                UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (contextField.GetValue(panelFirst) != null)
                    throw new InvalidOperationException("CreatePanel retained the destroyed SeedBank command context.");

                panelOnDestroy.Invoke(panelFirst, null);
                UnityEngine.Object.DestroyImmediate(panelFirstObject);

                CreatePanel.Instance = null;
                SeedBank.Instance = null;
                SeedBank bankFirst = bankFirstObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankFirst, null);
                panelSecondObject.AddComponent<CreatePanelSeedBankContextTestView>();
                CreatePanel panelSecond = panelSecondObject.AddComponent<CreatePanel>();
                panelAwake.Invoke(panelSecond, null);
                if (!ReferenceEquals(SeedBankCommandContextRegistry.Current, bankFirst))
                    throw new InvalidOperationException("CreatePanel Awake changed the current SeedBank command context.");
                AssertBoundContext(contextField, panelSecond, bankFirst,
                    "SeedBank Awake before CreatePanel Awake");

                seedBankOnDestroy.Invoke(bankFirst, null);
                UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (contextField.GetValue(panelSecond) != null)
                    throw new InvalidOperationException("CreatePanel did not unbind the matching SeedBank command context.");

                Debug.Log("[CreatePanelSeedBankCommandContextMigration] PASS: editor command context binds in either Awake order and unbinds the matching SeedBank.");
            }
            finally
            {
                CreatePanel.Instance = null;
                SeedBank.Instance = null;
                SeedBankCommandContextRegistry.Unregister(SeedBankCommandContextRegistry.Current);
                if (previousContext is UnityEngine.Object previousObject && previousObject == null)
                    previousContext = null;
                if (previousContext != null)
                    SeedBankCommandContextRegistry.Register(previousContext);
                if (bankSecondObject != null) UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (panelFirstObject != null) UnityEngine.Object.DestroyImmediate(panelFirstObject);
                if (bankFirstObject != null) UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (panelSecondObject != null) UnityEngine.Object.DestroyImmediate(panelSecondObject);
            }
        }

        private static void AssertBoundContext(
            FieldInfo contextField,
            CreatePanel panel,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(panel), seedBank))
                throw new InvalidOperationException("SeedBank command context was not injected for " + order + ".");
        }
    }
}
