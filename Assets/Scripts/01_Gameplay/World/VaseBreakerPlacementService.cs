using System.Collections.Generic;

/// <summary>Produces the randomized row/column placement sequence for Vase Breaker.</summary>
public static class VaseBreakerPlacementService
{
    public sealed class Placement
    {
        public int RowIndex { get; private set; }
        public int PlaceX { get; private set; }
        public VaseType VaseType { get; private set; }

        public Placement(int rowIndex, int placeX, VaseType vaseType)
        {
            RowIndex = rowIndex;
            PlaceX = placeX;
            VaseType = vaseType;
        }
    }

    public static IEnumerable<Placement> BuildPlan(IList<List<VaseType>> sourceVases)
    {
        if (sourceVases == null)
            yield break;

        List<List<VaseType>> rows = new List<List<VaseType>>(sourceVases);
        rows.Shuffle();
        for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            List<VaseType> row = rows[rowIndex];
            if (row == null)
                continue;

            List<int> columns = new List<int>();
            for (int i = 0; i < row.Count; i++)
            {
                if (row[i] != null)
                    columns.Add(row[i].PlaceX);
            }
            columns.Shuffle();

            for (int i = 0; i < row.Count; i++)
            {
                if (row[i] == null || i >= columns.Count)
                    continue;

                // Iterator execution is intentional: MapManager creates each vase
                // between yields, preserving Unity Random interleaving with the
                // original per-row shuffle and CreateVase side effects.
                yield return new Placement(rowIndex, columns[i], row[i]);
            }
        }
    }

    public static IEnumerable<Vase> GetRandomTypeTargets(List<Vase> vases, int targetCount)
    {
        if (vases == null || targetCount <= 0)
            yield break;

        vases.Shuffle();
        for (int i = 0; i < targetCount && i < vases.Count; i++)
            yield return vases[i];
    }
}
