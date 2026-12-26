using System.Collections.Generic;

/// <summary>Pure timing policy for automatic next-wave transitions.</summary>
public static class WaveTimingPolicy
{
    public static int CalculateAutoTime(IList<int> waveWeights, int nextWaveLossTime)
    {
        int totalWeight = 0;
        foreach (int weight in waveWeights)
            totalWeight += weight;

        totalWeight += totalWeight / 2 + nextWaveLossTime;
        int minimumTime = 50 + nextWaveLossTime;
        int selectedTime = totalWeight > minimumTime ? totalWeight : minimumTime;
        if (selectedTime < 10)
            return 10;
        return selectedTime > 85 ? 85 : selectedTime;
    }
}
