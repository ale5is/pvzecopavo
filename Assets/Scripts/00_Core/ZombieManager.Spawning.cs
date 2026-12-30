using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public partial class ZombieManager
{
public void ShowZombie()
{
	if (MapManager.Instance == null || MapManager.Instance.mapList == null ||
	    LV.Instance == null || LV.Instance.ZombieTypes == null)
		return;

	int mapCount = Mathf.Min(MapManager.Instance.mapList.Count, LV.Instance.ZombieTypes.Count);
	for (int i = 0; i < mapCount; i++)
	{
		MapBase map = MapManager.Instance.mapList[i];
		if (map == null || LV.Instance.ZombieTypes[i] == null) continue;
		List<Vector2> showZombiePos = map.GetShowZombiePos(LV.Instance.ZombieTypes[i].Count);
		if (showZombiePos == null) continue;
		int zombieCount = Mathf.Min(LV.Instance.ZombieTypes[i].Count, showZombiePos.Count);
		for (int j = 0; j < zombieCount; j++)
		{
			ZombieBase summonZombie = GetSummonZombie(LV.Instance.ZombieTypes[i][j], showZombiePos[j], needSpawnLimit: false);
			if (summonZombie != null)
			{
				AddZombie(summonZombie);
				summonZombie.transform.SetParent(RuntimeObjectsRoot);
				summonZombie.Init(0, j, showZombiePos[j], MapManager.Instance.mapList[i]);
				if (MapManager.Instance.mapList[i].IsWaterShow)
				{
					summonZombie.DirctInWater();
				}
			}
		}
	}
	ZombieStartIdel();
}

public void SummonZombie(int id1, Grid grid)
{
}

public void SummonZombie(int id1, int lineNum, Vector2 mapPos)
{
	GetPosByGridVertical(mapPos, lineNum, CreateX);
}

public bool MapSPZombie(ZombieType Type, Vector2 spawnPos, MapBase map)
{
	if (map == null || MapManager.Instance == null) return false;
	ZombieBase summonZombie = GetSummonZombie(Type, spawnPos, needSpawnLimit: true);
	if (summonZombie == null) return false;

	Grid gridByWorldPos = MapManager.Instance.GetGridByWorldPos(map, spawnPos);
	if (gridByWorldPos == null)
	{
		UnityEngine.Object.Destroy(summonZombie.gameObject);
		return false;
	}
	return UpdateZombie(Type, summonZombie, spawnPos, gridByWorldPos.Point.y);
}

public ZombieBase OutGround(ZombieType Type, Vector3 pos, string placePlayer, bool needArm, bool isHyp, bool purple, bool synClient = false)
{
	if (GameManager.Instance == null || MapManager.Instance == null || PoolManager.Instance == null ||
	    (!synClient && GameManager.Instance.isClient))
		return null;
	Grid grid = MapManager.Instance.GetGridByWorldPos(pos);
	ZombieBase Azombie = null;
	if (grid != null)
	{
		Azombie = GetNewZombie(Type);
	}
	if (Azombie != null)
	{
		Azombie.PlacePlayer = placePlayer;
		Azombie.transform.SetParent(RuntimeObjectsRoot);
		Azombie.CreateInit(inGrid: false, grid, isRat: false, 1);
		if (GameManager.Instance.GameConf == null || GameManager.Instance.GameConf.ZombieOutGround == null)
		{
			UnityEngine.Object.Destroy(Azombie.gameObject);
			return null;
		}
		GameObject outGroundObject = PoolManager.Instance.GetRuntimeObj(GameManager.Instance.GameConf.ZombieOutGround);
		ZombieOutGround component = outGroundObject != null ? outGroundObject.GetComponent<ZombieOutGround>() : null;
		if (component == null)
		{
			if (outGroundObject != null) UnityEngine.Object.Destroy(outGroundObject);
			UnityEngine.Object.Destroy(Azombie.gameObject);
			Debug.LogError("[ZombieManager] ZombieOutGround prefab is missing ZombieOutGround component.");
			return null;
		}
		component.transform.position = new Vector3(pos.x, grid.Position.y);
		AddZombie(Azombie);
		if (isHyp)
		{
			if (purple)
			{
				Azombie.Hypno(synClient: true);
			}
			else
			{
				Azombie.RatThis(synClient: true);
			}
		}
		else if (purple)
		{
			Azombie.PurpleZombie();
		}
		Azombie.transform.SetParent(RuntimeObjectsRoot);
		if (grid.isNoIceWater)
		{
			Azombie.DirctInWater();
			Azombie.OutInWaterEvent();
			if (Azombie.WhiteWater != null) Azombie.WhiteWater.gameObject.SetActive(false);
		}
		if (!component.CreateInit(grid, Azombie, () =>
		{
			Azombie.SpawnPos = new Vector3(pos.x, grid.Position.y);
			Azombie.Init(grid.Point.y, CurrOrderNum, new Vector3(pos.x, grid.Position.y), IsFirst: false);
			if (grid.isNoIceWater)
			{
				Azombie.DirctInWater();
			}
			if (isHyp)
			{
				hypnoZombies.Remove(Azombie);
				AddZombie(Azombie);
				if (purple)
				{
					Azombie.Hypno(synClient: true);
				}
				else
				{
					Azombie.RatThis(synClient: true);
				}
			}
			else if (purple)
			{
				Azombie.PurpleZombie();
			}
		}, needArm))
		{
			RemoveZombie(Azombie);
			UnityEngine.Object.Destroy(Azombie.gameObject);
			return null;
		}
		component.transform.SetParent(RuntimeObjectsRoot);
		int[] array = new int[4] { 1, 0, 0, 0 };
		if (needArm)
		{
			array[1] = 1;
		}
		if (isHyp)
		{
			array[2] = 1;
		}
		if (purple)
		{
			array[3] = 1;
		}
		ServerSendZombie(Azombie, Type, pos, grid.Point.y, array);
	}
	return Azombie;
}

public ZombieBase OutBungiSky(ZombieType Type, Vector3 pos, string placePlayer, bool isHyp, bool purple, int onlineId = 0, bool synClient = false)
{
	if (GameManager.Instance == null || MapManager.Instance == null ||
	    (!synClient && GameManager.Instance.isClient))
		return null;
	ZombieBase azombie = null;
	if (MapManager.Instance.GetGridByWorldPos(pos) != null)
	{
		azombie = GetNewZombie(Type);
	}
	return OutBungiSky(Type, azombie, pos, placePlayer, isHyp, purple, onlineId, synClient);
}

public ZombieBase OutBungiSky(ZombieType Type, ZombieBase Azombie, Vector3 pos, string placePlayer, bool isHyp, bool purple, int onlineId = 0, bool synClient = false)
{
	if (GameManager.Instance == null || MapManager.Instance == null ||
	    (!synClient && GameManager.Instance.isClient))
		return null;
	if (Azombie != null)
	{
		Grid grid = MapManager.Instance.GetGridByWorldPos(pos);
		if (grid == null)
		{
			UnityEngine.Object.Destroy(Azombie.gameObject);
			return null;
		}
		Azombie.PlacePlayer = placePlayer;
		Azombie.CreateInit(inGrid: false, grid, isRat: false, 1);
		List<ZombieType> obj = new List<ZombieType>
		{
			ZombieType.Gargantuar,
			ZombieType.GargantuarHelmet,
			ZombieType.GargantuarHelmetRedeye,
			ZombieType.GargantuarRedeye,
			ZombieType.GargantuarInjured,
			ZombieType.RoadrollerZombie
		};
		ZombieBase bungiBase = GetSummonZombie(ZombieType.BungiZombie, grid.Position, needSpawnLimit: false);
		BungiZombie component = bungiBase as BungiZombie;
		if (component == null)
		{
			if (bungiBase != null) UnityEngine.Object.Destroy(bungiBase.gameObject);
			UnityEngine.Object.Destroy(Azombie.gameObject);
			Debug.LogError("[ZombieManager] BungiZombie prefab is missing BungiZombie component.");
			return null;
		}
		AddZombie(Azombie);
		if (obj.Contains(Type))
		{
			component.Type = BungiZombieType.Heavy;
		}
		else
		{
			component.Type = BungiZombieType.Normal;
		}
		component.Init(grid.Point.y, CurrOrderNum, grid.Position);
		AddZombie(component);
		if (GameManager.Instance.isClient)
		{
			component.OnlineId = onlineId - Azombie.OnlineIdNum;
			Azombie.OnlineId = onlineId;
		}
		else if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
		{
			// The spawn packet reserves OnlineIdNum consecutive IDs for this
			// composite zombie. Match the client-side calculation instead of
			// consuming a fresh ID that shifts the child out of that reserved block.
			component.OnlineId = Azombie.OnlineId - Azombie.OnlineIdNum;
		}
		if (isHyp)
		{
			if (purple)
			{
				Azombie.Hypno(synClient: true);
			}
			else
			{
				Azombie.RatThis(synClient: true);
			}
		}
		else if (purple)
		{
			Azombie.PurpleZombie();
		}
		Azombie.transform.SetParent(RuntimeObjectsRoot);
		Azombie.transform.position = new Vector3(component.transform.position.x + 0.25f, component.transform.position.y - 0.25f);
		component.DropInit(Azombie, () =>
		{
			Azombie.SpawnPos = new Vector3(pos.x, grid.Position.y);
			Azombie.Init(grid.Point.y, CurrOrderNum, new Vector2(Azombie.transform.position.x, grid.Position.y), IsFirst: false);
			if (isHyp)
			{
				hypnoZombies.Remove(Azombie);
				AddZombie(Azombie);
				if (purple)
				{
					Azombie.Hypno(synClient: true);
				}
				else
				{
					Azombie.RatThis(synClient: true);
				}
			}
			else if (purple)
			{
				Azombie.PurpleZombie();
			}
		});
		int[] array = new int[4] { 2, 0, 0, 0 };
		if (isHyp)
		{
			array[2] = 1;
		}
		if (purple)
		{
			array[3] = 1;
		}
		ServerSendZombie(Azombie, Type, pos, grid.Point.y, array);
		if (GameManager.Instance.isServer)
		{
			component.ServerInitInfo();
		}
	}
	return Azombie;
}

private void ServerSendZombie(ZombieBase zombie, ZombieType zombieType, Vector2 pos, int UpdateLine, int[] SPcode)
{
	ZombieNetworkAdapter.SendSpawn(
		GameManager.Instance,
		LV.Instance,
		PvPSelector.Instance,
		OnlineNetworkServer.Instance,
		zombie,
		zombieType,
		pos,
		UpdateLine,
		SPcode);
}

public bool UpdateBungiZombieOnRandomLine(ZombieType Type, Vector3 mapPos)
{
	if (GameManager.Instance == null || GameManager.Instance.isClient || MapManager.Instance == null)
		return false;
	MapBase map = MapManager.Instance.GetCurrMap(mapPos);
	if (map == null) return false;
	int updateLine = map.GetRandomLine(0);
	if (updateLine < 0)
		return false;

	ZombieBase summonZombie = GetSummonZombie(Type, mapPos, needSpawnLimit: true, ref updateLine);
	if (summonZombie != null)
	{
		Grid posByGridVertical = GetPosByGridVertical(mapPos, updateLine, CreateX);
		if (posByGridVertical == null)
		{
			UnityEngine.Object.Destroy(summonZombie.gameObject);
			return false;
		}
		List<Grid> lineAllGrid = MapManager.Instance.GetLineAllGrid(mapPos, posByGridVertical.Point.y);
		if (lineAllGrid == null)
		{
			UnityEngine.Object.Destroy(summonZombie.gameObject);
			return false;
		}
		lineAllGrid.Remove(posByGridVertical);
		List<Grid> list = new List<Grid>(lineAllGrid);
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i].Point.x < 4)
			{
				lineAllGrid.Remove(list[i]);
			}
		}
		if (lineAllGrid.Count == 0)
		{
			UnityEngine.Object.Destroy(summonZombie.gameObject);
			return false;
		}
		return OutBungiSky(Type, summonZombie, lineAllGrid[UnityEngine.Random.Range(0, lineAllGrid.Count)].Position, "", isHyp: false, purple: false) != null;
	}
	return false;
}

public bool UpdateZombieOnRandomLine(ZombieType Type, Vector3 mapPos, int spawnCode = 0)
{
	if (GameManager.Instance == null || GameManager.Instance.isClient || MapManager.Instance == null)
		return false;
	MapBase map = MapManager.Instance.GetCurrMap(mapPos);
	if (map == null) return false;
	int updateLine = map.GetRandomLine(spawnCode);
	if (updateLine < 0)
		return false;

	int num = updateLine;
	ZombieBase zombieBase = GetSummonZombie(Type, mapPos, needSpawnLimit: true, ref updateLine);
	if (spawnCode == 1 && updateLine != num && zombieBase != null)
	{
		UnityEngine.Object.Destroy(zombieBase.gameObject);
		zombieBase = null;
	}
	if (zombieBase != null)
	{
		Grid posByGridVertical = GetPosByGridVertical(mapPos, updateLine, CreateX);
		if (posByGridVertical == null)
		{
			UnityEngine.Object.Destroy(zombieBase.gameObject);
			return false;
		}
		UpdateZombie(Type, zombieBase, new Vector2(CreateX, posByGridVertical.Position.y), updateLine);
	}
	return zombieBase != null;
}

public ZombieBase UpdateZombie(ZombieType Type, Vector2 pos)
{
	if (GameManager.Instance == null || GameManager.Instance.isClient ||
	    MapManager.Instance == null)
		return null;

	Grid gridByWorldPos = MapManager.Instance.GetGridByWorldPos(pos);
	if (gridByWorldPos == null)
		return null;

	ZombieBase newZombie = GetNewZombie(Type);
	if (newZombie != null)
		UpdateZombie(Type, newZombie, pos, gridByWorldPos.Point.y);
	return newZombie;
}

public bool UpdateZombie(ZombieType Type, ZombieBase zombie, Vector2 pos, int UpdateLine)
{
	if (GameManager.Instance == null || GameManager.Instance.isClient)
	{
		return false;
	}
	if (zombie != null)
	{
		AddZombie(zombie);
		zombie.transform.SetParent(RuntimeObjectsRoot);
		zombie.Init(UpdateLine, CurrOrderNum, pos);
		ServerSendZombie(zombie, Type, pos, UpdateLine, new int[4] { 0, 0, 0, 0 });
	}
	return zombie != null;
}

public bool UpdateZombie(ZombieSpawn spawnInfo)
{
	if (spawnInfo == null || spawnInfo.SpCode == null || spawnInfo.SpCode.Length < 4 ||
	    GameManager.Instance == null || LV.Instance == null)
		return false;
	if (LV.Instance.CurrLVType == LVType.PvP && PvPSelector.Instance == null)
		return false;

	ZombieBase zombieBase = null;
	if (LV.Instance.CurrLVType == LVType.PvP && !PvPSelector.Instance.IsSameTeam(spawnInfo.PlacePlayer))
	{
		spawnInfo.SpawnPos = MyTool.ReverseX(spawnInfo.SpawnPos);
	}
	if (spawnInfo.SpCode[0] == 0)
	{
		int updateLine = 0;
		zombieBase = GetSummonZombie(spawnInfo.Type, spawnInfo.SpawnPos, needSpawnLimit: false, ref updateLine);
		if (zombieBase != null)
		{
			AddZombie(zombieBase);
			zombieBase.transform.SetParent(RuntimeObjectsRoot);
			zombieBase.Init(spawnInfo.UpdateLine, CurrOrderNum, spawnInfo.SpawnPos);
			if (LV.Instance.CurrLVType == LVType.PvP && PvPSelector.Instance.IsSameTeam(spawnInfo.PlacePlayer))
			{
				zombieBase.RatThis(synClient: true);
			}
		}
	}
	else if (spawnInfo.SpCode[0] == 1)
	{
		if (LV.Instance.CurrLVType == LVType.PvP && !PvPSelector.Instance.IsSameTeam(GameManager.Instance.HostName))
		{
			if (spawnInfo.SpCode[2] == 1)
			{
				spawnInfo.SpCode[2] = 0;
			}
			else if (spawnInfo.SpCode[2] == 0)
			{
				spawnInfo.SpCode[2] = 1;
			}
		}
		zombieBase = OutGround(spawnInfo.Type, spawnInfo.SpawnPos, spawnInfo.PlacePlayer, spawnInfo.SpCode[1] == 1, spawnInfo.SpCode[2] == 1, spawnInfo.SpCode[3] == 1, synClient: true);
	}
	else if (spawnInfo.SpCode[0] == 2)
	{
		if (LV.Instance.CurrLVType == LVType.PvP && !PvPSelector.Instance.IsSameTeam(GameManager.Instance.HostName))
		{
			if (spawnInfo.SpCode[2] == 1)
			{
				spawnInfo.SpCode[2] = 0;
			}
			else if (spawnInfo.SpCode[2] == 0)
			{
				spawnInfo.SpCode[2] = 1;
			}
		}
		zombieBase = OutBungiSky(spawnInfo.Type, spawnInfo.SpawnPos, spawnInfo.PlacePlayer, spawnInfo.SpCode[2] == 1, spawnInfo.SpCode[3] == 1, spawnInfo.OnlineId, synClient: true);
	}
	if (zombieBase != null)
	{
		zombieBase.OnlineId = spawnInfo.OnlineId;
		zombieBase.PlacePlayer = spawnInfo.PlacePlayer;
	}
	return zombieBase != null;
}

public GameObject CreateOneZombie(GameObject prefab)
{
		ZombieBase component = ZombieFactory.CreateFromPrefab(PoolManager.Instance, prefab);
		if (component == null) return null;
	_ = CurrOrderNum;
	AddZombie(component);
	component.transform.SetParent(RuntimeObjectsRoot);
	return component.gameObject;
}

public GameObject CreateOneZombie(GameObject prefab, int lineNum, Vector2 vector)
{
		if (prefab == null || PoolManager.Instance == null)
			return null;
	MapBase map = MapManager.Instance != null ? MapManager.Instance.GetCurrMap(vector) : null;
	if (map == null || map.MapGridNum.y <= lineNum || lineNum < 0)
		return null;

		ZombieBase component = ZombieFactory.CreateFromPrefab(PoolManager.Instance, prefab);
		if (component == null) return null;
	AddZombie(component);
	component.transform.SetParent(RuntimeObjectsRoot);
	component.Init(lineNum, CurrOrderNum, vector);
	return component.gameObject;
}

public ZombieBase GetNewZombie(ZombieType Type)
{
	return GetSummonZombie(Type, default, needSpawnLimit: false);
}

private ZombieBase GetSummonZombie(ZombieType Type, Vector2 mapPos, bool needSpawnLimit)
{
	int updateLine = 0;
	return GetSummonZombie(Type, mapPos, needSpawnLimit, ref updateLine);
}

private ZombieBase GetSummonZombie(ZombieType Type, Vector2 mapPos, bool needSpawnLimit, ref int updateLine)
{
	return ZombieFactory.Create(
		GameManager.Instance,
		LVManager.Instance,
		MapManager.Instance,
		PoolManager.Instance,
		RuntimeObjectsRoot,
		Type,
		mapPos,
		needSpawnLimit,
		ref updateLine);
}

private Grid GetPosByGridVertical(Vector3 pos, int verticalNum, float x)
{
	return MapManager.Instance.GetGridByWorldPos(pos, verticalNum);
}
}
