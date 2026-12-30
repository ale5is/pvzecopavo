using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class VaseSeedBankContextMigration
    {
        public static void ValidateCurrentProject()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo managerContextField = typeof(LvItemManager).GetField(
                "seedBankVaseContext", privateInstance);
            FieldInfo vaseContextField = typeof(Vase).GetField(
                "seedBankContext", privateInstance);
            MethodInfo managerAwake = typeof(LvItemManager).GetMethod("Awake", privateInstance);
            MethodInfo managerOnDestroy = typeof(LvItemManager).GetMethod("OnDestroy", privateInstance);
            MethodInfo seedBankAwake = typeof(SeedBank).GetMethod("Awake", privateInstance);
            MethodInfo seedBankOnDestroy = typeof(SeedBank).GetMethod("OnDestroy", privateInstance);
            MethodInfo vaseCreateInit = typeof(Vase).GetMethod("CreateInit", BindingFlags.Instance | BindingFlags.Public);

            if (managerContextField == null || !managerContextField.IsNotSerialized ||
                vaseContextField == null || !vaseContextField.IsNotSerialized ||
                managerAwake == null || managerOnDestroy == null || seedBankAwake == null || seedBankOnDestroy == null ||
                vaseCreateInit == null || vaseCreateInit.GetParameters().Length != 3 ||
                !typeof(ISeedBankVaseContext).IsAssignableFrom(typeof(SeedBank)))
            {
                throw new InvalidOperationException("Vase SeedBank context contract is incomplete.");
            }

            SeedBank previousSeedBank = SeedBank.Instance;
            LvItemManager previousManager = LvItemManager.Instance;
            SeedChooser previousSeedChooser = SeedChooser.Instance;
            ZombieChooser previousZombieChooser = ZombieChooser.Instance;
            ISeedBankVaseContext previousVaseContext = SeedBankVaseContextRegistry.Current;
            List<GameObject> objects = new List<GameObject>();
            try
            {
                SeedBankVaseContextRegistry.Unregister(previousVaseContext);
                SeedBank.Instance = null;
                LvItemManager.Instance = null;
                SeedChooser.Instance = null;
                ZombieChooser.Instance = null;

                LvItemManager managerFirst = CreateManager("Vase Context Manager First", objects, managerAwake);
                GameObject vaseFirstObject = new GameObject("Vase Context Existing First");
                objects.Add(vaseFirstObject);
                Vase vaseFirst = vaseFirstObject.AddComponent<Vase>();
                managerFirst.AllVase.Add(vaseFirst);
                SeedBank bankSecond = CreateSeedBank("Vase Context SeedBank Second", objects, seedBankAwake);
                if (!ReferenceEquals(SeedBankVaseContextRegistry.Current, bankSecond))
                    throw new InvalidOperationException("SeedBank did not register the vase context.");
                AssertContext(managerContextField, managerFirst, bankSecond,
                    "LvItemManager Awake before SeedBank Awake");
                AssertVaseContext(vaseContextField, vaseFirst, bankSecond,
                    "existing vase after SeedBank Awake");
                seedBankOnDestroy.Invoke(bankSecond, null);
                AssertUnbound(managerContextField, managerFirst, "SeedBank destruction after manager-first Awake");
                AssertVaseUnbound(vaseContextField, vaseFirst, "existing vase after SeedBank destruction");
                if (SeedBankVaseContextRegistry.Current != null)
                    throw new InvalidOperationException("SeedBank vase context registry was not cleared on destruction.");
                managerOnDestroy.Invoke(managerFirst, null);

                LvItemManager.Instance = null;
                SeedBank.Instance = null;

                SeedBank bankFirst = CreateSeedBank("Vase Context SeedBank First", objects, seedBankAwake);
                if (!ReferenceEquals(SeedBankVaseContextRegistry.Current, bankFirst))
                    throw new InvalidOperationException("SeedBank-first Awake did not register the vase context.");
                LvItemManager managerSecond = CreateManager("Vase Context Manager Second", objects, managerAwake);
                AssertContext(managerContextField, managerSecond, bankFirst,
                    "SeedBank Awake before LvItemManager Awake");
                GameObject vaseSecondObject = new GameObject("Vase Context Existing Second");
                objects.Add(vaseSecondObject);
                Vase vaseSecond = vaseSecondObject.AddComponent<Vase>();
                managerSecond.AllVase.Add(vaseSecond);
                managerSecond.BindSeedBankVaseContext(bankFirst);
                AssertVaseContext(vaseContextField, vaseSecond, bankFirst,
                    "vase bound after LvItemManager Awake");
                seedBankOnDestroy.Invoke(bankFirst, null);
                AssertUnbound(managerContextField, managerSecond, "SeedBank destruction after SeedBank-first Awake");
                AssertVaseUnbound(vaseContextField, vaseSecond, "existing vase after SeedBank destruction");
                managerOnDestroy.Invoke(managerSecond, null);

                Debug.Log("[VaseSeedBankContextMigration] PASS: LvItemManager binds SeedBank in either Awake order, unbinds by identity, and Vase stores a nonserialized injected context.");
            }
            finally
            {
                SeedBankVaseContextRegistry.Unregister(SeedBankVaseContextRegistry.Current);
                if (previousVaseContext is UnityEngine.Object previousVaseObject && previousVaseObject == null)
                    previousVaseContext = null;
                if (previousVaseContext != null)
                    SeedBankVaseContextRegistry.Register(previousVaseContext);
                SeedBank.Instance = previousSeedBank;
                LvItemManager.Instance = previousManager;
                SeedChooser.Instance = previousSeedChooser;
                ZombieChooser.Instance = previousZombieChooser;
                for (int i = objects.Count - 1; i >= 0; i--)
                {
                    if (objects[i] != null)
                        UnityEngine.Object.DestroyImmediate(objects[i]);
                }
            }
        }

        private static LvItemManager CreateManager(
            string name,
            List<GameObject> objects,
            MethodInfo awake)
        {
            GameObject gameObject = new GameObject(name);
            objects.Add(gameObject);
            LvItemManager manager = gameObject.AddComponent<LvItemManager>();
            awake.Invoke(manager, null);
            return manager;
        }

        private static SeedBank CreateSeedBank(
            string name,
            List<GameObject> objects,
            MethodInfo awake)
        {
            GameObject gameObject = new GameObject(name);
            objects.Add(gameObject);
            SeedBank bank = gameObject.AddComponent<SeedBank>();
            awake.Invoke(bank, null);
            return bank;
        }

        private static void AssertContext(
            FieldInfo contextField,
            LvItemManager manager,
            SeedBank bank,
            string scenario)
        {
            if (!ReferenceEquals(contextField.GetValue(manager), bank))
                throw new InvalidOperationException("LvItemManager did not bind the SeedBank context for " + scenario + ".");
        }

        private static void AssertUnbound(
            FieldInfo contextField,
            LvItemManager manager,
            string scenario)
        {
            if (contextField.GetValue(manager) != null)
                throw new InvalidOperationException("LvItemManager retained a stale SeedBank context for " + scenario + ".");
        }

        private static void AssertVaseContext(
            FieldInfo contextField,
            Vase vase,
            SeedBank bank,
            string scenario)
        {
            if (!ReferenceEquals(contextField.GetValue(vase), bank))
                throw new InvalidOperationException("Vase did not receive SeedBank context for " + scenario + ".");
        }

        private static void AssertVaseUnbound(
            FieldInfo contextField,
            Vase vase,
            string scenario)
        {
            if (contextField.GetValue(vase) != null)
                throw new InvalidOperationException("Vase retained a stale SeedBank context for " + scenario + ".");
        }
    }
}
