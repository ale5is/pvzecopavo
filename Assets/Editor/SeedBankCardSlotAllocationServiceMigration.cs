using System;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class SeedBankCardSlotAllocationServiceMigration
    {
        private sealed class TestSlot : ISeedBankCardSlotAvailability
        {
            public bool IsCardSlotAlive { get; set; } = true;
            public bool IsCardSlotEmpty { get; set; }
        }

        public static void ValidateCurrentProject()
        {
            TestSlot deadEmpty = new TestSlot { IsCardSlotAlive = false, IsCardSlotEmpty = true };
            TestSlot occupied = new TestSlot { IsCardSlotEmpty = false };
            TestSlot empty = new TestSlot { IsCardSlotEmpty = true };
            TestSlot[] slots = { null, deadEmpty, occupied, empty };

            if (SeedBankCardSlotAllocationService.FindFirstEmptySlot(slots) != 3 ||
                SeedBankCardSlotAllocationService.FindFirstEmptySlot<TestSlot>(null) != -1 ||
                SeedBankCardSlotAllocationService.FindFirstEmptySlot(new[] { occupied }) != -1 ||
                SeedBankCardSlotAllocationService.FindFirstEmptySlot(new[] { deadEmpty }) != -1)
                throw new InvalidOperationException("First empty slot lookup changed order, null or destroyed-slot semantics.");

            if (!SeedBankCardSlotAllocationService.CanCreateSlot(true, 14, 15) ||
                SeedBankCardSlotAllocationService.CanCreateSlot(true, 15, 15) ||
                SeedBankCardSlotAllocationService.CanCreateSlot(false, 14, 15) ||
                SeedBankCardSlotAllocationService.CanCreateSlot(true, 16, 15))
                throw new InvalidOperationException("Card slot capacity/permission boundary changed.");

            Debug.Log("[SeedBankCardSlotAllocationServiceMigration] PASS: first empty slot ordering, destroyed/null filtering and 15-slot capacity.");
        }
    }
}
