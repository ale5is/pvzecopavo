using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class WaveDurationCalculatorMigration
    {
        public static void ValidateCurrentProject()
        {
            string source = File.ReadAllText("Assets/Scripts/01_Gameplay/World/LVManager.cs") +
                File.ReadAllText("Assets/Scripts/01_Gameplay/World/LVManager.Waves.cs");
            if (!source.Contains("WaveDurationCalculator.Calculate(") ||
                source.Contains("int waveCount = LV.Instance.Weights[0].Count"))
                throw new InvalidOperationException("LVManager.AllTime must delegate total level duration to WaveDurationCalculator.");

            var weights = new List<List<int>>
            {
                new List<int> { 1, 2 },
                new List<int> { 3, 4 }
            };
            var bigWaves = new List<int> { 1 };
            AssertDuration(0, 12.9f, weights, bigWaves, 2, 5, 136, "first sublevel includes setup time");
            AssertDuration(1, 12.9f, weights, bigWaves, 2, 5, 124, "later sublevel excludes setup time");
            AssertDuration(0, 12.9f, weights, null, 2, 5, 132, "missing big-wave list");
            AssertDuration(0, 12.9f, weights, bigWaves, 0, 5, 136, "zero active maps");

            WaveDurationCalculationResult missing = WaveDurationCalculator.Calculate(0, 10f, null, bigWaves, 2, 5);
            WaveDurationCalculationResult insufficient = WaveDurationCalculator.Calculate(
                0, 10f, new List<List<int>> { new List<int> { 1, 2 } }, bigWaves, 2, 5);
            WaveDurationCalculationResult shortRow = WaveDurationCalculator.Calculate(
                0, 10f,
                new List<List<int>> { new List<int> { 1, 2 }, new List<int> { 1 } },
                bigWaves, 2, 5);
            if (missing.IsValid || missing.TotalTime != 0 || missing.Error != null ||
                insufficient.IsValid || insufficient.TotalTime != 0 || string.IsNullOrEmpty(insufficient.Error) ||
                shortRow.IsValid || shortRow.TotalTime != 0 || string.IsNullOrEmpty(shortRow.Error))
                throw new InvalidOperationException("Missing/invalid level weight data must preserve zero-time and error behavior.");

            Debug.Log("[WaveDurationCalculatorMigration] PASS: setup, big-wave delay, wave timing and malformed map data are preserved.");
        }

        private static void AssertDuration(
            int currentSubLevel,
            float setupTime,
            IList<List<int>> weights,
            IList<int> bigWaves,
            int mapCount,
            int nextWaveLossTime,
            int expected,
            string label)
        {
            WaveDurationCalculationResult result = WaveDurationCalculator.Calculate(
                currentSubLevel, setupTime, weights, bigWaves, mapCount, nextWaveLossTime);
            if (!result.IsValid || result.TotalTime != expected)
                throw new InvalidOperationException("Total level duration changed for " + label + ".");
        }
    }
}
