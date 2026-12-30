using System.Collections.Generic;
using UnityEngine;

public partial class MapManager : MonoBehaviour
{

	public MapBase GetCurrMap(Vector3 pos)
	{
		return MapSpatialQueryService.FindMapAtPosition(mapList, pos);
	}

	public bool IsPositionInsideMap(MapBase map, Vector3 pos)
	{
		return MapSpatialQueryService.IsPositionInsideMap(map, pos);
	}

	public int GetMapIndex(MapBase map)
	{
		return MapSpatialQueryService.GetMapIndex(mapList, map);
	}

	public MapBase GetNearestMap(Vector3 pos)
	{
		return MapSpatialQueryService.GetNearestMap(mapList, pos);
	}

	public Grid GetGridPointByMouse()
	{
		Camera mainCamera = Camera.main;
		if (mainCamera == null)
			return null;

		Vector2 worldPosition =
			mainCamera.ScreenToWorldPoint(InputCompat.mousePosition);
		MapBase map = GetCurrMap(worldPosition);
		if (map == null)
			return null;

		return GetGridByWorldPos(map, worldPosition);
	}

	public Grid GetGridByWorldPos(Vector2 worldPos)
	{
		MapBase nearestMap = GetNearestMap(worldPos);
		if (nearestMap == null)
		{
			return null;
		}
		return GetGridByWorldPos(nearestMap, worldPos);
	}

	public Grid GetGridByWorldPos(MapBase map, Vector2 worldPos)
	{
		return GridSpatialQueryService.FindNearestGrid(map, worldPos);
	}

	public Grid GetGridByWorldPos(Vector2 worldPos, int line)
	{
		MapBase currMap = GetCurrMap(worldPos);
		if (currMap == null)
		{
			return null;
		}
		return GetGridByWorldPos(currMap, worldPos, line);
	}

	public Grid GetGridByWorldPos(MapBase map, Vector2 worldPos, int line)
	{
		return GridSpatialQueryService.FindNearestGridOnLine(map, worldPos, line);
	}

	public float GetLineY(Vector2 pos, int line)
	{
		MapBase currMap = GetCurrMap(pos);
		return GridSpatialQueryService.GetLineY(currMap, line);
	}

	public List<Grid> GetColumnGrids(Vector2 gridpos)
	{
		MapBase nearestMap = GetNearestMap(gridpos);
		return GetColumnGrids(nearestMap, gridpos.x);
	}

	public List<Grid> GetColumnGrids(MapBase map, float x)
	{
		return GridSpatialQueryService.GetColumnGrids(map, x);
	}

	public Grid GetThisGrid(MapBase map, int x, int y)
	{
		return GridSpatialQueryService.FindGridByCoordinates(map, x, y);
	}

	public Grid GetUpperGrid(Grid grid)
	{
		if (grid == null || grid.Point.y == 0)
			return null;
		return GridSpatialQueryService.GetUpperGrid(GetCurrMap(grid.Position), grid);
	}

	public Grid GetFarestGrid(Vector2 worldPos, bool getLeft, int line)
	{
		MapBase currMap = GetCurrMap(worldPos);
		return GridSelectionService.GetFarthestGrid(currMap, worldPos, getLeft, line);
	}

	public Grid GetRandomGrid()
	{
		return GridSelectionService.GetRandomGrid(mapList);
	}

	public Grid GetRandomNoWaterGrid(int outLine)
	{
		return GridSelectionService.GetRandomNoWaterGrid(mapList, outLine);
	}

	public PlantBase GetMinDisPlant(Vector2 worldPos, int line, bool getHypno)
	{
		MapBase currMap = GetCurrMap(worldPos);
		return PlantSpatialQueryService.GetMinDistancePlant(currMap, worldPos, line, getHypno);
	}

	public PlantBase GetMinDisPlant(Vector2 worldPos, int line, bool getLeft, bool getHypno)
	{
		MapBase currMap = GetCurrMap(worldPos);
		return PlantSpatialQueryService.GetMinDistancePlant(currMap, worldPos, line, getLeft, getHypno);
	}

	public Grid GetLastPlantGrid(Vector2 worldPos, int line, bool getLeft, bool getHyp)
	{
		MapBase currMap = GetCurrMap(worldPos);
		return PlantSpatialQueryService.GetLastPlantGrid(currMap, worldPos, line, getLeft, getHyp);
	}

	public Grid GetNextGrid(Grid grid, bool isRight = false)
	{
		if (grid == null)
			return null;
		return GridSpatialQueryService.GetNextGrid(GetCurrMap(grid.Position), grid, isRight);
	}

	public List<Grid> GetAroundGrid(Grid grid, int radius)
	{
		if (grid == null)
			return new List<Grid>();
		return GridSpatialQueryService.GetAroundGrid(GetCurrMap(grid.Position), grid, radius);
	}

	public List<Grid> GetLineAllGrid(Vector2 pos, int lineNum)
	{
		return GridSpatialQueryService.GetLineGrids(GetCurrMap(pos), lineNum);
	}

	public List<PlantBase> GetAllPlant(Vector3 pos, bool getHyp)
	{
		MapBase currMap = GetCurrMap(pos);
		return PlantSpatialQueryService.GetAllPlant(currMap, getHyp);
	}

	public List<PlantBase> GetAroundPlant(Vector3 pos, float dis, bool getHyp)
	{
		MapBase currMap = GetCurrMap(pos);
		return PlantSpatialQueryService.GetAroundPlant(currMap, pos, dis, getHyp);
	}

	public List<PlantBase> GetLinePlant(Vector3 pos, int CurrLine, float dis, bool getHyp)
	{
		MapBase currMap = GetCurrMap(pos);
		return PlantSpatialQueryService.GetLinePlant(currMap, pos, CurrLine, dis, getHyp);
	}

	public Grid GetHaveIceFirstGrid(Vector3 pos)
	{
		MapBase currMap = GetCurrMap(pos);
		return GridEnvironmentQueryService.GetRandomIceAffectedGrid(currMap, pos);
	}

	public Grid GetWaterGrid()
	{
		return GridEnvironmentQueryService.GetRandomWaterGrid(mapList);
	}

	public Grid GetWaterGrid(Vector3 pos)
	{
		MapBase currMap = GetCurrMap(pos);
		return GridEnvironmentQueryService.GetRandomWaterGrid(currMap);
	}

	public int GetNoWaterGrid(Vector3 pos, bool moveOnIce)
	{
		MapBase currMap = GetCurrMap(pos);
		return GridEnvironmentQueryService.GetRandomNonWaterLine(currMap, moveOnIce);
	}

	public Grid GetHavePlantGrid(Vector3 pos)
	{
		MapBase currMap = GetCurrMap(pos);
		return GridEnvironmentQueryService.GetRandomGridWithPlant(currMap);
	}

	public float GetMapYHighest(Vector2 pos)
	{
		MapBase currMap = GetCurrMap(pos);
		return MapSpatialQueryService.GetMapHighestY(currMap);
	}

	public Vector2 GetMapPos(Vector3 pos)
	{
		MapBase currMap = GetCurrMap(pos);
		return MapSpatialQueryService.GetMapPosition(currMap);
	}
}
