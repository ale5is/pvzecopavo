using System;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class PlayerManagerSeedBankPresentationMigration
    {
        public static void ValidateCurrentProject()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo contextField = typeof(PlayerManager).GetField(
                "seedBankResourcePresentation", privateInstance);
            FieldInfo cardInventoryContextField = typeof(PlayerManager).GetField(
                "seedBankCardInventoryContext", privateInstance);
            FieldInfo adapterField = typeof(SeedBank).GetField(
                "auxiliaryPresentationComponent", privateInstance);
            MethodInfo playerAwake = typeof(PlayerManager).GetMethod("Awake", privateInstance);
            MethodInfo seedBankAwake = typeof(SeedBank).GetMethod("Awake", privateInstance);
            MethodInfo seedBankOnDestroy = typeof(SeedBank).GetMethod("OnDestroy", privateInstance);

            if (contextField == null || !contextField.IsNotSerialized ||
                cardInventoryContextField == null || !cardInventoryContextField.IsNotSerialized || adapterField == null ||
                playerAwake == null || seedBankAwake == null || seedBankOnDestroy == null ||
                !typeof(ISeedBankResourcePresentation).IsAssignableFrom(typeof(SeedBankAuxiliaryPresentationAdapter)) ||
                !typeof(ISeedBankCardInventoryContext).IsAssignableFrom(typeof(SeedBank)))
                throw new InvalidOperationException("PlayerManager/SeedBank resource-presentation contract is incomplete.");

            GameObject managerFirstObject = new GameObject("PlayerManager Resource Presentation Manager First");
            GameObject bankSecondObject = new GameObject("PlayerManager Resource Presentation Bank Second");
            GameObject bankFirstObject = new GameObject("PlayerManager Resource Presentation Bank First");
            GameObject managerSecondObject = new GameObject("PlayerManager Resource Presentation Manager Second");
            IPlayerManagerSeedBankContext previousContext = PlayerManagerSeedBankContextRegistry.Current;

            try
            {
                PlayerManagerSeedBankContextRegistry.Unregister(previousContext);
                PlayerManager managerFirst = managerFirstObject.AddComponent<PlayerManager>();
                playerAwake.Invoke(managerFirst, null);
                SeedBank bankSecond = bankSecondObject.AddComponent<SeedBank>();
                SeedBankAuxiliaryPresentationAdapter adapterSecond =
                    bankSecondObject.AddComponent<SeedBankAuxiliaryPresentationAdapter>();
                adapterField.SetValue(bankSecond, adapterSecond);
                seedBankAwake.Invoke(bankSecond, null);
                if (!ReferenceEquals(PlayerManagerSeedBankContextRegistry.Current, bankSecond))
                    throw new InvalidOperationException("SeedBank did not register the PlayerManager context.");
                AssertBoundContext(contextField, managerFirst, adapterSecond,
                    "PlayerManager Awake before SeedBank Awake");
                AssertBoundCardInventoryContext(cardInventoryContextField, managerFirst, bankSecond,
                    "PlayerManager Awake before SeedBank Awake");

                seedBankOnDestroy.Invoke(bankSecond, null);
                if (contextField.GetValue(managerFirst) != null)
                    throw new InvalidOperationException("PlayerManager retained the destroyed SeedBank presentation.");
                if (cardInventoryContextField.GetValue(managerFirst) != null)
                    throw new InvalidOperationException("PlayerManager retained the destroyed SeedBank card inventory context.");

                UnityEngine.Object.DestroyImmediate(bankSecondObject);
                UnityEngine.Object.DestroyImmediate(managerFirstObject);

                SeedBank bankFirst = bankFirstObject.AddComponent<SeedBank>();
                SeedBankAuxiliaryPresentationAdapter adapterFirst =
                    bankFirstObject.AddComponent<SeedBankAuxiliaryPresentationAdapter>();
                adapterField.SetValue(bankFirst, adapterFirst);
                seedBankAwake.Invoke(bankFirst, null);
                PlayerManager managerSecond = managerSecondObject.AddComponent<PlayerManager>();
                playerAwake.Invoke(managerSecond, null);
                if (!ReferenceEquals(PlayerManagerSeedBankContextRegistry.Current, bankFirst))
                    throw new InvalidOperationException("PlayerManager Awake changed the current SeedBank context.");
                AssertBoundContext(contextField, managerSecond, adapterFirst,
                    "SeedBank Awake before PlayerManager Awake");
                AssertBoundCardInventoryContext(cardInventoryContextField, managerSecond, bankFirst,
                    "SeedBank Awake before PlayerManager Awake");

                seedBankOnDestroy.Invoke(bankFirst, null);
                if (contextField.GetValue(managerSecond) != null)
                    throw new InvalidOperationException("PlayerManager did not unbind the matching resource presentation.");
                if (cardInventoryContextField.GetValue(managerSecond) != null)
                    throw new InvalidOperationException("PlayerManager did not unbind the matching card inventory context.");

                Debug.Log("[PlayerManagerSeedBankPresentationMigration] PASS: resource HUD and card inventory contexts bind in either Awake order and unbind on SeedBank destruction.");
            }
            finally
            {
                PlayerManagerSeedBankContextRegistry.Unregister(PlayerManagerSeedBankContextRegistry.Current);
                if (previousContext is UnityEngine.Object previousObject && previousObject == null)
                    previousContext = null;
                if (previousContext != null)
                    PlayerManagerSeedBankContextRegistry.Register(previousContext);
                if (bankSecondObject != null) UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (managerFirstObject != null) UnityEngine.Object.DestroyImmediate(managerFirstObject);
                if (bankFirstObject != null) UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (managerSecondObject != null) UnityEngine.Object.DestroyImmediate(managerSecondObject);
            }
        }

        private static void AssertBoundContext(
            FieldInfo contextField,
            PlayerManager manager,
            ISeedBankResourcePresentation presentation,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(manager), presentation))
                throw new InvalidOperationException("SeedBank resource presentation was not injected for " + order + ".");
        }

        private static void AssertBoundCardInventoryContext(
            FieldInfo contextField,
            PlayerManager manager,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(manager), seedBank))
                throw new InvalidOperationException("SeedBank card inventory context was not injected for " + order + ".");
        }
    }
}
