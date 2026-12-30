using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class UIPlantCardNCSeedBankContextMigration
    {
        public static void ValidateCurrentProject()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo contextField = typeof(UIPlantCardNC).GetField(
                "seedBankContext", privateInstance);
            FieldInfo zombieChooserContextField = typeof(ZombieChooser).GetField(
                "seedBankContext", privateInstance);
            MethodInfo cardAwake = typeof(UIPlantCardNC).GetMethod("Awake", privateInstance);
            MethodInfo seedChooserAwake = typeof(SeedChooser).GetMethod("Awake", privateInstance);
            MethodInfo zombieChooserAwake = typeof(ZombieChooser).GetMethod("Awake", privateInstance);
            MethodInfo seedBankAwake = typeof(SeedBank).GetMethod("Awake", privateInstance);
            MethodInfo seedBankOnDestroy = typeof(SeedBank).GetMethod("OnDestroy", privateInstance);

            if (contextField == null || !contextField.IsNotSerialized ||
                zombieChooserContextField == null || !zombieChooserContextField.IsNotSerialized || cardAwake == null ||
                seedChooserAwake == null || zombieChooserAwake == null ||
                seedBankAwake == null || seedBankOnDestroy == null ||
                !typeof(ISeedBankCardChooserContext).IsAssignableFrom(typeof(SeedBank)))
            {
                throw new InvalidOperationException("UIPlantCardNC/SeedBank chooser context contract is incomplete.");
            }

            List<GameObject> objects = new List<GameObject>();
            ISeedBankCardChooserContext previousContext = SeedBankCardChooserContextRegistry.Current;
            try
            {
                SeedBankCardChooserContextRegistry.Unregister(previousContext);
                SeedBank.Instance = null;
                SeedChooser.Instance = null;
                ZombieChooser.Instance = null;

                UIPlantCardNC seedCardFirst;
                UIPlantCardNC zombieCardFirst;
                CreateChooserSet("First", objects, cardAwake, seedChooserAwake,
                    zombieChooserAwake, out seedCardFirst, out zombieCardFirst);

                SeedBank bankSecond = CreateSeedBank("UIPlantCardNC SeedBank Second", objects);
                seedBankAwake.Invoke(bankSecond, null);
                if (!ReferenceEquals(SeedBankCardChooserContextRegistry.Current, bankSecond))
                    throw new InvalidOperationException("SeedBank did not register the card chooser context.");
                AssertBoundContext(zombieChooserContextField, ZombieChooser.Instance, bankSecond,
                    "chooser Awake before SeedBank Awake (zombie chooser)");
                AssertBoundContext(contextField, seedCardFirst, bankSecond,
                    "chooser Awake before SeedBank Awake (plant card)");
                AssertBoundContext(contextField, zombieCardFirst, bankSecond,
                    "chooser Awake before SeedBank Awake (zombie card)");

                seedBankOnDestroy.Invoke(bankSecond, null);
                UnityEngine.Object.DestroyImmediate(bankSecond.gameObject);
                AssertUnboundContext(zombieChooserContextField, ZombieChooser.Instance,
                    "zombie chooser after SeedBank destruction");
                AssertUnboundContext(contextField, seedCardFirst, "plant card after SeedBank destruction");
                AssertUnboundContext(contextField, zombieCardFirst, "zombie card after SeedBank destruction");

                SeedBank.Instance = null;
                SeedChooser.Instance = null;
                ZombieChooser.Instance = null;

                SeedBank bankFirst = CreateSeedBank("UIPlantCardNC SeedBank First", objects);
                seedBankAwake.Invoke(bankFirst, null);
                UIPlantCardNC seedCardSecond;
                UIPlantCardNC zombieCardSecond;
                CreateChooserSet("Second", objects, cardAwake, seedChooserAwake,
                    zombieChooserAwake, out seedCardSecond, out zombieCardSecond);
                if (!ReferenceEquals(SeedBankCardChooserContextRegistry.Current, bankFirst))
                    throw new InvalidOperationException("Chooser Awake changed the current SeedBank card chooser context.");
                AssertBoundContext(zombieChooserContextField, ZombieChooser.Instance, bankFirst,
                    "SeedBank Awake before chooser Awake (zombie chooser)");
                AssertBoundContext(contextField, seedCardSecond, bankFirst,
                    "SeedBank Awake before chooser Awake (plant card)");
                AssertBoundContext(contextField, zombieCardSecond, bankFirst,
                    "SeedBank Awake before chooser Awake (zombie card)");

                seedBankOnDestroy.Invoke(bankFirst, null);
                UnityEngine.Object.DestroyImmediate(bankFirst.gameObject);
                AssertUnboundContext(zombieChooserContextField, ZombieChooser.Instance,
                    "zombie chooser after SeedBank destruction");
                AssertUnboundContext(contextField, seedCardSecond, "plant card after SeedBank destruction");
                AssertUnboundContext(contextField, zombieCardSecond, "zombie card after SeedBank destruction");

                Debug.Log("[UIPlantCardNCSeedBankContextMigration] PASS: plant and zombie chooser cards bind in either initialization order and unbind on SeedBank destruction.");
            }
            finally
            {
                SeedBank.Instance = null;
                SeedChooser.Instance = null;
                ZombieChooser.Instance = null;
                SeedBankCardChooserContextRegistry.Unregister(SeedBankCardChooserContextRegistry.Current);
                if (previousContext is UnityEngine.Object previousObject && previousObject == null)
                    previousContext = null;
                if (previousContext != null)
                    SeedBankCardChooserContextRegistry.Register(previousContext);
                for (int i = objects.Count - 1; i >= 0; i--)
                {
                    if (objects[i] != null)
                        UnityEngine.Object.DestroyImmediate(objects[i]);
                }
            }
        }

        private static SeedBank CreateSeedBank(string name, List<GameObject> objects)
        {
            GameObject gameObject = new GameObject(name);
            objects.Add(gameObject);
            return gameObject.AddComponent<SeedBank>();
        }

        private static void CreateChooserSet(
            string suffix,
            List<GameObject> objects,
            MethodInfo cardAwake,
            MethodInfo seedChooserAwake,
            MethodInfo zombieChooserAwake,
            out UIPlantCardNC seedCard,
            out UIPlantCardNC zombieCard)
        {
            GameObject seedChooserObject = new GameObject("SeedChooser " + suffix);
            objects.Add(seedChooserObject);
            seedChooserObject.AddComponent<ChooserPanelViewAdapter>();
            SeedChooser seedChooser = seedChooserObject.AddComponent<SeedChooser>();
            GameObject seedPage = new GameObject("Seed Page " + suffix);
            objects.Add(seedPage);
            seedPage.transform.SetParent(seedChooserObject.transform);
            GameObject seedCardObject = new GameObject("Seed Card " + suffix);
            objects.Add(seedCardObject);
            seedCardObject.transform.SetParent(seedPage.transform);
            seedCardObject.AddComponent<UIPlantCardNCViewAdapter>();
            seedCard = seedCardObject.AddComponent<UIPlantCardNC>();
            cardAwake.Invoke(seedCard, null);
            seedChooser.Pages.Add(seedPage.transform);
            seedChooserAwake.Invoke(seedChooser, null);

            GameObject zombieChooserObject = new GameObject("ZombieChooser " + suffix);
            objects.Add(zombieChooserObject);
            zombieChooserObject.AddComponent<ChooserPanelViewAdapter>();
            ZombieChooser zombieChooser = zombieChooserObject.AddComponent<ZombieChooser>();
            GameObject zombiePage = new GameObject("Zombie Page " + suffix);
            objects.Add(zombiePage);
            zombiePage.transform.SetParent(zombieChooserObject.transform);
            GameObject zombieCardObject = new GameObject("Zombie Card " + suffix);
            objects.Add(zombieCardObject);
            zombieCardObject.transform.SetParent(zombiePage.transform);
            zombieCardObject.AddComponent<UIPlantCardNCViewAdapter>();
            zombieCard = zombieCardObject.AddComponent<UIPlantCardNC>();
            cardAwake.Invoke(zombieCard, null);
            zombieChooser.Pages.Add(zombiePage.transform);
            zombieChooserAwake.Invoke(zombieChooser, null);
        }

        private static void AssertBoundContext(
            FieldInfo contextField,
            UIPlantCardNC card,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(card), seedBank))
                throw new InvalidOperationException("SeedBank chooser context was not injected for " + order + ".");
        }

        private static void AssertUnboundContext(
            FieldInfo contextField,
            UIPlantCardNC card,
            string scenario)
        {
            if (contextField.GetValue(card) != null)
                throw new InvalidOperationException("UIPlantCardNC retained SeedBank context for " + scenario + ".");
        }

        private static void AssertBoundContext(
            FieldInfo contextField,
            ZombieChooser chooser,
            SeedBank seedBank,
            string scenario)
        {
            if (chooser == null || !ReferenceEquals(contextField.GetValue(chooser), seedBank))
                throw new InvalidOperationException("ZombieChooser did not receive SeedBank context for " + scenario + ".");
        }

        private static void AssertUnboundContext(
            FieldInfo contextField,
            ZombieChooser chooser,
            string scenario)
        {
            if (chooser != null && contextField.GetValue(chooser) != null)
                throw new InvalidOperationException("ZombieChooser retained SeedBank context for " + scenario + ".");
        }
    }
}
