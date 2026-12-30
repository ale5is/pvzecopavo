using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Validates selected-card snapshot compatibility and bank-specific restore
    /// routing without invoking scene UI or writing player files.
    /// </summary>
    public static class SeedBankSelectionPersistenceMigration
    {
        private sealed class TestCard : ISeedBankSelectedCard
        {
            public bool HasSelection { get; set; }
            public bool IsImitaterSelection { get; set; }
            public PlantType SelectedPlantType { get; set; }
            public ZombieType SelectedZombieType { get; set; }
        }

        public static void ValidateCurrentProject()
        {
            List<ISeedBankSelectedCard> cards = new List<ISeedBankSelectedCard>
            {
                new TestCard
                {
                    HasSelection = true,
                    SelectedPlantType = PlantType.SunFlower,
                    SelectedZombieType = ZombieType.Nope
                },
                new TestCard
                {
                    HasSelection = true,
                    IsImitaterSelection = true,
                    SelectedPlantType = PlantType.SunFlower,
                    SelectedZombieType = ZombieType.Nope
                },
                new TestCard
                {
                    HasSelection = true,
                    SelectedPlantType = PlantType.Nope,
                    SelectedZombieType = ZombieType.BucketZombie
                },
                new TestCard
                {
                    HasSelection = false,
                    SelectedPlantType = PlantType.Nope,
                    SelectedZombieType = ZombieType.Nope
                },
                null
            };

            List<CardType> saved = new List<CardType>
            {
                new CardType(PlantType.WallNut, ZombieType.Nope)
            };
            SeedBankSelectionPersistenceService.Capture(cards, saved);
            if (saved.Count != 3 ||
                saved[0].plantType != PlantType.SunFlower ||
                saved[1].plantType != PlantType.Imitater ||
                saved[2].zombieType != ZombieType.BucketZombie)
            {
                throw new InvalidOperationException(
                    "Selected-card capture did not preserve order, Imitater identity or ignore empty slots.");
            }

            List<PlantType> plants = new List<PlantType>();
            List<ZombieType> zombies = new List<ZombieType>();
            Action<PlantType> selectPlant = plants.Add;
            Action<ZombieType> selectZombie = zombies.Add;

            SeedBankSelectionPersistenceService.Restore(
                saved, SeedBankType.SunBank, selectPlant, selectZombie);
            if (plants.Count != 2 || zombies.Count != 0)
                throw new InvalidOperationException(
                    "SunBank restore did not filter to plant selections.");

            plants.Clear();
            SeedBankSelectionPersistenceService.Restore(
                saved, SeedBankType.MoonBank, selectPlant, selectZombie);
            if (plants.Count != 0 || zombies.Count != 1 ||
                zombies[0] != ZombieType.BucketZombie)
            {
                throw new InvalidOperationException(
                    "MoonBank restore did not filter to zombie selections.");
            }

            plants.Clear();
            zombies.Clear();
            SeedBankSelectionPersistenceService.Restore(
                saved, SeedBankType.SunAndMoonBank, selectPlant, selectZombie);
            if (plants.Count != 2 || zombies.Count != 1)
                throw new InvalidOperationException(
                    "Combined-bank restore did not route both card categories.");

            Debug.Log("[SeedBankSelectionPersistenceMigration] PASS: ordered snapshot, Imitater identity, empty-slot filtering and Sun/Moon/combined restore routing.");
        }
    }
}
