using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class VaseBreakerPlacementServiceMigration
{
    private sealed class ExpectedPlacement
    {
        public int RowIndex;
        public int PlaceX;
        public VaseType VaseType;
    }

    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = MapManagerSource.Read(managerPath);
        Require(managerSource.Contains("VaseBreakerPlacementService.BuildPlan(sourceVases)"),
            "MapManager Vase Breaker setup no longer delegates placement planning.");
        Require(managerSource.Contains("GetThisGrid(map, placement.PlaceX, placement.RowIndex)"),
            "MapManager must retain map-specific grid resolution for each planned vase.");
        Require(managerSource.Contains("LvItemManager.Instance.CreateVase(thisGrid, placement.VaseType)"),
            "MapManager must retain vase creation side effects between lazy placement yields.");
        Require(managerSource.Contains("VaseBreakerPlacementService.GetRandomTypeTargets(list, LV.Instance.PlantVaseNum)"),
            "MapManager plant-vase type distribution no longer delegates.");
        Require(managerSource.Contains("VaseBreakerPlacementService.GetRandomTypeTargets(list2, LV.Instance.ZombieVaseNum)"),
            "MapManager zombie-vase type distribution no longer delegates.");

        List<List<VaseType>> source = new List<List<VaseType>>
        {
            new List<VaseType>
            {
                new VaseType(1, PlantType.SunFlower),
                null,
                new VaseType(4, ZombieType.Nope)
            },
            null,
            new List<VaseType>
            {
                null,
                new VaseType(2, PlantType.PeaShooter),
                new VaseType(5, ZombieType.Nope)
            },
            new List<VaseType>()
        };

        const int seed = 8675309;
        UnityEngine.Random.State previousState = UnityEngine.Random.state;
        try
        {
            UnityEngine.Random.InitState(seed);
            List<ExpectedPlacement> expected = BuildLegacyPlan(source);
            UnityEngine.Random.InitState(seed);
            List<VaseBreakerPlacementService.Placement> actual =
                new List<VaseBreakerPlacementService.Placement>(VaseBreakerPlacementService.BuildPlan(source));

            Require(actual.Count == expected.Count, "Vase Breaker plan changed the number of placements.");
            for (int i = 0; i < actual.Count; i++)
            {
                Require(actual[i].RowIndex == expected[i].RowIndex &&
                    actual[i].PlaceX == expected[i].PlaceX &&
                    ReferenceEquals(actual[i].VaseType, expected[i].VaseType),
                    "Vase Breaker plan changed seeded row/column shuffle order or source references.");
            }

            Require(new List<VaseBreakerPlacementService.Placement>(VaseBreakerPlacementService.BuildPlan(null)).Count == 0,
                "Vase Breaker plan should return no placements for null source data.");

            GameObject[] vaseObjects = new GameObject[4];
            List<Vase> sourceVases = new List<Vase>();
            for (int i = 0; i < vaseObjects.Length; i++)
            {
                vaseObjects[i] = new GameObject("VaseBreaker-TypeTarget-" + i);
                sourceVases.Add(vaseObjects[i].AddComponent<Vase>());
            }

            try
            {
                UnityEngine.Random.InitState(seed + 1);
                List<Vase> expectedTargets = new List<Vase>(sourceVases);
                expectedTargets.Shuffle();
                expectedTargets = expectedTargets.GetRange(0, 2);
                UnityEngine.Random.InitState(seed + 1);
                List<Vase> actualTargets = new List<Vase>(VaseBreakerPlacementService.GetRandomTypeTargets(sourceVases, 2));
                Require(actualTargets.Count == 2 && actualTargets[0] == expectedTargets[0] &&
                    actualTargets[1] == expectedTargets[1] && sourceVases[0] == expectedTargets[0],
                    "Special vase type target selection changed seeded shuffle order or in-place list ordering.");

                UnityEngine.Random.InitState(seed + 2);
                int expectedNextRandom = UnityEngine.Random.Range(0, 1000);
                UnityEngine.Random.InitState(seed + 2);
                Require(new List<Vase>(VaseBreakerPlacementService.GetRandomTypeTargets(sourceVases, 0)).Count == 0 &&
                    new List<Vase>(VaseBreakerPlacementService.GetRandomTypeTargets(null, 3)).Count == 0 &&
                    UnityEngine.Random.Range(0, 1000) == expectedNextRandom,
                    "Empty special-vase target selection should not consume random state.");
            }
            finally
            {
                for (int i = 0; i < vaseObjects.Length; i++)
                {
                    if (vaseObjects[i] != null)
                        UnityEngine.Object.DestroyImmediate(vaseObjects[i]);
                }
            }
        }
        finally
        {
            UnityEngine.Random.state = previousState;
        }

        Debug.Log("[VaseBreakerPlacementServiceMigration] PASS: seeded placement/type shuffles, null rows, lazy enumeration and random-state preservation.");
    }

    private static List<ExpectedPlacement> BuildLegacyPlan(List<List<VaseType>> sourceVases)
    {
        List<ExpectedPlacement> placements = new List<ExpectedPlacement>();
        List<List<VaseType>> rows = new List<List<VaseType>>(sourceVases);
        rows.Shuffle();
        for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            if (rows[rowIndex] == null)
                continue;

            List<int> columns = new List<int>();
            for (int i = 0; i < rows[rowIndex].Count; i++)
            {
                if (rows[rowIndex][i] != null)
                    columns.Add(rows[rowIndex][i].PlaceX);
            }
            columns.Shuffle();

            for (int i = 0; i < rows[rowIndex].Count; i++)
            {
                if (rows[rowIndex][i] == null || i >= columns.Count)
                    continue;

                placements.Add(new ExpectedPlacement
                {
                    RowIndex = rowIndex,
                    PlaceX = columns[i],
                    VaseType = rows[rowIndex][i]
                });
            }
        }
        return placements;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
