using System.Collections.Generic;
using UnityEngine;

/// <summary>Owns the transient GridSelector GameObjects displayed over a map.</summary>
public static class MapGridSelectorPresenter
{
    public static List<GridSelector> Display(
        Transform owner,
        GridSelector prefab,
        List<Grid> grids,
        List<GridSelector> selectors)
    {
        if (selectors == null)
            selectors = new List<GridSelector>();

        int expectedCount = 0;
        if (grids != null)
        {
            for (int i = 0; i < grids.Count; i++)
            {
                if (grids[i] != null)
                    expectedCount++;
            }
        }

        selectors.RemoveAll(selector => selector == null);

        bool rebuild = selectors.Count != expectedCount;
        if (!rebuild)
        {
            for (int i = 0; i < selectors.Count; i++)
            {
                if (selectors[i] == null || selectors[i].grid == null ||
                    grids == null || !grids.Contains(selectors[i].grid))
                {
                    rebuild = true;
                    break;
                }
            }
        }

        if (rebuild)
        {
            for (int i = 0; i < selectors.Count; i++)
            {
                if (selectors[i] != null)
                    Object.Destroy(selectors[i].gameObject);
            }

            selectors.Clear();
            if (prefab == null || grids == null)
                return selectors;

            for (int i = 0; i < grids.Count; i++)
            {
                if (grids[i] == null)
                    continue;

                GridSelector selector = Object.Instantiate(prefab);
                if (selector == null)
                    continue;

                selector.transform.position = grids[i].Position;
                selector.transform.SetParent(owner, true);
                selector.grid = grids[i];
                selectors.Add(selector);
            }
        }

        for (int i = 0; i < selectors.Count; i++)
        {
            if (selectors[i] == null)
                continue;

            if (selectors[i].grid != null)
                selectors[i].transform.position = selectors[i].grid.Position;

            selectors[i].gameObject.SetActive(true);
        }

        return selectors;
    }

    public static void Hide(List<GridSelector> selectors)
    {
        if (selectors == null)
            return;

        for (int i = 0; i < selectors.Count; i++)
        {
            if (selectors[i] != null)
                selectors[i].gameObject.SetActive(false);
        }
    }

    public static List<GridSelector> GetValidSelectors(List<GridSelector> selectors)
    {
        if (selectors == null)
            selectors = new List<GridSelector>();
        selectors.RemoveAll(selector => selector == null);
        return selectors;
    }
}
