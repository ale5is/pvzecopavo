using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class WaveWeightCalculatorMigration
    {
        public static void ValidateCurrentProject()
        {
            string source = File.ReadAllText("Assets/Scripts/01_Gameplay/World/LVManager.cs") +
                File.ReadAllText("Assets/Scripts/01_Gameplay/World/LVManager.Waves.cs");
            if (!source.Contains("WaveWeightCalculator.Calculate(") ||
                source.Contains("for (int i = 0; i < LV.Instance.Weights.Count; i++)"))
                throw new InvalidOperationException("LVManager.SumWeight must delegate to WaveWeightCalculator.");

            AssertWeight(new List<List<int>>
            {
                new List<int> { 1, 2, 3 },
                new List<int> { 4, 5, 6 }
            }, new List<int> { 1 }, 14, "skip one big-wave column");

            AssertWeight(new List<List<int>>
            {
                new List<int> { -5, 2 },
                new List<int> { 3, -7 }
            }, new List<int>(), 5, "negative weights clamp to zero");

            AssertWeight(new List<List<int>> { new List<int>() }, new List<int>(), 0, "empty wave row");
            WaveWeightCalculationResult shortRow = WaveWeightCalculator.Calculate(
                new List<List<int>> { new List<int> { 1, 2 }, new List<int> { 3 } },
                new List<int>());
            if (shortRow.IsValid || shortRow.TotalWeight != 0 || string.IsNullOrEmpty(shortRow.Error))
                throw new InvalidOperationException("Short weight rows must reset the total and report a validation error.");

            WaveWeightCalculationResult missing = WaveWeightCalculator.Calculate(null, new List<int>());
            WaveWeightCalculationResult missingBigWaves = WaveWeightCalculator.Calculate(
                new List<List<int>> { new List<int> { 1 } }, null);
            if (missing.IsValid || missing.TotalWeight != 0 || missing.Error != null ||
                missingBigWaves.IsValid || missingBigWaves.TotalWeight != 0 || missingBigWaves.Error != null)
                throw new InvalidOperationException("Missing level weight inputs must reset without an error message.");

            Debug.Log("[WaveWeightCalculatorMigration] PASS: big-wave exclusion, negative values, empty inputs and malformed rows are preserved.");
        }

        private static void AssertWeight(
            IList<List<int>> weights,
            IList<int> bigWaveNumbers,
            int expected,
            string label)
        {
            WaveWeightCalculationResult result = WaveWeightCalculator.Calculate(weights, bigWaveNumbers);
            if (!result.IsValid || result.TotalWeight != expected)
                throw new InvalidOperationException("Wave weight calculation changed for " + label + ".");
        }
    }
}
