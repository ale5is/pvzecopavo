using System.Collections.Generic;
using UnityEngine;

/// <summary>Produces randomized, back-to-front preview positions for map zombie entrances.</summary>
public static class MapZombiePreviewPositionPolicy
{
    public static List<Vector2> GetPositions(Vector3 mapPosition, int positionCount)
    {
        positionCount = Mathf.Max(0, positionCount);
        List<Vector2> positions = new List<Vector2>(positionCount);

        for (int i = 0; i < positionCount; i++)
        {
            positions.Add(
                new Vector3(
                    Random.Range(9.5f, 13f),
                    Random.Range(-5f, 3.2f)
                ) + mapPosition
            );
        }

        positions.Sort((x, y) => -x.y.CompareTo(y.y));
        return positions;
    }
}
