using System;
using System.Collections.Generic;

/// <summary>
/// Minimal card state required by gameplay cooldown operations. The view keeps
/// its own presentation/coroutine implementation behind this contract.
/// </summary>
public interface ISeedBankCooldownCard
{
    int CooldownCardId { get; }
    PlantType CooldownPlantType { get; }
    float RemainingCooldown { get; set; }
    bool CanPlace { get; set; }
}

/// <summary>
/// Gameplay-side operations over selected SeedBank cards. Multiplayer
/// publication is supplied by the authoritative caller, not by the service.
/// </summary>
public static class SeedBankCooldownService
{
    public static bool ClearCooldown(
        IReadOnlyList<ISeedBankCooldownCard> cards,
        PlantType plantType,
        bool isClient,
        Action<int> publishAuthoritativeReset)
    {
        if (isClient || cards == null)
            return false;

        for (int i = 0; i < cards.Count; i++)
        {
            ISeedBankCooldownCard card = cards[i];
            if (card == null ||
                card.CooldownPlantType != plantType ||
                card.RemainingCooldown <= 0f)
            {
                continue;
            }

            card.RemainingCooldown = 0f;
            publishAuthoritativeReset?.Invoke(card.CooldownCardId);
            return true;
        }

        return false;
    }

    public static void ClearFailedCooldown(
        IReadOnlyList<ISeedBankCooldownCard> cards,
        int cardId)
    {
        if (cards == null)
            return;

        for (int i = 0; i < cards.Count; i++)
        {
            ISeedBankCooldownCard card = cards[i];
            if (card != null && card.CooldownCardId == cardId)
            {
                card.RemainingCooldown = 0f;
                return;
            }
        }
    }

    public static void StartAllCooldowns(
        IReadOnlyList<ISeedBankCooldownCard> cards)
    {
        if (cards == null)
            return;

        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] != null)
                cards[i].CanPlace = false;
        }
    }

    public static void ClearAllCooldowns(
        IReadOnlyList<ISeedBankCooldownCard> cards)
    {
        if (cards == null)
            return;

        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] != null)
                cards[i].RemainingCooldown = 0f;
        }
    }
}
