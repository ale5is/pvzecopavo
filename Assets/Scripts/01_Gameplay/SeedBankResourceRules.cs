/// <summary>
/// Bank-mode resource rules shared by world gameplay and SeedBank's legacy
/// compatibility properties.
/// </summary>
public static class SeedBankResourceRules
{
    public static bool NeedsSun(LV level)
    {
        return level != null && NeedsSun(level.CurrBankType, level.CurrSeedBankType);
    }

    public static bool NeedsMoon(LV level)
    {
        return level != null && NeedsMoon(level.CurrBankType, level.CurrSeedBankType);
    }

    public static bool NeedsSun(BankType bankType, SeedBankType seedBankType)
    {
        return IsResourceBank(bankType) &&
            (seedBankType == SeedBankType.SunBank ||
             seedBankType == SeedBankType.SunAndMoonBank);
    }

    public static bool NeedsMoon(BankType bankType, SeedBankType seedBankType)
    {
        return IsResourceBank(bankType) &&
            (seedBankType == SeedBankType.MoonBank ||
             seedBankType == SeedBankType.SunAndMoonBank);
    }

    private static bool IsResourceBank(BankType bankType)
    {
        return bankType == BankType.Normal || bankType == BankType.SlotMachine;
    }
}
