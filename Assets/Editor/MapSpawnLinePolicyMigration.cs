using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class MapSpawnLinePolicyMigration
{
    public static void ValidateCurrentProject()
    {
        string mapBasePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapBase.cs"));
        string mapBaseSource = File.ReadAllText(mapBasePath);
        Require(mapBaseSource.Contains("MapSpawnLinePolicy.GetRandomLine(") &&
            !mapBaseSource.Contains("SpawnZombieLine.Shuffle()"),
            "MapBase.GetRandomLine must retain its facade while delegating the selection algorithm.");

        UnityEngine.Random.State previousRandomState = UnityEngine.Random.state;
        try
        {
            const int seed = 39173;
            List<int> limits = new List<int> { 1, 3 };
            List<int> expectedRemaining = null;
            List<int> actualRemaining = null;
            List<int> expected = new List<int>();
            List<int> actual = new List<int>();

            UnityEngine.Random.InitState(seed);
            for (int i = 0; i < 8; i++)
                expected.Add(LegacyGetRandomLine(5, 1, ref expectedRemaining, limits));

            UnityEngine.Random.InitState(seed);
            for (int i = 0; i < 8; i++)
                actual.Add(MapSpawnLinePolicy.GetRandomLine(5, 1, ref actualRemaining, limits));

            Require(expected.Count == actual.Count, "Spawn-line result count changed.");
            for (int i = 0; i < expected.Count; i++)
                Require(expected[i] == actual[i], "Seeded spawn-line selection order changed at request " + i + ".");
            Require(expectedRemaining != null && actualRemaining != null &&
                expectedRemaining.Count == actualRemaining.Count,
                "Spawn-line remaining queue length changed.");
            for (int i = 0; i < expectedRemaining.Count; i++)
                Require(expectedRemaining[i] == actualRemaining[i], "Spawn-line remaining queue order changed.");

            List<int> allLimits = new List<int> { 0, 1, 2 };
            List<int> excludedLines = null;
            UnityEngine.Random.InitState(seed);
            Require(MapSpawnLinePolicy.GetRandomLine(3, 1, ref excludedLines, allLimits) == -1 &&
                excludedLines != null && excludedLines.Count == 0,
                "All excluded lines must be consumed and return -1.");

            List<int> noLines = null;
            Require(MapSpawnLinePolicy.GetRandomLine(0, 1, ref noLines, allLimits) == -1 && noLines == null,
                "A map with no rows must return -1 without allocating a queue.");

            List<int> unrestrictedLines = null;
            int unrestricted = MapSpawnLinePolicy.GetRandomLine(3, 0, ref unrestrictedLines, allLimits);
            Require(unrestricted >= 0 && unrestricted < 3,
                "Spawn codes other than 1 must not apply SpawnLimitLine exclusions.");
        }
        finally
        {
            UnityEngine.Random.state = previousRandomState;
        }

        Debug.Log("[MapSpawnLinePolicyMigration] PASS: seeded shuffle order, exclusion consumption, remaining queue and empty-map behavior.");
    }

    private static int LegacyGetRandomLine(
        int lineCount,
        int spawnCode,
        ref List<int> remainingLines,
        IList<int> spawnLimitLines)
    {
        if (lineCount <= 0)
            return -1;

        int attempts = 0;
        while (attempts < lineCount)
        {
            if (remainingLines == null)
                remainingLines = new List<int>();

            if (remainingLines.Count == 0)
            {
                for (int i = 0; i < lineCount; i++)
                    remainingLines.Add(i);
                remainingLines.Shuffle();
            }

            if (remainingLines.Count == 0)
                return -1;

            int candidate = remainingLines[0];
            remainingLines.RemoveAt(0);
            if (spawnCode != 1 || spawnLimitLines == null || !spawnLimitLines.Contains(candidate))
                return candidate;

            attempts++;
        }

        return -1;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
