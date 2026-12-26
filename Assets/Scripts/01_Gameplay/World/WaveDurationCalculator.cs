using System.Collections.Generic;

/// <summary>Calculates a level's total planned duration from level data and the shared wave timing policy.</summary>
public static class WaveDurationCalculator
{
    public static WaveDurationCalculationResult Calculate(
        int currentSubLevel,
        float setupTimeSeconds,
        IList<List<int>> weights,
        IList<int> bigWaveNumbers,
        int mapCount,
        int nextWaveLossTime)
    {
        if (weights == null || weights.Count == 0 || weights[0] == null)
            return new WaveDurationCalculationResult(false, 0, null);

        int waveCount = weights[0].Count;
        if (weights.Count < mapCount)
        {
            return new WaveDurationCalculationResult(
                false,
                0,
                "LVManager: level weights do not contain an entry for every active map.");
        }

        for (int map = 0; map < mapCount; map++)
        {
            if (weights[map] == null || weights[map].Count < waveCount)
            {
                return new WaveDurationCalculationResult(
                    false,
                    0,
                    "LVManager: a level weight row is null or shorter than the first row.");
            }
        }

        int totalTime = currentSubLevel == 0 ? (int)setupTimeSeconds : 0;
        totalTime += bigWaveNumbers != null ? bigWaveNumbers.Count * 4 : 0;
        totalTime += waveCount * 5;

        for (int wave = 0; wave < waveCount; wave++)
        {
            var waveWeights = new List<int>();
            for (int map = 0; map < mapCount; map++)
                waveWeights.Add(weights[map][wave]);

            totalTime += WaveTimingPolicy.CalculateAutoTime(waveWeights, nextWaveLossTime);
        }

        return new WaveDurationCalculationResult(true, totalTime, null);
    }
}

public struct WaveDurationCalculationResult
{
    public bool IsValid { get; }
    public int TotalTime { get; }
    public string Error { get; }

    public WaveDurationCalculationResult(bool isValid, int totalTime, string error)
    {
        IsValid = isValid;
        TotalTime = totalTime;
        Error = error;
    }
}
