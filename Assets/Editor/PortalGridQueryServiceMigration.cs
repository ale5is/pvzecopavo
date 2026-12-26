using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class PortalGridQueryServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string controllerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/PortalController.cs"));
        string controllerSource = File.ReadAllText(controllerPath);
        Require(controllerSource.Contains("PortalGridQueryService.GetAvailableHostGrids(MapManager.Instance.mapList)"),
            "PortalController host portal candidate query no longer delegates.");
        Require(controllerSource.Contains("PortalGridQueryService.GetUniqueClientGrids(spawn.Pos, MapManager.Instance.GetGridByWorldPos)"),
            "PortalController client portal candidate query no longer delegates.");

        GameObject firstMapObject = new GameObject("PortalGridQuery-FirstMap");
        GameObject secondMapObject = new GameObject("PortalGridQuery-SecondMap");
        try
        {
            FrontYard firstMap = firstMapObject.AddComponent<FrontYard>();
            FrontYard secondMap = secondMapObject.AddComponent<FrontYard>();
            Grid tooFarLeft = new Grid(new Vector2Int(2, 0), new Vector2(2f, 0f));
            Grid hostCandidateA = new Grid(new Vector2Int(3, 0), new Vector2(3f, 0f));
            Grid water = new Grid(new Vector2Int(4, 0), new Vector2(4f, 0f)) { isWaterGrid = true };
            Grid hostCandidateB = new Grid(new Vector2Int(5, 0), new Vector2(5f, 0f));
            firstMap.GridList.AddRange(new Grid[] { null, tooFarLeft, hostCandidateA, water });
            secondMap.GridList.Add(hostCandidateB);

            List<Grid> hostCandidates = PortalGridQueryService.GetAvailableHostGrids(
                new List<MapBase> { null, firstMap, secondMap });
            Require(hostCandidates.Count == 2 && hostCandidates[0] == hostCandidateA &&
                hostCandidates[1] == hostCandidateB &&
                PortalGridQueryService.GetAvailableHostGrids(null).Count == 0,
                "Host portal candidate filtering or map/grid order changed.");

            Grid clientA = new Grid(new Vector2Int(0, 0), Vector2.zero);
            Grid clientWater = new Grid(new Vector2Int(1, 0), Vector2.right) { isWaterGrid = true };
            Grid clientB = new Grid(new Vector2Int(2, 0), Vector2.right * 2f);
            Dictionary<Vector2, Grid> resolved = new Dictionary<Vector2, Grid>
            {
                { Vector2.zero, clientA },
                { Vector2.right, clientWater },
                { Vector2.right * 2f, clientB },
                { Vector2.right * 3f, clientA }
            };
            List<Vector2> positions = new List<Vector2>
            {
                new Vector2(float.NaN, 0f),
                new Vector2(float.PositiveInfinity, 0f),
                Vector2.zero,
                Vector2.right,
                Vector2.right * 2f,
                Vector2.right * 3f
            };
            List<Grid> clientCandidates = new List<Grid>(PortalGridQueryService.GetUniqueClientGrids(
                positions, position => resolved[position]));
            Require(clientCandidates.Count == 2 && clientCandidates[0] == clientA && clientCandidates[1] == clientB &&
                new List<Grid>(PortalGridQueryService.GetUniqueClientGrids(null, position => clientA)).Count == 0,
                "Client portal candidate filtering changed finite-position, water or uniqueness rules.");

            int resolveCount = 0;
            List<Vector2> lazyPositions = new List<Vector2> { Vector2.zero, Vector2.right * 2f };
            using (IEnumerator<Grid> iterator = PortalGridQueryService.GetUniqueClientGrids(lazyPositions, position =>
            {
                resolveCount++;
                return clientA;
            }).GetEnumerator())
            {
                Require(iterator.MoveNext() && iterator.Current == clientA && resolveCount == 1,
                    "Client portal candidate enumeration should remain lazy.");
                Require(!iterator.MoveNext() && resolveCount == 2,
                    "Client portal candidate enumeration changed resolver call order.");
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(firstMapObject);
            UnityEngine.Object.DestroyImmediate(secondMapObject);
        }

        Debug.Log("[PortalGridQueryServiceMigration] PASS: host filters, client finite/unique grids and lazy resolver order.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
