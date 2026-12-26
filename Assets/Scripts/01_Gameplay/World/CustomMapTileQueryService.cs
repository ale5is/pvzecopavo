using System.Collections.Generic;
using UnityEngine;

/// <summary>Finds ordered neighboring custom-map tiles around a grid coordinate.</summary>
public static class CustomMapTileQueryService
{
    public static List<CustomTile> GetAroundTile(IList<CustomTile> tiles, Vector2Int point)
    {
        List<CustomTile> result = new List<CustomTile>(8);
        if (tiles == null)
            return result;

        for (int i = 0; i < tiles.Count; i++)
        {
            CustomTile tile = tiles[i];
            if (tile == null || tile.CurrGrid == null)
                continue;

            Vector2Int tilePoint = tile.CurrGrid.Point;
            int x = Mathf.Abs(tilePoint.x - point.x);
            int y = Mathf.Abs(tilePoint.y - point.y);
            if (x <= 1 && y <= 1 && (x != 0 || y != 0))
            {
                result.Add(tile);
                if (result.Count >= 8)
                    break;
            }
        }

        return result;
    }
}
