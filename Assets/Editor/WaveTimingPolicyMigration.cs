using System;
using System.Collections.Generic;
using System.IO;

namespace Pavo.EditorAudit
{
    public static class WaveTimingPolicyMigration
    {
        public static void ValidateCurrentProject()
        {
            string source = File.ReadAllText("Assets/Scripts/01_Gameplay/World/LVManager.cs") +
                File.ReadAllText("Assets/Scripts/01_Gameplay/World/LVManager.Waves.cs");
            string durationSource = File.ReadAllText("Assets/Scripts/01_Gameplay/World/WaveDurationCalculator.cs");
            if (!source.Contains("WaveTimingPolicy.CalculateAutoTime(waveWeights, LV.Instance.NextWaveLossTime)") ||
                !durationSource.Contains("WaveTimingPolicy.CalculateAutoTime(waveWeights, nextWaveLossTime)") ||
                source.Contains("GetAutoTime("))
                throw new InvalidOperationException("LVManager must delegate auto-wave timing to WaveTimingPolicy.");

            AssertTime(new List<int>(), 0, 50, "empty weights");
            AssertTime(new List<int> { 10, 20 }, 5, 55, "normal weights");
            AssertTime(new List<int> { 100, 100, 100 }, 10, 85, "upper clamp");
            AssertTime(new List<int> { -10 }, 0, 50, "negative weights");
            AssertTime(new List<int>(), -100, 10, "lower clamp");
            AssertTime(new List<int>(), 100, 85, "loss-time upper clamp");
            AssertTime(new List<int> { 1 }, 0, 50, "minimum time");
        }

        private static void AssertTime(IList<int> weights, int lossTime, int expected, string label)
        {
            int actual = WaveTimingPolicy.CalculateAutoTime(weights, lossTime);
            if (actual != expected)
                throw new InvalidOperationException("Automatic wave timing changed for " + label + ": " + actual + " != " + expected + ".");
        }
    }
}
