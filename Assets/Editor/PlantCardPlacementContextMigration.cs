using System;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class PlantCardPlacementContextMigration
    {
        private sealed class TestContext : IPlantCardSeedBankContext
        {
            public int CurrentOrderNum => 17;
            public int? ResolvePlantCost(PlantType plantType) => 25;
            public void AdvanceOrder() { }
            public int? ResolveZombieCost(ZombieType zombieType) => 35;
            public bool CardSelector => true;
            public bool IsNoCooldown => false;
            public bool IsCooldownDown => false;
            public bool IsCardClickEnabled => true;
            public void SetDropCardCollidersEnabled(bool enabled) { }
            public void RemoveDropCard(PlantCard card) { }
            public void CancelCardSelection() { }
            public void PlaceLikeColumn(Grid grid, PlantType plantType, ZombieType zombieType,
                int spCode, string playerName, bool isRat) { }
            public void CancelAllCardPlacement(bool cancelSelection) { }
            public void SelectCard(PlantCard card) { }
            public PlantCard GetPreviousCard(PlantCard card) => null;
            public UIPlantCardNC GetPlantCardInfo(PlantType type) => null;
            public void ClearCardChoice(UIPlantCardNC cardInfo, PlantCard card) { }
        }

        public static void ValidateCurrentProject()
        {
            GameObject cardObject = new GameObject("PlantCard Placement Context Preview");
            try
            {
                PlantCard card = cardObject.AddComponent<PlantCard>();
                TestContext context = new TestContext();
                card.BindSeedBankContext(context);

                FieldInfo contextField = typeof(PlantCard).GetField(
                    "seedBankContext", BindingFlags.Instance | BindingFlags.NonPublic);

                if (!typeof(IPlantCardSeedBankContext).IsAssignableFrom(typeof(SeedBank)) ||
                    contextField == null || !contextField.IsNotSerialized ||
                    !ReferenceEquals(contextField.GetValue(card), context))
                    throw new InvalidOperationException("PlantCard/SeedBank context contract is not injected as a non-serialized runtime dependency.");

                Debug.Log("[PlantCardPlacementContextMigration] PASS: PlantCard receives the selection/lifecycle/placement context without serialized dependencies.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cardObject);
            }
        }
    }
}
