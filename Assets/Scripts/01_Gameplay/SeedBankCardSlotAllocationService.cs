using System.Collections.Generic;

/// <summary>
/// Slot occupancy exposed without depending on a concrete view component.
/// </summary>
public interface ISeedBankCardSlotAvailability
{
    bool IsCardSlotAlive { get; }
    bool IsCardSlotEmpty { get; }
}

/// <summary>
/// Pure allocation rules; prefab instantiation, layout and card mutation stay in SeedBank.
/// </summary>
public static class SeedBankCardSlotAllocationService
{
    public static int FindFirstEmptySlot<T>(IReadOnlyList<T> slots)
        where T : class, ISeedBankCardSlotAvailability
    {
        if (slots == null)
            return -1;

        for (int i = 0; i < slots.Count; i++)
        {
            T slot = slots[i];
            if (slot != null && slot.IsCardSlotAlive && slot.IsCardSlotEmpty)
                return i;
        }

        return -1;
    }

    public static bool CanCreateSlot(bool canAddSlot, int currentSlotCount, int maxSlotCount)
    {
        return canAddSlot && currentSlotCount < maxSlotCount;
    }
}
