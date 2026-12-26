using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class MapZombiePreviewPositionPolicyMigration
{
    public static void ValidateCurrentProject()
    {
        string mapBasePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapBase.cs"));
        string mapBaseSource = File.ReadAllText(mapBasePath);
        Require(mapBaseSource.Contains("MapZombiePreviewPositionPolicy.GetPositions(transform.position, PosNum)"),
            "MapBase.GetShowZombiePos no longer delegates to MapZombiePreviewPositionPolicy.");

        UnityEngine.Random.State previousRandomState = UnityEngine.Random.state;
        try
        {
            const int seed = 58129;
            Vector3 mapPosition = new Vector3(4.25f, -2.5f, 0f);

            UnityEngine.Random.InitState(seed);
            List<Vector2> expected = LegacyGetPositions(mapPosition, 16);
            float expectedNextRandom = UnityEngine.Random.value;

            UnityEngine.Random.InitState(seed);
            List<Vector2> actual = MapZombiePreviewPositionPolicy.GetPositions(mapPosition, 16);
            float actualNextRandom = UnityEngine.Random.value;

            Require(expected.Count == actual.Count, "Zombie preview position count changed.");
            for (int i = 0; i < expected.Count; i++)
                Require(expected[i] == actual[i], "Seeded zombie preview position changed at index " + i + ".");
            Require(Mathf.Approximately(expectedNextRandom, actualNextRandom),
                "Zombie preview position generation changed Unity Random consumption.");

            for (int i = 1; i < actual.Count; i++)
                Require(actual[i - 1].y >= actual[i].y, "Zombie preview positions must remain sorted descending by Y.");

            UnityEngine.Random.InitState(seed);
            List<Vector2> negativeCount = MapZombiePreviewPositionPolicy.GetPositions(mapPosition, -4);
            float negativeNextRandom = UnityEngine.Random.value;
            UnityEngine.Random.InitState(seed);
            float untouchedNextRandom = UnityEngine.Random.value;
            Require(negativeCount.Count == 0 && Mathf.Approximately(negativeNextRandom, untouchedNextRandom),
                "Negative preview counts must clamp to zero without consuming random values.");
        }
        finally
        {
            UnityEngine.Random.state = previousRandomState;
        }

        Debug.Log("[MapZombiePreviewPositionPolicyMigration] PASS: seeded coordinates, ranges, sort order and RNG consumption.");
    }

    private static List<Vector2> LegacyGetPositions(Vector3 mapPosition, int positionCount)
    {
        positionCount = Mathf.Max(0, positionCount);
        List<Vector2> positions = new List<Vector2>(positionCount);
        for (int i = 0; i < positionCount; i++)
        {
            positions.Add(
                new Vector3(
                    UnityEngine.Random.Range(9.5f, 13f),
                    UnityEngine.Random.Range(-5f, 3.2f)
                ) + mapPosition
            );
        }
        positions.Sort((x, y) => -x.y.CompareTo(y.y));
        return positions;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
