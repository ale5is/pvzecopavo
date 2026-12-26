using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class CustomMapTileQueryServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string mapBasePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapBase.cs"));
        string mapBaseSource = File.ReadAllText(mapBasePath);
        Require(mapBaseSource.Contains("CustomMapTileQueryService.GetAroundTile(tiles, point)"),
            "MapBase.GetAroundTile no longer delegates to CustomMapTileQueryService.");

        List<GameObject> temporaryObjects = new List<GameObject>();
        try
        {
            Vector2Int center = new Vector2Int(5, 5);
            List<CustomTile> source = new List<CustomTile> { null };
            List<CustomTile> expected = new List<CustomTile>();

            CustomTile missingGrid = CreateTile("CustomMapTileQuery-MissingGrid", null, temporaryObjects);
            CustomTile centerTile = CreateTile("CustomMapTileQuery-Center", center, temporaryObjects);
            CustomTile farTile = CreateTile("CustomMapTileQuery-Far", new Vector2Int(7, 5), temporaryObjects);
            source.Add(missingGrid);
            source.Add(centerTile);
            source.Add(farTile);

            Vector2Int[] neighborPoints =
            {
                new Vector2Int(4, 4), new Vector2Int(5, 4), new Vector2Int(6, 4),
                new Vector2Int(4, 5), new Vector2Int(6, 5),
                new Vector2Int(4, 6), new Vector2Int(5, 6), new Vector2Int(6, 6)
            };
            for (int i = 0; i < neighborPoints.Length; i++)
            {
                CustomTile tile = CreateTile("CustomMapTileQuery-Neighbor-" + i, neighborPoints[i], temporaryObjects);
                source.Add(tile);
                expected.Add(tile);
            }

            CustomTile ninthNeighbor = CreateTile(
                "CustomMapTileQuery-NinthNeighbor", new Vector2Int(4, 4), temporaryObjects);
            source.Add(ninthNeighbor);

            List<CustomTile> actual = CustomMapTileQueryService.GetAroundTile(source, center);
            Require(actual.Count == 8, "Custom-map neighbor query must stop at eight tiles.");
            for (int i = 0; i < expected.Count; i++)
                Require(actual[i] == expected[i], "Custom-map neighbor order changed at index " + i + ".");
            Require(new List<CustomTile>(CustomMapTileQueryService.GetAroundTile(null, center)).Count == 0,
                "A missing tile list should return an empty result.");
        }
        finally
        {
            for (int i = temporaryObjects.Count - 1; i >= 0; i--)
            {
                if (temporaryObjects[i] != null)
                    UnityEngine.Object.DestroyImmediate(temporaryObjects[i]);
            }
        }

        Debug.Log("[CustomMapTileQueryServiceMigration] PASS: Chebyshev neighbors, center/far/null filtering, source order and eight-tile cap.");
    }

    private static CustomTile CreateTile(string name, Vector2Int? point, List<GameObject> temporaryObjects)
    {
        GameObject gameObject = new GameObject(name);
        temporaryObjects.Add(gameObject);
        gameObject.AddComponent<SpriteRenderer>();
        CustomTile tile = gameObject.AddComponent<CustomTile>();
        if (point.HasValue)
            tile.CurrGrid = new Grid(point.Value, Vector2.zero);
        return tile;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
