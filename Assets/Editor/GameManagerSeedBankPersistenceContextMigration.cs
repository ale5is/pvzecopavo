using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class GameManagerSeedBankPersistenceContextMigration
    {
        private sealed class TestPersistenceContext : ISeedBankPersistenceContext
        {
            public List<CardType> LastSelectCard { get; set; } = new List<CardType>();
            public bool IsCooldownDown { get; set; }
            public bool CardSelector => false;
            public int SaveCalls { get; private set; }
            public int LoadCalls { get; private set; }

            public void SaveSelectedCard()
            {
                SaveCalls++;
            }

            public void LoadLastCard()
            {
                LoadCalls++;
            }
        }

        public static void ValidateCurrentProject()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo contextField = typeof(GameManager).GetField(
                "seedBankPersistenceContext", privateInstance);
            MethodInfo trySaveSelectedCard = typeof(GameManager).GetMethod(
                "TrySaveSelectedCard", BindingFlags.Instance | BindingFlags.Public);
            MethodInfo tryLoadLastCard = typeof(GameManager).GetMethod(
                "TryLoadLastCard", BindingFlags.Instance | BindingFlags.Public);
            MethodInfo bindExisting = typeof(GameManager).GetMethod(
                "BindExistingSeedBankPersistenceContext", privateInstance);
            MethodInfo seedBankAwake = typeof(SeedBank).GetMethod("Awake", privateInstance);
            MethodInfo seedBankOnDestroy = typeof(SeedBank).GetMethod("OnDestroy", privateInstance);
            if (contextField == null || !contextField.IsNotSerialized || trySaveSelectedCard == null ||
                tryLoadLastCard == null || bindExisting == null ||
                seedBankAwake == null || seedBankOnDestroy == null ||
                !typeof(ISeedBankPersistenceContext).IsAssignableFrom(typeof(SeedBank)))
                throw new InvalidOperationException("GameManager/SeedBank persistence context contract is incomplete.");

            GameObject gameFirstObject = new GameObject("GameManager SeedBank Game First");
            GameObject bankSecondObject = new GameObject("GameManager SeedBank Bank Second");
            GameObject bankFirstObject = new GameObject("GameManager SeedBank Bank First");
            GameObject gameSecondObject = new GameObject("GameManager SeedBank Game Second");
            ISeedBankPersistenceContext previousContext = SeedBankPersistenceContextRegistry.Current;

            try
            {
                SeedBankPersistenceContextRegistry.Unregister(previousContext);
                GameManager.Instance = null;
                SeedBank.Instance = null;
                GameManager gameFirst = gameFirstObject.AddComponent<GameManager>();
                GameManager.Instance = gameFirst;
                bindExisting.Invoke(gameFirst, null);
                SeedBank bankSecond = bankSecondObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankSecond, null);
                if (!ReferenceEquals(SeedBankPersistenceContextRegistry.Current, bankSecond))
                    throw new InvalidOperationException("SeedBank did not register the persistence context.");
                AssertBoundContext(contextField, gameFirst, bankSecond,
                    "GameManager composition before SeedBank Awake");

                seedBankOnDestroy.Invoke(bankSecond, null);
                UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (contextField.GetValue(gameFirst) != null)
                    throw new InvalidOperationException("GameManager retained the destroyed SeedBank persistence context.");

                GameManager.Instance = null;
                SeedBank.Instance = null;
                UnityEngine.Object.DestroyImmediate(gameFirstObject);

                SeedBank bankFirst = bankFirstObject.AddComponent<SeedBank>();
                seedBankAwake.Invoke(bankFirst, null);
                GameManager gameSecond = gameSecondObject.AddComponent<GameManager>();
                GameManager.Instance = gameSecond;
                bindExisting.Invoke(gameSecond, null);
                if (!ReferenceEquals(SeedBankPersistenceContextRegistry.Current, bankFirst))
                    throw new InvalidOperationException("GameManager composition changed the current SeedBank persistence context.");
                AssertBoundContext(contextField, gameSecond, bankFirst,
                    "SeedBank Awake before GameManager composition");

                seedBankOnDestroy.Invoke(bankFirst, null);
                UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (contextField.GetValue(gameSecond) != null)
                    throw new InvalidOperationException("GameManager did not unbind the matching SeedBank persistence context.");

                TestPersistenceContext testContext = new TestPersistenceContext();
                contextField.SetValue(gameSecond, testContext);
                if (!gameSecond.TrySaveSelectedCard() || testContext.SaveCalls != 1)
                    throw new InvalidOperationException("GameManager did not forward SaveSelectedCard to the bound context.");
                if (!gameSecond.TryLoadLastCard() || testContext.LoadCalls != 1)
                    throw new InvalidOperationException("GameManager did not forward LoadLastCard to the bound context.");
                contextField.SetValue(gameSecond, null);
                if (gameSecond.TrySaveSelectedCard())
                    throw new InvalidOperationException("GameManager reported a successful save without a bound context.");
                if (gameSecond.TryLoadLastCard())
                    throw new InvalidOperationException("GameManager reported a successful load without a bound context.");

                Debug.Log("[GameManagerSeedBankPersistenceContextMigration] PASS: persistence context binds in either Awake order, unbinds the matching SeedBank, and forwards SaveSelectedCard/LoadLastCard only when bound.");
            }
            finally
            {
                GameManager.Instance = null;
                SeedBank.Instance = null;
                SeedBankPersistenceContextRegistry.Unregister(SeedBankPersistenceContextRegistry.Current);
                if (previousContext is UnityEngine.Object previousObject && previousObject == null)
                    previousContext = null;
                if (previousContext != null)
                    SeedBankPersistenceContextRegistry.Register(previousContext);
                if (bankSecondObject != null) UnityEngine.Object.DestroyImmediate(bankSecondObject);
                if (gameFirstObject != null) UnityEngine.Object.DestroyImmediate(gameFirstObject);
                if (bankFirstObject != null) UnityEngine.Object.DestroyImmediate(bankFirstObject);
                if (gameSecondObject != null) UnityEngine.Object.DestroyImmediate(gameSecondObject);
            }
        }

        private static void AssertBoundContext(
            FieldInfo contextField,
            GameManager manager,
            SeedBank seedBank,
            string order)
        {
            if (!ReferenceEquals(contextField.GetValue(manager), seedBank))
                throw new InvalidOperationException("SeedBank persistence context was not injected for " + order + ".");
        }
    }
}
