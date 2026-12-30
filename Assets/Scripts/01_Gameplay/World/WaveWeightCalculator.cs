using System.Collections.Generic;

/// <summary>Calculates total non-big-wave spawn weight without accessing scene state.</summary>
public static class WaveWeightCalculator
{
    public static WaveWeightCalculationResult Calculate(IList<List<int>> weights, IList<int> bigWaveNumbers)
    {
        if (weights == null || weights.Count == 0 || weights[0] == null || bigWaveNumbers == null)
            return new WaveWeightCalculationResult(false, 0, null);

        int waveCount = weights[0].Count;
        for (int i = 0; i < weights.Count; i++)
        {
            if (weights[i] == null || weights[i].Count < waveCount)
            {
                return new WaveWeightCalculationResult(
                    false,
                    0,
                    "LVManager: invalid level weight row; total weight was reset.");
            }
        }

        int totalWeight = 0;
        int bigWave = 0;
        for (int wave = 0; wave < waveCount; wave++)
        {
            if (bigWave < bigWaveNumbers.Count && wave == bigWaveNumbers[bigWave])
            {
                bigWave++;
                continue;
            }

            for (int map = 0; map < weights.Count; map++)
            {
                int weight = weights[map][wave];
                totalWeight += weight > 0 ? weight : 0;
            }
        }

        return new WaveWeightCalculationResult(true, totalWeight, null);
    }
}

public struct WaveWeightCalculationResult
{
    public bool IsValid { get; }
    public int TotalWeight { get; }
    public string Error { get; }

    public WaveWeightCalculationResult(bool isValid, int totalWeight, string error)
    {
        IsValid = isValid;
        TotalWeight = totalWeight;
        Error = error;
    }
}
