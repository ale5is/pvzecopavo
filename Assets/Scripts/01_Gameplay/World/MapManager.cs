using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MapManager : MonoBehaviour
{
	public static MapManager Instance;

	private List<Vector2> pointList = new List<Vector2>();

	public List<MapBase> mapList = new List<MapBase>();

	public List<Iceroad> iceroads = new List<Iceroad>();

	public List<Puddle> puddles = new List<Puddle>();

	public List<PortalController> portalCs = new List<PortalController>();

	private List<Obstacle> obstacles = new List<Obstacle>();

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetInstance()
	{
		Instance = null;
	}

	public string MapSeriesName(MapSeries type)
	{
		string result = "";
		switch (type)
		{
		case MapSeries.Yard:
			result = "庭院";
			break;
		case MapSeries.Swamp:
			result = "沼泽";
			break;
		case MapSeries.CustomYard:
			result = "自定义庭院";
			break;
		}
		return result;
	}

	public string MapTypeName(MapType type)
	{
		string result = "";
		switch (type)
		{
		case MapType.FrontYard:
			result = "前院";
			break;
		case MapType.BackYard:
			result = "后院";
			break;
		case MapType.Roof:
			result = "屋顶";
			break;
		case MapType.FrontSwamp:
			result = "沼泽前院";
			break;
		case MapType.BackSwamp:
			result = "沼泽后院";
			break;
		case MapType.Basement:
			result = "沼泽地下";
			break;
		case MapType.PvPYard:
			result = "对战前院";
			break;
		case MapType.CustomYard:
			result = "自定义庭院";
			break;
		}
		return result;
	}

	public GameObject GetMapPrefab(MapType type)
	{
		if (GameManager.Instance == null || GameManager.Instance.GameConf == null)
		{
			Debug.LogError("[MapManager] Cannot resolve map prefab because GameManager or GameConf is missing.");
			return null;
		}

		GameObject result = null;
		switch (type)
		{
		case MapType.FrontYard:
			result = GameManager.Instance.GameConf.FrontYard;
			break;
		case MapType.BackYard:
			result = GameManager.Instance.GameConf.BackYard;
			break;
		case MapType.Roof:
			result = GameManager.Instance.GameConf.Roof;
			break;
		case MapType.FrontSwamp:
			result = GameManager.Instance.GameConf.FrontSwamp;
			break;
		case MapType.BackSwamp:
			result = GameManager.Instance.GameConf.BackSwamp;
			break;
		case MapType.Basement:
			result = GameManager.Instance.GameConf.BackSwamp;
			break;
		case MapType.PvPYard:
			result = GameManager.Instance.GameConf.PvPYard;
			break;
		case MapType.CustomYard:
			result = GameManager.Instance.GameConf.CustomYard;
			break;
		}
		return result;
	}

	public void ResetScence()
	{
		if (iceroads == null) iceroads = new List<Iceroad>();
		if (puddles == null) puddles = new List<Puddle>();
		if (mapList == null) mapList = new List<MapBase>();
		if (portalCs == null) portalCs = new List<PortalController>();
		if (obstacles == null) obstacles = new List<Obstacle>();

		MapBase focusedMap = MapFocusRegistry.FocusedMap;
		if (focusedMap != null && mapList.Contains(focusedMap))
		{
			if (CameraControl.Instance != null)
				CameraControl.Instance.ClearMapFocus();
			else
				MapFocusRegistry.SetFocusedMap(null);
		}

		List<Iceroad> list = new List<Iceroad>(iceroads);
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] != null)
			{
				list[i].Dead();
			}
		}
		iceroads.Clear();
		// Use a snapshot so reset remains safe for puddles whose lifecycle
		// has already changed their membership in the live registry.
		List<Puddle> puddleSnapshot = new List<Puddle>(puddles);
		for (int j = 0; j < puddleSnapshot.Count; j++)
		{
			if (puddleSnapshot[j] != null)
				puddleSnapshot[j].Destroy();
		}
		puddles.Clear();
		for (int k = 0; k < mapList.Count; k++)
		{
			MapBase map = mapList[k];
			if (map == null)
			{
				continue;
			}
			List<Grid> gridList = map.GridList;
			if (gridList != null)
			{
				for (int l = 0; l < gridList.Count; l++)
				{
					if (gridList[l] != null)
					{
						gridList[l].DesToryGrid();
					}
				}
			}
			map.StopAllCoroutines();
			Object.Destroy(map.gameObject);
		}
		mapList.Clear();
		// Portal objects are children of the maps and are destroyed with them.
		// Clear their registry as well so repeated level resets do not retain
		// stale Unity object references.
		portalCs.Clear();
		List<Obstacle> list2 = new List<Obstacle>(obstacles);
		for (int m = 0; m < list2.Count; m++)
		{
			if (list2[m] != null)
			{
				list2[m].DestroyThis();
			}
		}
		obstacles.Clear();
	}

	public void CreateMap(List<MapType> types)
	{
		if (types == null || types.Count == 0)
			return;
		if (mapList == null)
			mapList = new List<MapBase>();

		List<MapBase> createdMaps = new List<MapBase>();
		int firstMapIndex = mapList.Count;

		for (int i = 0; i < types.Count; i++)
		{
			GameObject mapPrefab = GetMapPrefab(types[i]);
			if (mapPrefab == null)
			{
				Debug.LogError("[MapManager] No prefab is configured for map type: " + types[i]);
				continue;
			}

			GameObject mapObject = null;
			try
			{
				mapObject = Object.Instantiate(mapPrefab);
			}
			catch (System.Exception exception)
			{
				Debug.LogError(
					"[MapManager] Could not instantiate map prefab '" +
					mapPrefab.name + "': " + exception.Message
				);
				continue;
			}

				// Additive bootstrap keeps level0 as the active scene. Runtime maps
				// belong to the scene that owns this MapManager, not whichever scene
				// happens to be active when a level or custom-map preview starts.
				if (mapObject != null && gameObject.scene.IsValid() && gameObject.scene.isLoaded &&
					mapObject.scene != gameObject.scene)
				{
					SceneManager.MoveGameObjectToScene(mapObject, gameObject.scene);
				}

			MapBase component = mapObject != null
				? mapObject.GetComponent<MapBase>()
				: null;
			if (component == null)
			{
				Debug.LogError("[MapManager] A map prefab is missing its MapBase component: " + mapPrefab.name);
				if (mapObject != null)
					Object.Destroy(mapObject);
				continue;
			}

			component.transform.position =
				new Vector3(0f, 30 * (firstMapIndex + createdMaps.Count));
			mapList.Add(component);
			createdMaps.Add(component);
		}

		// Only initialize maps created by this call. Reinitializing existing maps
		// starts duplicate weather/sun coroutines and resets their runtime state.
		for (int i = 0; i < createdMaps.Count; i++)
		{
			MapBase map = createdMaps[i];
			if (map == null)
				continue;

			try
			{
				map.BaseInitMap();
			}
			catch (System.Exception exception)
			{
				Debug.LogError(
					"[MapManager] Map initialization failed for '" +
					map.name + "': " + exception.Message
				);

				mapList.Remove(map);
				createdMaps[i] = null;
				Object.Destroy(map.gameObject);
			}
		}
	}

	public void CreateAllMower()
	{
		for (int i = 0; i < mapList.Count; i++)
		{
			if (mapList[i] != null)
			{
				mapList[i].SpawnMower();
			}
		}
	}

	public void CreateAllBrain()
	{
		if (GameManager.Instance == null ||
			GameManager.Instance.isClient)
		{
			return;
		}

		if (ZombieManager.Instance == null ||
			LvItemManager.Instance == null ||
			mapList == null)
		{
			Debug.LogError("[MapManager] Cannot create IZombie brains because a required manager or map list is missing.");
			return;
		}

		List<IZombieBrain> list = new List<IZombieBrain>();
		for (int i = 0; i < mapList.Count; i++)
		{
			if (mapList[i] == null || mapList[i].GridList == null)
			{
				continue;
			}
			for (int j = 0; j < mapList[i].GridList.Count; j++)
			{
				Grid grid = mapList[i].GridList[j];
				if (grid != null && grid.Point.x == 0)
				{
					ZombieBase zombieObject = ZombieManager.Instance.GetNewZombie(ZombieType.IZombieBrain);
					IZombieBrain component = zombieObject != null ? zombieObject.GetComponent<IZombieBrain>() : null;
					if (component == null)
					{
						if (zombieObject != null)
							Object.Destroy(zombieObject.gameObject);

						Debug.LogError("[MapManager] IZombieBrain prefab is missing its IZombieBrain component; spawned object was destroyed.");
						continue;
					}
					ZombieManager.Instance.UpdateZombie(ZombieType.IZombieBrain, zombieObject, grid.Position - new Vector2(1f, 0f), grid.Point.y);
					component.RatThis();
					list.Add(component);
				}
			}
		}
		LvItemManager.Instance.InitIZBrains(list);
	}

	public void LoadIZombieMap()
	{
		if (LV.Instance == null || LV.Instance.StartPlants == null || LV.Instance.StartPlants.Count == 0)
		{
			return;
		}
		if (LV.Instance.StartPlants.Count < mapList.Count)
		{
			Debug.LogWarning("[MapManager] StartPlants has fewer entries than the active maps. Maps without start-plant data will be left unchanged.");
		}
		int mapCount = Mathf.Min(mapList.Count, LV.Instance.StartPlants.Count);
		for (int i = 0; i < mapCount; i++)
		{
			MapBase map = mapList[i];
			List<List<PlantType>> list = LV.Instance.StartPlants[i];
			if (map == null || map.GridList == null || list == null)
			{
				continue;
			}
			int num = 0;
			List<Grid> gridList = map.GridList;
			if (list.Count > 0 && list[0] != null)
			{
				num = list[0].Count - 1;
			}
			for (int j = 0; j < gridList.Count; j++)
			{
				if (gridList[j] == null)
				{
					continue;
				}
				if (gridList[j].Point.x <= num)
				{
					gridList[j].CanPlaceZombie = false;
				}
				else
				{
					gridList[j].CanPlaceZombie = true;
				}
			}
			map.SetStripe(num);
		}
	}

	public void LoadVaseBreaker()
	{
		if (GameManager.Instance.isClient || LV.Instance == null || LV.Instance.VaseBreakerVase == null || LV.Instance.VaseBreakerVase.Count == 0)
		{
			return;
		}
		if (LV.Instance.VaseBreakerVase.Count < mapList.Count)
		{
			Debug.LogWarning("[MapManager] VaseBreakerVase has fewer entries than the active maps. Maps without vase data will be skipped.");
		}
		int mapCount = Mathf.Min(mapList.Count, LV.Instance.VaseBreakerVase.Count);
		for (int i = 0; i < mapCount; i++)
		{
			List<Vase> list = new List<Vase>();
			List<Vase> list2 = new List<Vase>();
			MapBase map = mapList[i];
			List<List<VaseType>> sourceVases = LV.Instance.VaseBreakerVase[i];
			if (map == null || map.GridList == null || sourceVases == null)
			{
				continue;
			}
			List<List<VaseType>> list3 = new List<List<VaseType>>(sourceVases);
			list3.Shuffle();
			for (int j = 0; j < list3.Count; j++)
			{
				if (list3[j] == null)
				{
					continue;
				}
				List<int> list4 = new List<int>();
				for (int k = 0; k < list3[j].Count; k++)
				{
					if (list3[j][k] != null)
					{
						list4.Add(list3[j][k].PlaceX);
					}
				}
				list4.Shuffle();
				for (int l = 0; l < list3[j].Count; l++)
				{
					if (list3[j][l] == null || l >= list4.Count)
					{
						continue;
					}
					Grid thisGrid = GetThisGrid(map, list4[l], j);
					if (thisGrid != null)
					{
						Vase item = LvItemManager.Instance.CreateVase(thisGrid, list3[j][l]);
						if (item == null)
						{
							continue;
						}
						if (list3[j][l].plantType != PlantType.Nope)
						{
							list.Add(item);
						}
						else if (list3[j][l].zombieType != ZombieType.Nope)
						{
							list2.Add(item);
						}
					}
				}
			}
			if (LV.Instance.PlantVaseNum > 0)
			{
				list.Shuffle();
				for (int m = 0; m < LV.Instance.PlantVaseNum; m++)
				{
					if (list.Count > m)
					{
						list[m].SetVaseType(1);
					}
				}
			}
			if (LV.Instance.ZombieVaseNum <= 0)
			{
				continue;
			}
			list2.Shuffle();
			for (int n = 0; n < LV.Instance.ZombieVaseNum; n++)
			{
				if (list2.Count > n)
				{
					list2[n].SetVaseType(2);
				}
			}
		}
	}

	public void GameOverPause()
	{
		if (mapList == null)
			return;

		for (int i = 0; i < mapList.Count; i++)
		{
			if (mapList[i] != null)
			{
				mapList[i].StopAllCoroutines();
			}
		}
	}
public void CreatePortal(int num, int type)
	{
		if (portalCs == null)
			portalCs = new List<PortalController>();
		if (mapList == null ||
			mapList.Count == 0 || mapList[0] == null)
		{
			Debug.LogWarning("[MapManager] Portal creation skipped because no active map exists.");
			return;
		}
		if (GameManager.Instance == null || GameManager.Instance.GameConf == null || GameManager.Instance.GameConf.PortalController == null)
		{
			Debug.LogError("[MapManager] Portal creation skipped because its prefab or game configuration is missing.");
			return;
		}
		if (!GameManager.Instance.isClient)
		{
			GameObject portalObject = Object.Instantiate(GameManager.Instance.GameConf.PortalController);
			PortalController component = portalObject != null ? portalObject.GetComponent<PortalController>() : null;
			if (component == null)
			{
				if (portalObject != null) Object.Destroy(portalObject);
				Debug.LogError("[MapManager] Portal prefab has no PortalController component.");
				return;
			}
			component.InitThis(num, type);
			if (!component.HasPortals)
			{
				Object.Destroy(portalObject);
				return;
			}
			component.transform.SetParent(mapList[0].transform);
			portalCs.Add(component);
		}
	}

	public void ClientCreatePortal(PortalSpawn spawn)
	{
		if (portalCs == null)
			portalCs = new List<PortalController>();
		if (spawn == null || mapList == null ||
			mapList.Count == 0 || mapList[0] == null)
		{
			Debug.LogWarning("[MapManager] Client portal creation skipped because no active map exists.");
			return;
		}
		if (GameManager.Instance == null || GameManager.Instance.GameConf == null || GameManager.Instance.GameConf.PortalController == null)
		{
			Debug.LogError("[MapManager] Client portal creation skipped because its prefab or game configuration is missing.");
			return;
		}
		GameObject portalObject = Object.Instantiate(GameManager.Instance.GameConf.PortalController);
		PortalController component = portalObject != null ? portalObject.GetComponent<PortalController>() : null;
		if (component == null)
		{
			if (portalObject != null) Object.Destroy(portalObject);
			Debug.LogError("[MapManager] Portal prefab has no PortalController component.");
			return;
		}
		component.ClientInit(spawn);
		if (!component.HasPortals)
		{
			Object.Destroy(portalObject);
			return;
		}
		component.transform.SetParent(mapList[0].transform);
		portalCs.Add(component);
	}

	public void AddObstacle(Obstacle obstacle)
	{
		if (obstacle == null)
			return;
		if (obstacles == null)
			obstacles = new List<Obstacle>();
		if (!obstacles.Contains(obstacle))
		{
			obstacles.Add(obstacle);
		}
	}

	public void RemoveObstacle(Obstacle obstacle)
	{
		if (obstacles != null && obstacle != null)
			obstacles.Remove(obstacle);
}

	public List<Obstacle> GetAllObstacle(MapBase map)
	{
		List<Obstacle> list = new List<Obstacle>();
		if (map == null || obstacles == null)
			return list;
		for (int i = 0; i < obstacles.Count; i++)
		{
			if (obstacles[i] != null && obstacles[i].CurrMap == map)
			{
				list.Add(obstacles[i]);
			}
		}
		return list;
	}

	public List<Obstacle> GetAroundObstacle(Vector2 pos, float dis)
	{
		List<Obstacle> result = new List<Obstacle>();
		if (obstacles == null || dis <= 0f)
			return result;

		float maxSqrDistance = dis * dis;
		for (int i = 0; i < obstacles.Count; i++)
		{
			Obstacle obstacle = obstacles[i];
			if (obstacle == null)
				continue;

			Vector2 obstaclePosition = obstacle.transform.position;
			if ((pos - obstaclePosition).sqrMagnitude < maxSqrDistance)
				result.Add(obstacle);
		}
		return result;
	}

	public MapBase GetCurrMap(Vector3 pos)
	{
		if (mapList == null)
			return null;

		for (int i = 0; i < mapList.Count; i++)
		{
			MapBase map = mapList[i];
			if (map == null)
				continue;

			Vector3 mapPosition = map.transform.position;
			Vector2 halfLengthWidth = map.MapHalfLengthWidth;
			float minX = mapPosition.x - halfLengthWidth.x;
			float minY = mapPosition.y - halfLengthWidth.y;
			float maxX = mapPosition.x + halfLengthWidth.x;
			float maxY = mapPosition.y + halfLengthWidth.y;

			if (pos.x > minX && pos.x < maxX &&
				pos.y > minY && pos.y < maxY)
			{
				return map;
			}
		}
		return null;
	}

	public bool IsPositionInsideMap(MapBase map, Vector3 pos)
	{
		if (map == null)
			return false;

		Vector3 mapPosition = map.transform.position;
		Vector2 halfLengthWidth = map.MapHalfLengthWidth;
		return pos.x > mapPosition.x - halfLengthWidth.x &&
			pos.x < mapPosition.x + halfLengthWidth.x &&
			pos.y > mapPosition.y - halfLengthWidth.y &&
			pos.y < mapPosition.y + halfLengthWidth.y;
	}

	public int GetMapIndex(MapBase map)
	{
		if (map == null || mapList == null)
			return -1;

		return mapList.IndexOf(map);
	}

	public MapBase GetNearestMap(Vector3 pos)
	{
		if (mapList == null)
			return null;

		Vector2 queryPosition = pos;
		float minSqrDistance = float.MaxValue;
		MapBase result = null;
		for (int i = 0; i < mapList.Count; i++)
		{
			MapBase map = mapList[i];
			if (map == null)
				continue;

			Vector2 mapPosition = map.transform.position;
			float sqrDistance = (mapPosition - queryPosition).sqrMagnitude;
			if (sqrDistance < minSqrDistance)
			{
				minSqrDistance = sqrDistance;
				result = map;
			}
		}
		return result;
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
		if (map == null || map.GridList == null)
			return null;

		List<Grid> gridList = map.GridList;
		float minSqrDistance = 99999f * 99999f;
		Grid result = null;
		for (int i = 0; i < gridList.Count; i++)
		{
			Grid grid = gridList[i];
			if (grid == null)
				continue;

			float sqrDistance = (worldPos - grid.Position).sqrMagnitude;
			if (sqrDistance < minSqrDistance)
			{
				minSqrDistance = sqrDistance;
				result = grid;
			}
		}
		return result;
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
		if (map == null || map.GridList == null)
		{
			return null;
		}
		List<Grid> gridList = map.GridList;
		float num = float.MaxValue;
		Grid result = null;
		for (int i = 0; i < gridList.Count; i++)
		{
			if (gridList[i] != null && gridList[i].Point.y == line)
			{
				float num2 = Mathf.Abs(worldPos.x - gridList[i].Position.x);
				if (num2 < num)
				{
					num = num2;
					result = gridList[i];
				}
			}
		}
		return result;
	}

	public float GetLineY(Vector2 pos, int line)
	{
		MapBase currMap = GetCurrMap(pos);
		if (currMap == null)
		{
			return 0f;
		}
		if (line < 0 || line >= currMap.MapGridNum.y)
		{
			return 0f;
		}
		if (currMap.GridList == null) return 0f;
		List<Grid> gridList = currMap.GridList;
		for (int i = 0; i < gridList.Count; i++)
		{
			if (gridList[i] != null && gridList[i].Point.y == line)
			{
				return gridList[i].Position.y;
			}
		}
		return 0f;
	}

	public List<Grid> GetColumnGrids(Vector2 gridpos)
	{
		MapBase nearestMap = GetNearestMap(gridpos);
		return GetColumnGrids(nearestMap, gridpos.x);
	}

	public List<Grid> GetColumnGrids(MapBase map, float x)
	{
		List<Grid> list = new List<Grid>();
		if (map == null || map.GridList == null || map.GridList.Count == 0)
		{
			return list;
		}
		Grid referenceGrid = null;
		for (int i = 0; i < map.GridList.Count; i++)
		{
			if (map.GridList[i] != null)
			{
				referenceGrid = map.GridList[i];
				break;
			}
		}
		if (referenceGrid == null)
		{
			return list;
		}
		Grid gridByWorldPos = GetGridByWorldPos(map, new Vector2(x, referenceGrid.Position.y));
		if (gridByWorldPos == null)
		{
			return list;
		}
		for (int i = 0; i < map.GridList.Count; i++)
		{
			if (map.GridList[i] != null && map.GridList[i].Point.x == gridByWorldPos.Point.x)
			{
				list.Add(map.GridList[i]);
			}
		}
		return list;
	}

	public Grid GetThisGrid(MapBase map, int x, int y)
	{
		if (map == null || map.GridList == null)
		{
			return null;
		}
		Grid result = null;
		for (int i = 0; i < map.GridList.Count; i++)
		{
			if (map.GridList[i] != null && map.GridList[i].Point.x == x && map.GridList[i].Point.y == y)
			{
				result = map.GridList[i];
				break;
			}
		}
		return result;
	}

	public Grid GetUpperGrid(Grid grid)
	{
		if (grid == null)
		{
			return null;
		}
		if (grid.Point.y == 0)
		{
			return null;
		}
		return GetThisGrid(GetCurrMap(grid.Position), grid.Point.x, grid.Point.y - 1);
	}

	public void LightGrid(Vector2 pos, Vector2Int Gridpos, int x, int y, bool isLight, bool noCorner, int lvl = 1)
	{
		MapBase currMap = GetCurrMap(pos);
		if (currMap == null || currMap.GridList == null)
		{
			return;
		}
		Vector2Int vector2Int = Gridpos - new Vector2Int(x, y);
		int num = 2 * x + 1;
		int num2 = 2 * y + 1;
		for (int i = 0; i < currMap.GridList.Count; i++)
		{
			if (currMap.GridList[i] != null && currMap.GridList[i].Point.x >= vector2Int.x && currMap.GridList[i].Point.x < vector2Int.x + num && currMap.GridList[i].Point.y >= vector2Int.y && currMap.GridList[i].Point.y < vector2Int.y + num2 && (!noCorner || ((currMap.GridList[i].Point.x != vector2Int.x || currMap.GridList[i].Point.y != vector2Int.y) && (currMap.GridList[i].Point.x != vector2Int.x || currMap.GridList[i].Point.y != vector2Int.y + num2 - 1) && (currMap.GridList[i].Point.x != vector2Int.x + num - 1 || currMap.GridList[i].Point.y != vector2Int.y) && (currMap.GridList[i].Point.x != vector2Int.x + num - 1 || currMap.GridList[i].Point.y != vector2Int.y + num2 - 1))))
			{
				if (isLight)
				{
					currMap.GridList[i].LightNum += lvl;
				}
				else
				{
					currMap.GridList[i].LightNum -= lvl;
				}
			}
		}
	}

	public void WarmGrid(Vector2 pos, Vector2Int Gridpos, int x, int y, bool isAdd)
	{
		MapBase currMap = GetCurrMap(pos);
		if (currMap == null || currMap.GridList == null)
		{
			return;
		}
		Vector2Int vector2Int = Gridpos - new Vector2Int(x, y);
		int num = 2 * x + 1;
		int num2 = 2 * y + 1;
		for (int i = 0; i < currMap.GridList.Count; i++)
		{
			Grid grid = currMap.GridList[i];
			if (grid == null)
				continue;

			if (grid.Point.x >= vector2Int.x && grid.Point.x < vector2Int.x + num && grid.Point.y >= vector2Int.y && grid.Point.y < vector2Int.y + num2)
			{
				if (isAdd)
				{
					grid.HotNum++;
				}
				else
				{
					grid.HotNum--;
				}
			}
		}
	}

	public void CoverGrid(Vector2 pos, Vector2Int Gridpos, int x, int y, bool isCover, bool noCorner)
	{
		MapBase currMap = GetCurrMap(pos);
		if (currMap == null || currMap.GridList == null)
		{
			return;
		}
		Vector2Int vector2Int = Gridpos - new Vector2Int(x, y);
		int num = 2 * x + 1;
		int num2 = 2 * y + 1;
		for (int i = 0; i < currMap.GridList.Count; i++)
		{
			Grid grid = currMap.GridList[i];
			if (grid == null)
				continue;

			if (grid.Point.x >= vector2Int.x && grid.Point.x < vector2Int.x + num && grid.Point.y >= vector2Int.y && grid.Point.y < vector2Int.y + num2 && (!noCorner || ((grid.Point.x != vector2Int.x || grid.Point.y != vector2Int.y) && (grid.Point.x != vector2Int.x || grid.Point.y != vector2Int.y + num2 - 1) && (grid.Point.x != vector2Int.x + num - 1 || grid.Point.y != vector2Int.y) && (grid.Point.x != vector2Int.x + num - 1 || grid.Point.y != vector2Int.y + num2 - 1))))
			{
				if (isCover)
				{
					grid.CoverNum++;
				}
				else
				{
					grid.CoverNum--;
				}
			}
		}
	}

	public Grid GetFarestGrid(Vector2 worldPos, bool getLeft, int line)
	{
		MapBase currMap = GetCurrMap(worldPos);
		if (currMap == null)
		{
			return null;
		}
		if (currMap.GridList == null) return null;
		List<Grid> gridList = currMap.GridList;
		float num = float.MinValue;
		if (getLeft)
		{
			num = float.MaxValue;
		}
		Grid result = null;
		for (int i = 0; i < gridList.Count; i++)
		{
			if (gridList[i] == null) continue;
			if (gridList[i].Point.y != line)
			{
				continue;
			}
			if (getLeft)
			{
				if (gridList[i].Position.x < num && gridList[i].Point.x >= 0)
				{
					num = gridList[i].Position.x;
					result = gridList[i];
				}
			}
			else if (gridList[i].Position.x > num && gridList[i].Point.x >= 0)
			{
				num = gridList[i].Position.x;
				result = gridList[i];
			}
		}
		return result;
	}

	public Grid GetRandomGrid()
	{
		List<MapBase> validMaps = new List<MapBase>();
		if (mapList == null)
			return null;
		for (int i = 0; i < mapList.Count; i++)
		{
			if (mapList[i] == null || mapList[i].GridList == null) continue;
			for (int j = 0; j < mapList[i].GridList.Count; j++)
			{
				if (mapList[i].GridList[j] != null)
				{
					validMaps.Add(mapList[i]);
					break;
				}
			}
		}
		if (validMaps.Count == 0) return null;

		MapBase selectedMap = validMaps[Random.Range(0, validMaps.Count)];
		List<Grid> validGrids = new List<Grid>();
		for (int i = 0; i < selectedMap.GridList.Count; i++)
		{
			if (selectedMap.GridList[i] != null) validGrids.Add(selectedMap.GridList[i]);
		}
		return validGrids.Count > 0 ? validGrids[Random.Range(0, validGrids.Count)] : null;
	}

	public Grid GetRandomNoWaterGrid(int outLine)
	{
		List<Grid> candidates = new List<Grid>();
		if (mapList == null)
			return null;
		for (int i = 0; i < mapList.Count; i++)
		{
			if (mapList[i] == null || mapList[i].GridList == null) continue;
			for (int j = 0; j < mapList[i].GridList.Count; j++)
			{
				Grid grid = mapList[i].GridList[j];
				if (grid != null && grid.Point.x >= outLine && !grid.isWaterGrid)
					candidates.Add(grid);
			}
		}
		return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
	}

	public PlantBase GetMinDisPlant(Vector2 worldPos, int line, bool getHypno)
	{
		MapBase currMap = GetCurrMap(worldPos);
		if (currMap == null || currMap.GridList == null)
			return null;

		List<Grid> gridList = currMap.GridList;
		float minSqrDistance = float.MaxValue;
		Grid nearestGrid = null;
		for (int i = 0; i < gridList.Count; i++)
		{
			Grid candidate = gridList[i];
			if (candidate == null || candidate.Point.y != line)
				continue;

			PlantBase plant = candidate.CurrPlantBase;
			if (plant == null || !plant.ZombieCanEat || plant.isHypno != getHypno)
				continue;

			float sqrDistance = (worldPos - candidate.Position).sqrMagnitude;
			if (sqrDistance < minSqrDistance)
			{
				minSqrDistance = sqrDistance;
				nearestGrid = candidate;
			}
		}
		return nearestGrid != null ? nearestGrid.CurrPlantBase : null;
	}

	public PlantBase GetMinDisPlant(Vector2 worldPos, int line, bool getLeft, bool getHypno)
	{
		MapBase currMap = GetCurrMap(worldPos);
		if (currMap == null || currMap.GridList == null)
			return null;

		List<Grid> gridList = currMap.GridList;
		float minSqrDistance = float.MaxValue;
		Grid nearestGrid = null;
		for (int i = 0; i < gridList.Count; i++)
		{
			Grid candidate = gridList[i];
			if (candidate == null || candidate.Point.y != line)
				continue;

			PlantBase plant = candidate.CurrPlantBase;
			if (plant == null || !plant.ZombieCanEat || plant.isHypno != getHypno)
				continue;

			bool isInDirection = getLeft
				? candidate.Position.x < worldPos.x
				: candidate.Position.x >= worldPos.x;
			if (!isInDirection)
				continue;

			float sqrDistance = (worldPos - candidate.Position).sqrMagnitude;
			if (sqrDistance < minSqrDistance)
			{
				minSqrDistance = sqrDistance;
				nearestGrid = candidate;
			}
		}
		return nearestGrid != null ? nearestGrid.CurrPlantBase : null;
	}

	public Grid GetLastPlantGrid(Vector2 worldPos, int line, bool getLeft, bool getHyp)
	{
		MapBase currMap = GetCurrMap(worldPos);
		if (currMap == null || currMap.GridList == null)
			return null;

		List<Grid> gridList = currMap.GridList;
		float maxSqrDistance = 0f;
		Grid result = null;
		for (int i = 0; i < gridList.Count; i++)
		{
			Grid candidate = gridList[i];
			if (candidate == null || candidate.Point.y != line)
				continue;

			PlantBase plant = candidate.CurrPlantBase;
			if (plant == null || !plant.ZombieCanEat || plant.isHypno != getHyp)
				continue;

			bool isInDirection = getLeft
				? candidate.Position.x < worldPos.x
				: candidate.Position.x >= worldPos.x;
			if (!isInDirection)
				continue;

			float sqrDistance = (worldPos - candidate.Position).sqrMagnitude;
			if (sqrDistance > maxSqrDistance)
			{
				maxSqrDistance = sqrDistance;
				result = candidate;
			}
		}
		return result;
	}

	public Grid GetNextGrid(Grid grid, bool isRight = false)
	{
		if (grid == null)
		{
			return null;
		}
		MapBase currMap = GetCurrMap(grid.Position);
		if (currMap == null)
		{
			return null;
		}
		if (currMap.GridList == null) return null;
		List<Grid> gridList = currMap.GridList;
		if (grid == null)
		{
			return null;
		}
		int num = gridList.IndexOf(grid);
		int num2 = 1;
		if (!isRight)
		{
			num2 = -1;
		}
		if (num + num2 < gridList.Count && num + num2 >= 0 && gridList[num + num2] != null && gridList[num + num2].Point.y == grid.Point.y)
		{
			return gridList[num + num2];
		}
		return null;
	}

	public List<Grid> GetAroundGrid(Grid grid, int radius)
	{
		List<Grid> list = new List<Grid>();
		if (grid == null) return list;
		MapBase currMap = GetCurrMap(grid.Position);
		if (currMap == null)
		{
			return list;
		}
		if (currMap.GridList == null) return list;
		List<Grid> gridList = currMap.GridList;
		Vector2 vector = grid.Point - new Vector2Int(radius, radius);
		int num = 2 * radius + 1;
		List<Vector2> list2 = new List<Vector2>();
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				list2.Add(vector + new Vector2Int(i, j));
			}
		}
		for (int k = 0; k < gridList.Count; k++)
		{
			if (gridList[k] != null && list2.Contains(gridList[k].Point))
			{
				list.Add(gridList[k]);
				list2.Remove(gridList[k].Point);
			}
		}
		return list;
	}

	public List<Grid> GetLineAllGrid(Vector2 pos, int lineNum)
	{
		List<Grid> list = new List<Grid>();
		MapBase map = GetCurrMap(pos);
		if (map == null || map.GridList == null) return list;
		List<Grid> gridList = map.GridList;
		for (int i = 0; i < gridList.Count; i++)
		{
			if (gridList[i] == null) continue;
			if (gridList[i].Point.y == lineNum)
			{
				list.Add(gridList[i]);
			}
		}
		return list;
	}

	public List<PlantBase> GetAllPlant(Vector3 pos, bool getHyp)
	{
		MapBase currMap = GetCurrMap(pos);
		List<PlantBase> list = new List<PlantBase>();
		if (currMap == null)
		{
			return list;
		}
		if (currMap.GridList == null) return list;
		List<Grid> gridList = currMap.GridList;
		for (int i = 0; i < gridList.Count; i++)
		{
			if (gridList[i] == null) continue;
			if (gridList[i].CurrPlantBase != null)
			{
				if (getHyp && gridList[i].CurrPlantBase.isHypno)
				{
					list.Add(gridList[i].CurrPlantBase);
				}
				else if (!getHyp && !gridList[i].CurrPlantBase.isHypno)
				{
					list.Add(gridList[i].CurrPlantBase);
				}
			}
		}
		return list;
	}

	public List<PlantBase> GetAroundPlant(Vector3 pos, float dis, bool getHyp)
	{
		List<PlantBase> result = new List<PlantBase>();
		if (dis <= 0f)
			return result;

		MapBase currMap = GetCurrMap(pos);
		if (currMap == null || currMap.GridList == null)
			return result;

		List<Grid> gridList = currMap.GridList;
		float maxSqrDistance = dis * dis;
		Vector2 queryPosition = pos;
		for (int i = 0; i < gridList.Count; i++)
		{
			Grid grid = gridList[i];
			if (grid == null)
				continue;

			PlantBase plant = grid.CurrPlantBase;
			if (plant == null || plant.isHypno != getHyp)
				continue;

			if ((grid.Position - queryPosition).sqrMagnitude < maxSqrDistance)
				result.Add(plant);
		}
		return result;
	}

	public List<PlantBase> GetLinePlant(Vector3 pos, int CurrLine, float dis, bool getHyp)
	{
		List<PlantBase> result = new List<PlantBase>();
		if (dis <= 0f)
			return result;

		MapBase currMap = GetCurrMap(pos);
		if (currMap == null || currMap.GridList == null)
			return result;

		List<Grid> gridList = currMap.GridList;
		float maxSqrDistance = dis * dis;
		Vector2 queryPosition = pos;
		for (int i = 0; i < gridList.Count; i++)
		{
			Grid grid = gridList[i];
			if (grid == null || grid.Point.y != CurrLine)
				continue;

			PlantBase plant = grid.CurrPlantBase;
			if (plant == null || plant.isHypno != getHyp)
				continue;

			if ((grid.Position - queryPosition).sqrMagnitude < maxSqrDistance)
				result.Add(plant);
		}
		return result;
	}

	public Grid GetHaveIceFirstGrid(Vector3 pos)
	{
		MapBase currMap = GetCurrMap(pos);
		if (currMap == null)
		{
			return null;
		}
		Grid farestGrid = GetFarestGrid(pos, getLeft: false, 0);
		if (farestGrid == null) return null;
		List<Grid> list = new List<Grid>();
		List<Grid> columnGrids = GetColumnGrids(currMap, farestGrid.Position.x);
		for (int i = 0; i < columnGrids.Count; i++)
		{
			if (columnGrids[i].IceRoadNum > 0 || columnGrids[i].SnowLvl > 0 || columnGrids[i].IsIce)
			{
				list.Add(columnGrids[i]);
			}
		}
		if (list.Count > 0)
		{
			return list[Random.Range(0, list.Count)];
		}
		return null;
	}

	public Grid GetWaterGrid()
	{
		if (mapList == null)
			return null;

		for (int i = 0; i < mapList.Count; i++)
		{
			if (mapList[i] == null || mapList[i].GridList == null) continue;
			List<Grid> gridList = mapList[i].GridList;
			List<Grid> list = new List<Grid>();
			for (int j = 0; j < gridList.Count; j++)
			{
				if (gridList[j] != null && gridList[j].isWaterGrid)
				{
					list.Add(gridList[j]);
				}
			}
			if (list.Count > 0)
			{
				int index = Random.Range(0, list.Count);
				if (list.Count <= 0)
				{
					return null;
				}
				return list[index];
			}
		}
		return null;
	}

	public Grid GetWaterGrid(Vector3 pos)
	{
		MapBase currMap = GetCurrMap(pos);
		if (currMap == null)
		{
			return null;
		}
		if (currMap.GridList == null) return null;
		List<Grid> gridList = currMap.GridList;
		List<Grid> list = new List<Grid>();
		for (int i = 0; i < gridList.Count; i++)
		{
			if (gridList[i] != null && gridList[i].isWaterGrid)
			{
				list.Add(gridList[i]);
			}
		}
		if (list.Count == 0) return null;
		if (list.Count == 0)
			return null;

		int index = Random.Range(0, list.Count);
		return list[index];
	}

	public int GetNoWaterGrid(Vector3 pos, bool moveOnIce)
	{
		MapBase currMap = GetCurrMap(pos);
		if (currMap == null)
		{
			return -1;
		}
		if (currMap.GridList == null) return -1;
		List<Grid> gridList = currMap.GridList;
		List<int> list = new List<int>();
		for (int i = 0; i < gridList.Count; i++)
		{
			if (gridList[i] == null) continue;
			if (gridList[i].isWaterGrid)
			{
				if (moveOnIce && gridList[i].IsIce)
				{
					break;
				}
				if (!list.Contains(gridList[i].Point.y))
				{
					list.Add(gridList[i].Point.y);
				}
			}
		}
		int y = currMap.MapGridNum.y;
		List<int> list2 = new List<int>();
		for (int j = 0; j < y; j++)
		{
			if (!list.Contains(j))
			{
				list2.Add(j);
			}
		}
		if (list2.Count == 0)
			return -1;

		int index = Random.Range(0, list2.Count);
		return list2[index];
	}

	public Grid GetHavePlantGrid(Vector3 pos)
	{
		MapBase currMap = GetCurrMap(pos);
		if (currMap == null)
		{
			return null;
		}
		if (currMap.GridList == null) return null;
		List<Grid> gridList = currMap.GridList;
		List<Grid> list = new List<Grid>();
		for (int i = 0; i < gridList.Count; i++)
		{
			if (gridList[i] != null && gridList[i].CurrPlantBase != null)
			{
				list.Add(gridList[i]);
			}
		}
		int index = Random.Range(0, list.Count);
		if (list.Count <= 0)
		{
			return null;
		}
		return list[index];
	}

	public float GetMapYHighest(Vector2 pos)
	{
		MapBase currMap = GetCurrMap(pos);
		if (currMap == null)
		{
			return -1f;
		}
		return currMap.transform.position.y + currMap.MapHalfLengthWidth.y;
	}

	public Vector2 GetMapPos(Vector3 pos)
	{
		MapBase currMap = GetCurrMap(pos);
		if (currMap == null)
		{
			return new Vector2(0f, 0f);
		}
		return currMap.transform.position;
	}

	public GraveStone GraveStoneUp(Grid grid)
	{
		if (grid == null || GameManager.Instance == null || GameManager.Instance.GameConf == null || GameManager.Instance.GameConf.GraveStone == null)
		{
			Debug.LogError("[MapManager] Grave stone prefab or target grid is missing.");
			return null;
		}
		MapBase map = GetCurrMap(grid.Position);
		GraveStone prefab = GameManager.Instance.GameConf.GraveStone.GetComponent<GraveStone>();
		if (map == null || prefab == null)
		{
			Debug.LogError("[MapManager] Grave stone prefab component or owning map is missing.");
			return null;
		}
		GraveStone graveStone = Object.Instantiate(prefab);
		if (graveStone == null)
		{
			return null;
		}
		graveStone.CreateInit(grid);
		graveStone.transform.SetParent(map.transform);
		return graveStone;
	}

	public GameObject CreateCrater(Grid grid)
	{
		if (grid == null || GameManager.Instance == null || GameManager.Instance.GameConf == null || GameManager.Instance.GameConf.Crater == null)
		{
			Debug.LogError("[MapManager] Crater prefab or target grid is missing.");
			return null;
		}
		GameObject obj = Object.Instantiate(GameManager.Instance.GameConf.Crater);
		if (obj == null)
		{
			return null;
		}
		Crater crater = obj.GetComponent<Crater>();
		if (crater == null)
		{
			Debug.LogError("[MapManager] Crater prefab has no Crater component.");
			Object.Destroy(obj);
			return null;
		}
		obj.transform.position = grid.Position + new Vector2(0f, -0.3f);
		crater.CreateInit(grid.isWaterGrid, grid);
		return obj;
	}

	private IEnumerator MoveUp(GameObject gameObject, float Y)
	{
		while (gameObject.transform.position.y < Y)
		{
			yield return new WaitForSeconds(0.02f);
			gameObject.transform.Translate(new Vector2(0f, 1f) * Time.deltaTime * 5f);
		}
	}

	public void PlantFlash(PlantType plantType)
	{
		if (mapList == null)
			return;

		for (int i = 0; i < mapList.Count; i++)
		{
			MapBase map = mapList[i];
			if (map == null || map.GridList == null)
				continue;

			List<Grid> gridList = map.GridList;
			for (int j = 0; j < gridList.Count; j++)
			{
				Grid grid = gridList[j];
				PlantBase plant = grid != null ? grid.CurrPlantBase : null;
				if (plant == null)
					continue;

				if (!plant.isHypno && plant.GetPlantType() == plantType)
					plant.StartFlash();
				else if (plant.CarryPlant != null &&
					!plant.CarryPlant.isHypno &&
					plant.CarryPlant.GetPlantType() == plantType)
					plant.CarryPlant.StartFlash();
			}
		}
	}

	public void PlantnoFlash(PlantType plantType)
	{
		if (mapList == null)
			return;

		for (int i = 0; i < mapList.Count; i++)
		{
			MapBase map = mapList[i];
			if (map == null || map.GridList == null)
				continue;

			List<Grid> gridList = map.GridList;
			for (int j = 0; j < gridList.Count; j++)
			{
				Grid grid = gridList[j];
				PlantBase plant = grid != null ? grid.CurrPlantBase : null;
				if (plant == null)
					continue;

				if (plant.GetPlantType() == plantType)
					plant.StopFlash();
				else if (plant.CarryPlant != null &&
					plant.CarryPlant.GetPlantType() == plantType)
					plant.CarryPlant.StopFlash();
			}
		}
	}

	public void AllGraveOutZombie()
	{
		var level = LV.Instance;
		var zombieManager = ZombieManager.Instance;

		if (mapList == null ||
			level == null ||
			level.GraveZombie == null ||
			level.GraveZombie.Count == 0 ||
			zombieManager == null)
			return;

		for (int i = 0; i < mapList.Count; i++)
		{
			MapBase map = mapList[i];
			if (map == null || map.GridList == null)
				continue;

			for (int j = 0; j < map.GridList.Count; j++)
			{
				Grid grid = map.GridList[j];
				if (grid == null || !grid.HaveGraveStone)
					continue;

				ZombieType zombieType =
					level.GraveZombie[Random.Range(0, level.GraveZombie.Count)];

				zombieManager.OutGround(
					zombieType,
					grid.Position,
					null,
					needArm: true,
					isHyp: false,
					purple: false);
			}
		}
	}

	public void AllMapWaterOutZombie()
	{
		var level = LV.Instance;
		var zombieManager = ZombieManager.Instance;

		if (mapList == null ||
			level == null ||
			level.WaterZombieNum <= 0 ||
			level.WaterZombie == null ||
			level.WaterZombie.Count == 0 ||
			zombieManager == null)
			return;

		for (int i = 0; i < mapList.Count; i++)
		{
			MapBase map = mapList[i];
			if (map == null || map.GridList == null)
				continue;

			List<Grid> candidates = new List<Grid>();
			for (int j = 0; j < map.GridList.Count; j++)
			{
				Grid grid = map.GridList[j];
				if (grid != null &&
					grid.isNoIceWater &&
					grid.Point.x > 3)
					candidates.Add(grid);
			}

			for (int k = 0; k < level.WaterZombieNum && candidates.Count > 0; k++)
			{
				ZombieType zombieType =
					level.WaterZombie[Random.Range(0, level.WaterZombie.Count)];
				Grid grid = candidates[Random.Range(0, candidates.Count)];

				zombieManager.OutGround(
					zombieType,
					grid.Position,
					null,
					needArm: true,
					isHyp: false,
					purple: false);
			}
		}
	}
}
