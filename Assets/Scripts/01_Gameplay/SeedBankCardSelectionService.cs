using System.Collections.Generic;

/// <summary>
/// Selection facts exposed by a card slot without depending on its view implementation.
/// </summary>
public interface ISeedBankCardSelectionSlot
{
    bool IsSelectionSlotAlive { get; }
    bool IsSelectorSelected { get; }
    bool IsChosen { get; }
    bool HasSelectionCard { get; }
    int SelectionCardId { get; }
    PlantType SelectionPlantType { get; }
    ZombieType SelectionZombieType { get; }
}

/// <summary>
/// Pure slot lookup and selector-index rules shared by local and remote banks.
/// Presentation and card mutations remain with the existing UI owners.
/// </summary>
public static class SeedBankCardSelectionService
{
    public static bool TryResolveNavigationIndex<T>(
        IReadOnlyList<T> cards,
        int currentIndex,
        int requestedIndex,
        bool selectorEnabled,
        bool isPaused,
        out int resolvedIndex)
        where T : class, ISeedBankCardSelectionSlot
    {
        resolvedIndex = currentIndex;
        if (!selectorEnabled || isPaused || cards == null || cards.Count == 0)
            return false;

        if (HasSelected(cards))
        {
            resolvedIndex = requestedIndex;
            if (resolvedIndex > cards.Count - 1)
                resolvedIndex = 0;
            if (resolvedIndex < 0)
                resolvedIndex = cards.Count - 1;
            if (resolvedIndex < 0)
                resolvedIndex = 0;
        }

        return true;
    }

    public static bool HasSelected<T>(IReadOnlyList<T> cards)
        where T : class, ISeedBankCardSelectionSlot
    {
        if (cards == null)
            return false;

        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] != null && cards[i].IsSelectionSlotAlive && cards[i].IsSelectorSelected)
                return true;
        }

        return false;
    }

    public static int FindFirstAvailableIndex<T>(IReadOnlyList<T> cards)
        where T : class, ISeedBankCardSelectionSlot
    {
        if (cards == null)
            return -1;

        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] != null && cards[i].IsSelectionSlotAlive && !cards[i].IsChosen)
                return i;
        }

        return -1;
    }

    public static int FindSelectedCardId<T>(
        IReadOnlyList<T> cards,
        PlantType plantType,
        ZombieType zombieType)
        where T : class, ISeedBankCardSelectionSlot
    {
        if (cards == null)
            return -1;

        for (int i = cards.Count - 1; i >= 0; i--)
        {
            T card = cards[i];
            if (card != null && card.IsSelectionSlotAlive && card.IsChosen && card.HasSelectionCard &&
                card.SelectionPlantType == plantType &&
                card.SelectionZombieType == zombieType)
            {
                return card.SelectionCardId;
            }
        }

        return -1;
    }

    public static int FindIndexByCardId<T>(IReadOnlyList<T> cards, int cardId)
        where T : class, ISeedBankCardSelectionSlot
    {
        if (cards == null)
            return -1;

        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] != null && cards[i].IsSelectionSlotAlive && cards[i].SelectionCardId == cardId)
                return i;
        }

        return -1;
    }
}
