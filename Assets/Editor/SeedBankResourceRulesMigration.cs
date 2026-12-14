using System;
using UnityEngine;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Exhaustively checks resource summon rules for every bank and seed-bank
    /// mode, including the legacy null-level behavior.
    /// </summary>
    public static class SeedBankResourceRulesMigration
    {
        public static void ValidateCurrentProject()
        {
            BankType[] banks =
            {
                BankType.Nope,
                BankType.Normal,
                BankType.ConveryorBelt,
                BankType.SlotMachine
            };
            SeedBankType[] seedBanks =
            {
                SeedBankType.SunBank,
                SeedBankType.MoonBank,
                SeedBankType.SunAndMoonBank
            };

            for (int i = 0; i < banks.Length; i++)
            {
                for (int j = 0; j < seedBanks.Length; j++)
                {
                    bool resourceBank = banks[i] == BankType.Normal ||
                        banks[i] == BankType.SlotMachine;
                    bool expectedSun = resourceBank &&
                        (seedBanks[j] == SeedBankType.SunBank ||
                         seedBanks[j] == SeedBankType.SunAndMoonBank);
                    bool expectedMoon = resourceBank &&
                        (seedBanks[j] == SeedBankType.MoonBank ||
                         seedBanks[j] == SeedBankType.SunAndMoonBank);

                    if (SeedBankResourceRules.NeedsSun(banks[i], seedBanks[j]) != expectedSun ||
                        SeedBankResourceRules.NeedsMoon(banks[i], seedBanks[j]) != expectedMoon)
                    {
                        throw new InvalidOperationException(
                            "Resource summon rule mismatch for " + banks[i] + "/" + seedBanks[j] + ".");
                    }
                }
            }

            if (SeedBankResourceRules.NeedsSun((LV)null) ||
                SeedBankResourceRules.NeedsMoon((LV)null))
            {
                throw new InvalidOperationException(
                    "Null LV must preserve the legacy false resource-summon behavior.");
            }

            Debug.Log("[SeedBankResourceRulesMigration] PASS: all bank/seed-bank combinations and null-level compatibility.");
        }
    }
}
