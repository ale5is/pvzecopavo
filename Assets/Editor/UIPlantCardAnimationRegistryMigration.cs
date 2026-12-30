using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class UIPlantCardAnimationRegistryMigration
    {
        public static void ValidateCurrentProject()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo registryField = typeof(UIPlantCardAnimation).GetField(
                "animationRegistry", privateInstance);
            FieldInfo pooledField = typeof(UIPlantCardAnimation).GetField(
                "isPooled", privateInstance);
            FieldInfo activeAnimationsField = typeof(SeedBankAuxiliaryPresentationAdapter).GetField(
                "activeCardAnimations", privateInstance);

            if (registryField == null || !registryField.IsNotSerialized || pooledField == null ||
                activeAnimationsField == null ||
                !typeof(ISeedBankCardAnimationRegistry).IsAssignableFrom(typeof(SeedBankAuxiliaryPresentationAdapter)))
            {
                throw new InvalidOperationException("UIPlantCardAnimation registry contract is incomplete.");
            }

            GameObject adapterObject = new GameObject("UIPlantCardAnimation Registry Adapter");
            GameObject animationObject = new GameObject("UIPlantCardAnimation Registry First");
            GameObject clearAnimationObject = new GameObject("UIPlantCardAnimation Registry Clear");
            GameObject legacyAnimationObject = new GameObject("UIPlantCardAnimation Registry Legacy");

            try
            {
                SeedBankAuxiliaryPresentationAdapter adapter =
                    adapterObject.AddComponent<SeedBankAuxiliaryPresentationAdapter>();
                UIPlantCardAnimation animation = animationObject.AddComponent<UIPlantCardAnimation>();
                IList<UIPlantCardAnimation> activeAnimations =
                    activeAnimationsField.GetValue(adapter) as IList<UIPlantCardAnimation>;
                if (activeAnimations == null)
                    throw new InvalidOperationException("Adapter animation registry was not initialized.");

                registryField.SetValue(animation, adapter);
                adapter.RegisterCardAnimation(animation);
                adapter.RegisterCardAnimation(animation);
                if (activeAnimations.Count != 1)
                    throw new InvalidOperationException("Adapter animation registration was not idempotent.");

                animation.DestroyThis();
                if (activeAnimations.Count != 0 || registryField.GetValue(animation) != null ||
                    !(bool)pooledField.GetValue(animation))
                {
                    throw new InvalidOperationException("Animation destruction did not unregister and clear its registry context.");
                }

                UIPlantCardAnimation clearAnimation =
                    clearAnimationObject.AddComponent<UIPlantCardAnimation>();
                registryField.SetValue(clearAnimation, adapter);
                adapter.RegisterCardAnimation(clearAnimation);
                adapter.ClearAnimations(new List<UIPlantCardAnimation>());
                if (activeAnimations.Count != 0 || !(bool)pooledField.GetValue(clearAnimation))
                    throw new InvalidOperationException("Adapter clear did not destroy and unregister active animations.");

                UIPlantCardAnimation legacyAnimation =
                    legacyAnimationObject.AddComponent<UIPlantCardAnimation>();
                List<UIPlantCardAnimation> legacyRegistry =
                    new List<UIPlantCardAnimation> { legacyAnimation };
                adapter.ClearAnimations(legacyRegistry);
                if (legacyRegistry.Count != 0 || !(bool)pooledField.GetValue(legacyAnimation))
                    throw new InvalidOperationException("Adapter clear did not preserve cleanup of the legacy SeedBank registry.");

                Debug.Log("[UIPlantCardAnimationRegistryMigration] PASS: adapter registry deduplicates, animation destruction unregisters, and bulk clear handles active plus legacy registries.");
            }
            finally
            {
                if (animationObject != null) UnityEngine.Object.DestroyImmediate(animationObject);
                if (clearAnimationObject != null) UnityEngine.Object.DestroyImmediate(clearAnimationObject);
                if (legacyAnimationObject != null) UnityEngine.Object.DestroyImmediate(legacyAnimationObject);
                if (adapterObject != null) UnityEngine.Object.DestroyImmediate(adapterObject);
            }
        }
    }
}
