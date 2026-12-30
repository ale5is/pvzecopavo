using System;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class SeedBankCardSelectionServiceMigration
    {
        private sealed class TestSlot : ISeedBankCardSelectionSlot
        {
            public bool IsSelectionSlotAlive { get; set; } = true;
            public bool IsSelectorSelected { get; set; }
            public bool IsChosen { get; set; }
            public bool HasSelectionCard { get; set; }
            public int SelectionCardId { get; set; }
            public PlantType SelectionPlantType { get; set; }
            public ZombieType SelectionZombieType { get; set; }
        }

        public static void ValidateCurrentProject()
        {
            TestSlot selected = new TestSlot
            {
                IsSelectorSelected = true,
                IsChosen = true,
                HasSelectionCard = true,
                SelectionCardId = 3,
                SelectionPlantType = (PlantType)7,
                SelectionZombieType = (ZombieType)2
            };
            TestSlot selectedLater = new TestSlot
            {
                IsChosen = true,
                HasSelectionCard = true,
                SelectionCardId = 8,
                SelectionPlantType = (PlantType)7,
                SelectionZombieType = (ZombieType)2
            };
            TestSlot available = new TestSlot { SelectionCardId = 9 };
            TestSlot destroyed = new TestSlot
            {
                IsSelectionSlotAlive = false,
                IsSelectorSelected = true,
                IsChosen = true,
                HasSelectionCard = true,
                SelectionCardId = 77,
                SelectionPlantType = (PlantType)7,
                SelectionZombieType = (ZombieType)2
            };
            TestSlot[] cards = { null, selected, selectedLater, destroyed, available };

            if (!SeedBankCardSelectionService.HasSelected(cards) ||
                SeedBankCardSelectionService.HasSelected<TestSlot>(null) ||
                SeedBankCardSelectionService.HasSelected(new[] { destroyed }))
                throw new InvalidOperationException("Selector-selected lookup did not preserve null and active-card behavior.");

            int resolved;
            if (SeedBankCardSelectionService.TryResolveNavigationIndex(
                    cards, 2, 99, false, false, out resolved) || resolved != 2 ||
                SeedBankCardSelectionService.TryResolveNavigationIndex(
                    cards, 2, 99, true, true, out resolved) || resolved != 2)
                throw new InvalidOperationException("Disabled/paused selector navigation changed the current index.");

            if (!SeedBankCardSelectionService.TryResolveNavigationIndex(
                    cards, 1, 99, true, false, out resolved) || resolved != 0 ||
                !SeedBankCardSelectionService.TryResolveNavigationIndex(
                    cards, 1, -1, true, false, out resolved) || resolved != 4)
                throw new InvalidOperationException("Selector navigation did not preserve forward/backward wrapping.");

            TestSlot[] noSelection = { available };
            if (!SeedBankCardSelectionService.TryResolveNavigationIndex(
                    noSelection, 7, 0, true, false, out resolved) || resolved != 7)
                throw new InvalidOperationException("Navigation without an active card unexpectedly changed the stored index.");

            if (SeedBankCardSelectionService.FindFirstAvailableIndex(cards) != 4 ||
                SeedBankCardSelectionService.FindFirstAvailableIndex<TestSlot>(null) != -1)
                throw new InvalidOperationException("First available slot lookup changed null/chosen filtering.");

            if (SeedBankCardSelectionService.FindSelectedCardId(
                    cards, (PlantType)7, (ZombieType)2) != 8 ||
                SeedBankCardSelectionService.FindSelectedCardId(
                    cards, (PlantType)5, (ZombieType)2) != -1)
                throw new InvalidOperationException("Selected card lookup did not preserve reverse-order match semantics.");

            if (SeedBankCardSelectionService.FindIndexByCardId(cards, 9) != 4 ||
                SeedBankCardSelectionService.FindIndexByCardId(cards, 100) != -1 ||
                SeedBankCardSelectionService.FindIndexByCardId(cards, 77) != -1 ||
                SeedBankCardSelectionService.FindIndexByCardId<TestSlot>(null, 9) != -1)
                throw new InvalidOperationException("CardId lookup did not preserve first-index and missing behavior.");

            Debug.Log("[SeedBankCardSelectionServiceMigration] PASS: selector guards/wrapping, inactive selection, free slots, reverse selected-card lookup and CardId lookup.");
        }
    }
}
