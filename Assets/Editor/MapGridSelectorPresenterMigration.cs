using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class MapGridSelectorPresenterMigration
{
    public static void ValidateCurrentProject()
    {
        string mapBasePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapBase.cs"));
        string mapBaseSource = File.ReadAllText(mapBasePath);
        Require(mapBaseSource.Contains("MapGridSelectorPresenter.Display(") &&
            mapBaseSource.Contains("MapGridSelectorPresenter.Hide(gridSelectors)") &&
            mapBaseSource.Contains("MapGridSelectorPresenter.GetValidSelectors(gridSelectors)"),
            "MapBase grid-selector compatibility methods no longer delegate to the presenter.");
        Require(mapBaseSource.Contains("private GridSelector gridSelectorPrefab"),
            "MapBase must retain the serialized selector prefab owner.");

        GameObject ownerObject = new GameObject("MapGridSelectorPresenterMigration-Owner");
        GameObject prefabObject = new GameObject("MapGridSelectorPresenterMigration-Prefab");
        try
        {
            prefabObject.AddComponent<SpriteRenderer>();
            GridSelector prefab = prefabObject.AddComponent<GridSelector>();
            Grid firstGrid = new Grid(new Vector2Int(0, 0), new Vector2(1f, 2f));
            Grid secondGrid = new Grid(new Vector2Int(1, 0), new Vector2(3f, 4f));
            List<Grid> grids = new List<Grid> { firstGrid, null, secondGrid };

            List<GridSelector> selectors = MapGridSelectorPresenter.Display(
                ownerObject.transform, prefab, grids, null);
            Require(selectors.Count == 2 && selectors[0].grid == firstGrid && selectors[1].grid == secondGrid,
                "Presenter must create one selector for each non-null grid in source order.");
            Require(selectors[0].transform.parent == ownerObject.transform &&
                selectors[1].transform.parent == ownerObject.transform &&
                selectors[0].transform.position == (Vector3)firstGrid.Position &&
                selectors[1].transform.position == (Vector3)secondGrid.Position,
                "Grid selectors must retain map parenting and world positions.");

            MapGridSelectorPresenter.Hide(selectors);
            Require(!selectors[0].gameObject.activeSelf && !selectors[1].gameObject.activeSelf,
                "Hide must deactivate all live selectors.");
            List<GridSelector> displayedAgain = MapGridSelectorPresenter.Display(
                ownerObject.transform, prefab, grids, selectors);
            Require(ReferenceEquals(displayedAgain, selectors) &&
                selectors[0].gameObject.activeSelf && selectors[1].gameObject.activeSelf,
                "Display must reuse a valid selector set and reactivate it.");

            selectors.Add(null);
            Require(MapGridSelectorPresenter.GetValidSelectors(selectors).Count == 2 &&
                MapGridSelectorPresenter.GetValidSelectors(null).Count == 0,
                "Selector retrieval must remove destroyed/null entries and handle an uninitialized list.");
            MapGridSelectorPresenter.Hide(null);
            Require(MapGridSelectorPresenter.Display(ownerObject.transform, null, null, null).Count == 0,
                "Missing prefab/grid inputs should produce an empty selector list.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(ownerObject);
            UnityEngine.Object.DestroyImmediate(prefabObject);
        }

        Debug.Log("[MapGridSelectorPresenterMigration] PASS: selector creation/order, parenting, positions, hide/show and null cleanup.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
