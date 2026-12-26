using System;
using System.Collections.Generic;
using SaveClass;

/// <summary>
/// Records profile statistics without depending on the lifetime of the statistics UI.
/// StatsManager remains the compatibility facade and forwards legacy writes here.
/// Statistics row creation and display are owned by StatsManagerPresentationAdapter.
/// </summary>
public static class StatsRecorder
{
    private static StatsAndAcvSave StatsSave =>
        GameManager.Instance != null ? GameManager.Instance.StatsAcvSave : null;

    public static void EnsureStatsCapacity()
    {
        if (GameManager.Instance == null)
            return;

        StatsAndAcvSave save = StatsSave;
        if (save == null)
            return;

        int requiredLength = Enum.GetValues(typeof(StatsEnum)).Length;
        if (save.OtherStats == null)
            save.OtherStats = new List<int>();

        while (save.OtherStats.Count < requiredLength)
            save.OtherStats.Add(0);
    }

    public static void AddStatsNum(StatsEnum stats, int addNum = 1)
    {
        EnsureStatsCapacity();

        StatsAndAcvSave save = StatsSave;
        if (save == null || save.OtherStats == null)
            return;

        int index = (int)stats;
        if (index < 0 || index >= save.OtherStats.Count)
            return;

        int previousValue = save.OtherStats[index];
        long updatedValue = (long)previousValue + addNum;
        save.OtherStats[index] =
            updatedValue > int.MaxValue
                ? int.MaxValue
                : updatedValue < int.MinValue
                    ? int.MinValue
                    : (int)updatedValue;

        if (stats == StatsEnum.EarnMoney && save.OtherStats[index] >= 1000000 &&
            AcvmentManager.Instance != null)
        {
            AcvmentManager.Instance.GetAchievement(Acvname.Money100w);
        }

        if (stats == StatsEnum.ClickMoney && save.OtherStats[index] >= 100 && previousValue < 100 &&
            AcvmentManager.Instance != null)
        {
            AcvmentManager.Instance.GetAchievement(Acvname.ClickMoney100);
        }
    }

    public static void ClearStatsNum(StatsEnum stats)
    {
        EnsureStatsCapacity();

        StatsAndAcvSave save = StatsSave;
        if (save == null || save.OtherStats == null)
            return;

        int index = (int)stats;
        if (index < 0 || index >= save.OtherStats.Count)
            return;

        save.OtherStats[index] = 0;
    }
}
