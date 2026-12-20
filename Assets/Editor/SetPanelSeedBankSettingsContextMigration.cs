using System;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class SetPanelSeedBankSettingsContextMigration
    {
        public static void ValidateCurrentProject()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo contextField = typeof(SetPanel).GetField("seedBankSettingsContext", privateInstance);
            MethodInfo uiAwake = typeof(UIManager).GetMethod("Awake", privateInstance);
            MethodInfo resolveSetPanel = typeof(UIManager).GetMethod("ResolveSetPanel", privateInstance);
            MethodInfo panelAwake = typeof(SetPanel).GetMethod("Awake", privateInstance);
            MethodInfo bankAwake = typeof(SeedBank).GetMethod("Awake", privateInstance);
            MethodInfo bankOnDestroy = typeof(SeedBank).GetMethod("OnDestroy", privateInstance);

            if (contextField == null || !contextField.IsNotSerialized || uiAwake == null || resolveSetPanel == null ||
                panelAwake == null || bankAwake == null || bankOnDestroy == null ||
                !typeof(ISeedBankSettingsContext).IsAssignableFrom(typeof(SeedBank)))
                throw new InvalidOperationException("SetPanel/SeedBank settings context contract is incomplete.");

            GameObject uiFirstObject = new GameObject("SetPanel SeedBank Settings UI First");
            GameObject panelFirstObject = new GameObject("SetPanel SeedBank Settings Panel First");
            GameObject bankSecondObject = new GameObject("SetPanel SeedBank Settings Bank Second");
            GameObject bankFirstObject = new GameObject("SetPanel SeedBank Settings Bank First");
            GameObject panelSecondObject = new GameObject("SetPanel SeedBank Settings Panel Second");
            GameObject uiSecondObject = new GameObject("SetPanel SeedBank Settings UI Second");
            ISeedBankSettingsContext previousContext = SeedBankSettingsContextRegistry.Current;

            try
            {
                SeedBankSettingsContextRegistry.Unregister(previousContext);
                panelFirstObject.transform.SetParent(uiFirstObject.transform, false);
                SetPanel panelFirst = panelFirstObject.AddComponent<SetPanel>();
                UIManager uiFirst = uiFirstObject.AddComponent<UIManager>();
                panelAwake.Invoke(panelFirst, null);
                uiAwake.Invoke(uiFirst, null);
                if (uiFirst.SetPanel != panelFirst)
                    throw new InvalidOperationException("UIManager did not discover the inactive SetPanel child before SeedBank Awake.");

                SeedBank bankSecond = bankSecondObject.AddComponent<SeedBank>();
                bankAwake.Invoke(bankSecond, null);
                if (!ReferenceEquals(SeedBankSettingsContextRegistry.Current, bankSecond))
                    throw new InvalidOperationException("SeedBank did not register the settings context.");
                AssertBoundContext(contextField, panelFirst, bankSecond,
                    "UIManager/SetPanel Awake before SeedBank Awake");

                bankOnDestroy.Invoke(bankSecond, null);
                if (contextField.GetValue(panelFirst) != null)
                    throw new InvalidOperationException("SetPanel retained the destroyed SeedBank settings context.");

                UnityEngine.Object.DestroyImmediate(bankSecondObject);
                UnityEngine.Object.DestroyImmediate(uiFirstObject);
                UnityEngine.Object.DestroyImmediate(panelFirstObject);

                SeedBank bankFirst = bankFirstObject.AddComponent<SeedBank>();
                bankAwake.Invoke(bankFirst, null);
                panelSecondObject.transform.SetParent(uiSecondObject.transform, false);
                SetPanel panelSecond = panelSecondObject.AddComponent<SetPanel>();
                UIManager uiSecond = uiSecondObject.AddComponent<UIManager>();
                panelAwake.Invoke(panelSecond, null);
                uiAwake.Invoke(uiSecond, null);
                if (uiSecond.SetPanel != panelSecond)
                    throw new InvalidOperationException("UIManager did not discover the inactive SetPanel child after SeedBank Awake.");
                if (!ReferenceEquals(SeedBankSettingsContextRegistry.Current, bankFirst))
                    throw new InvalidOperationException("UIManager Awake changed the current SeedBank settings context.");
                AssertBoundContext(contextField, panelSecond, bankFirst,
                    "SeedBank Awake before UIManager/SetPanel Awake");

                bankOnDestroy.Invoke(bankFirst, null);
                if (contextField.GetValue(panelSecond) != null)
                    throw new InvalidOperationException("SetPanel did not release the matching SeedBank settings context.");

                Debug.Log("[SetPanelSeedBankSettingsContextMigration] PASS: settings context binds in either initialization order and unbinds the matching SeedBank.");
            }
            finally
            {
                SeedBankSettingsContextRegistry.Unregister(SeedBankSettingsContextRegistry.Current);
                if (previousContext is UnityEngine.Object previousObject && previousObject == null)
                    previousContext = null;
                if (previousContext != null)
                    SeedBankSettingsContextRegistry.Register(previousContext);
                if (bankSecondObject != null) UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (uiFirstObject != null) UnityEngine.Object.DestroyImmediate(uiFirstObject);
                if (panelFirstObject != null) UnityEngine.Object.DestroyImmediate(panelFirstObject);
                if (bankFirstObject != null) UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (panelSecondObject != null) UnityEngine.Object.DestroyImmediate(panelSecondObject);
                if (uiSecondObject != null) UnityEngine.Object.DestroyImmediate(uiSecondObject);
            }
        }

        private static void AssertBoundContext(
            FieldInfo contextField,
            SetPanel panel,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(panel), seedBank))
                throw new InvalidOperationException("SeedBank settings context was not injected for " + order + ".");
        }
    }
}
