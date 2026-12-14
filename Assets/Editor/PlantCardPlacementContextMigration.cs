using System;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class PlantCardPlacementContextMigration
    {
        private sealed class TestPlantContext : IPlantPlacementContext
        {
            public int CurrentOrderNum => 17;
            public int? ResolvePlantCost(PlantType plantType) => 25;
            public void AdvanceOrder() { }
        }

        private sealed class TestZombieContext : IZombiePlacementContext
        {
            public int? ResolveZombieCost(ZombieType zombieType) => 35;
        }

        public static void ValidateCurrentProject()
        {
            GameObject cardObject = new GameObject("PlantCard Placement Context Preview");
            try
            {
                PlantCard card = cardObject.AddComponent<PlantCard>();
                TestPlantContext plantContext = new TestPlantContext();
                TestZombieContext zombieContext = new TestZombieContext();
                card.BindPlacementContexts(plantContext, zombieContext);

                FieldInfo plantField = typeof(PlantCard).GetField(
                    "plantPlacementContext", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo zombieField = typeof(PlantCard).GetField(
                    "zombiePlacementContext", BindingFlags.Instance | BindingFlags.NonPublic);

                if (plantField == null || zombieField == null ||
                    !ReferenceEquals(plantField.GetValue(card), plantContext) ||
                    !ReferenceEquals(zombieField.GetValue(card), zombieContext))
                    throw new InvalidOperationException("PlantCard did not retain both injected placement context ports.");

                Debug.Log("[PlantCardPlacementContextMigration] PASS: PlantCard receives plant/zombie placement ports without serialized dependencies.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cardObject);
            }
        }
    }
}
