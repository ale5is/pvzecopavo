using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Runtime-contract checks for card cooldown ownership. Uses fake cards so
    /// no scene objects, coroutines, or network state are touched.
    /// </summary>
    public static class SeedBankCooldownServiceMigration
    {
        private sealed class TestCard : ISeedBankCooldownCard
        {
            public int CooldownCardId { get; set; }
            public PlantType CooldownPlantType { get; set; }
            public float RemainingCooldown { get; set; }
            public bool CanPlace { get; set; }
        }

        public static void ValidateCurrentProject()
        {
            List<ISeedBankCooldownCard> cards = new List<ISeedBankCooldownCard>
            {
                new TestCard
                {
                    CooldownCardId = 4,
                    CooldownPlantType = PlantType.PeaShooter,
                    RemainingCooldown = 3f,
                    CanPlace = true
                },
                new TestCard
                {
                    CooldownCardId = 5,
                    CooldownPlantType = PlantType.PeaShooter,
                    RemainingCooldown = 7f,
                    CanPlace = true
                }
            };

            int publishedCardId = -1;
            bool clientResult = SeedBankCooldownService.ClearCooldown(
                cards,
                PlantType.PeaShooter,
                true,
                cardId => publishedCardId = cardId);
            if (clientResult || cards[0].RemainingCooldown != 3f || publishedCardId != -1)
                throw new InvalidOperationException(
                    "Client cooldown reset was not rejected before mutation/publication.");

            bool hostResult = SeedBankCooldownService.ClearCooldown(
                cards,
                PlantType.PeaShooter,
                false,
                cardId => publishedCardId = cardId);
            if (!hostResult || cards[0].RemainingCooldown != 0f ||
                cards[1].RemainingCooldown != 7f || publishedCardId != 4)
            {
                throw new InvalidOperationException(
                    "Authoritative cooldown reset did not clear and publish only the first matching card.");
            }

            SeedBankCooldownService.ClearFailedCooldown(cards, 5);
            if (cards[1].RemainingCooldown != 0f)
                throw new InvalidOperationException(
                    "Failed placement cooldown reset did not target the requested CardId.");

            SeedBankCooldownService.StartAllCooldowns(cards);
            if (cards[0].CanPlace || cards[1].CanPlace)
                throw new InvalidOperationException(
                    "StartAllCooldowns did not disable placement on every card.");

            cards[0].RemainingCooldown = 2f;
            cards[1].RemainingCooldown = 4f;
            SeedBankCooldownService.ClearAllCooldowns(cards);
            if (cards[0].RemainingCooldown != 0f || cards[1].RemainingCooldown != 0f)
                throw new InvalidOperationException(
                    "ClearAllCooldowns did not clear every card timer.");

            Debug.Log("[SeedBankCooldownServiceMigration] PASS: client authority guard, first-match host publication, failed-card reset and bulk cooldown operations.");
        }
    }
}
