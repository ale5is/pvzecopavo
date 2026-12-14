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
            FieldInfo adapterField = typeof(SeedBank).GetField(
                "auxiliaryPresentationComponent", privateInstance);
            MethodInfo playerAwake = typeof(PlayerManager).GetMethod("Awake", privateInstance);
            MethodInfo seedBankAwake = typeof(SeedBank).GetMethod("Awake", privateInstance);
            MethodInfo seedBankOnDestroy = typeof(SeedBank).GetMethod("OnDestroy", privateInstance);

            if (contextField == null || !contextField.IsNotSerialized || adapterField == null ||
                playerAwake == null || seedBankAwake == null || seedBankOnDestroy == null ||
                !typeof(ISeedBankResourcePresentation).IsAssignableFrom(typeof(SeedBankAuxiliaryPresentationAdapter)))
                throw new InvalidOperationException("PlayerManager/SeedBank resource-presentation contract is incomplete.");

            GameObject managerFirstObject = new GameObject("PlayerManager Resource Presentation Manager First");
            GameObject bankSecondObject = new GameObject("PlayerManager Resource Presentation Bank Second");
            GameObject bankFirstObject = new GameObject("PlayerManager Resource Presentation Bank First");
            GameObject managerSecondObject = new GameObject("PlayerManager Resource Presentation Manager Second");

            try
            {
                PlayerManager managerFirst = managerFirstObject.AddComponent<PlayerManager>();
                playerAwake.Invoke(managerFirst, null);
                SeedBank bankSecond = bankSecondObject.AddComponent<SeedBank>();
                SeedBankAuxiliaryPresentationAdapter adapterSecond =
                    bankSecondObject.AddComponent<SeedBankAuxiliaryPresentationAdapter>();
                adapterField.SetValue(bankSecond, adapterSecond);
                seedBankAwake.Invoke(bankSecond, null);
                AssertBoundContext(contextField, managerFirst, adapterSecond,
                    "PlayerManager Awake before SeedBank Awake");

                seedBankOnDestroy.Invoke(bankSecond, null);
                if (contextField.GetValue(managerFirst) != null)
                    throw new InvalidOperationException("PlayerManager retained the destroyed SeedBank presentation.");

                UnityEngine.Object.DestroyImmediate(bankSecondObject);
                UnityEngine.Object.DestroyImmediate(managerFirstObject);

                SeedBank bankFirst = bankFirstObject.AddComponent<SeedBank>();
                SeedBankAuxiliaryPresentationAdapter adapterFirst =
                    bankFirstObject.AddComponent<SeedBankAuxiliaryPresentationAdapter>();
                adapterField.SetValue(bankFirst, adapterFirst);
                seedBankAwake.Invoke(bankFirst, null);
                PlayerManager managerSecond = managerSecondObject.AddComponent<PlayerManager>();
                playerAwake.Invoke(managerSecond, null);
                AssertBoundContext(contextField, managerSecond, adapterFirst,
                    "SeedBank Awake before PlayerManager Awake");

                seedBankOnDestroy.Invoke(bankFirst, null);
                if (contextField.GetValue(managerSecond) != null)
                    throw new InvalidOperationException("PlayerManager did not unbind the matching resource presentation.");

                Debug.Log("[PlayerManagerSeedBankPresentationMigration] PASS: resource HUD presentation binds in either Awake order and unbinds on SeedBank destruction.");
            }
            finally
            {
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
    }
}
