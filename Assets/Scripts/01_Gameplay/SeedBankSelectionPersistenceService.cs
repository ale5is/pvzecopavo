using System;
using System.Collections.Generic;

/// <summary>
/// Selection data required to persist a chosen SeedBank card without exposing
/// the card view component to the persistence rules.
/// </summary>
public interface ISeedBankSelectedCard
{
    bool HasSelection { get; }
    bool IsImitaterSelection { get; }
    PlantType SelectedPlantType { get; }
    ZombieType SelectedZombieType { get; }
}

public static class SeedBankSelectionPersistenceService
{
    public static void Capture(
        IReadOnlyList<ISeedBankSelectedCard> cards,
        IList<CardType> destination)
    {
        if (destination == null)
            return;

        destination.Clear();
        if (cards == null)
            return;

        for (int i = 0; i < cards.Count; i++)
        {
            ISeedBankSelectedCard card = cards[i];
            if (card == null || !card.HasSelection)
                continue;

            PlantType plantType = card.IsImitaterSelection
                ? PlantType.Imitater
                : card.SelectedPlantType;

            destination.Add(new CardType(plantType, card.SelectedZombieType));
        }
    }

    public static void Restore(
        IReadOnlyList<CardType> savedCards,
        SeedBankType bankType,
        Action<PlantType> selectPlant,
        Action<ZombieType> selectZombie)
    {
        if (savedCards == null)
            return;

        for (int i = 0; i < savedCards.Count; i++)
        {
            CardType card = savedCards[i];
            if (card.plantType != PlantType.Nope)
            {
                if (bankType == SeedBankType.SunBank ||
                    bankType == SeedBankType.SunAndMoonBank)
                {
                    selectPlant?.Invoke(card.plantType);
                }
            }
            else if (card.zombieType != ZombieType.Nope &&
                     (bankType == SeedBankType.MoonBank ||
                      bankType == SeedBankType.SunAndMoonBank))
            {
                selectZombie?.Invoke(card.zombieType);
            }
        }
    }
}
