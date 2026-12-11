using System;
using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;

public class ZombieManager : MonoBehaviour
{
	public static ZombieManager Instance;

	[SerializeField]
	private List<ZombieBase> zombies = new List<ZombieBase>();

	[SerializeField]
	private List<ZombieBase> hypnoZombies = new List<ZombieBase>();

	private int currOrderNum = 1;

	private UnityAction AllZombieDeadAction;

	private float CreateX = 8.2f;

	public bool ZombieInvincible;

	public bool ZombieDontMove;

	public List<ZombieType> CantBungiSky = new List<ZombieType>
	{
		ZombieType.DiggerZombie,
		ZombieType.BungiZombie,
		ZombieType.HeavyBungiZombie
	};

	private List<ZombieType> Gargantuar = new List<ZombieType>
	{
		ZombieType.GargantuarInjured,
		ZombieType.Gargantuar,
		ZombieType.GargantuarHelmet,
		ZombieType.GargantuarRedeye,
		ZombieType.GargantuarHelmetRedeye,
		ZombieType.SwampGargantuarBlueEye,
		ZombieType.SwampGargantuar,
		ZombieType.SwampGargantuar,
		ZombieType.SwampGargantuarNoCro,
		ZombieType.SwampGargantuarBlueEyeNoCro
	};

	private List<ZombieType> RottenZombieType = new List<ZombieType>();

	public int CurrOrderNum
	{
		get
		{
			currOrderNum++;
			if (currOrderNum > 90)
			{
				currOrderNum = 1;
			}
			return currOrderNum;
		}
	}

	private void Awake()
	{
		Instance = this;
	}

	private void Start()
	{
		Yell();
		foreach (ZombieType value in Enum.GetValues(typeof(ZombieType)))
		{
			RottenZombieType.Add(value);
		}
		List<ZombieType> list = new List<ZombieType>
		{
			ZombieType.SwampGargantuarBlueEyeNoCro,
			ZombieType.SwampGargantuarNoCro,
			ZombieType.GargantuarHelmetRedeye,
			ZombieType.TubeBucketZombie,
			ZombieType.TubeConeZombie,
			ZombieType.TubeDoorZombie,
			ZombieType.BobsledZombieHelmetSled,
			ZombieType.BobsledZombieSled,
			ZombieType.BungiZombie,
			ZombieType.FlagBucketSwampZombie
		};
		RottenZombieType.Remove(ZombieType.Nope);
		RottenZombieType.Remove(ZombieType.PvPTarget);
		RottenZombieType.Remove(ZombieType.IZombieBrain);
		for (int i = 0; i < list.Count; i++)
		{
			RottenZombieType.Remove(list[i]);
		}
	}

	public ZombieBase OnlineGetZombie(int onlineId)
	{
		List<ZombieBase> allZombies = GetAllZombies();
		for (int i = 0; i < allZombies.Count; i++)
		{
			ZombieBase zombie = allZombies[i];
			if (zombie != null && zombie.OnlineId == onlineId)
				return zombie;
		}

		List<ZombieBase> hypnoZombies = GetAllHypZombies();
		for (int i = 0; i < hypnoZombies.Count; i++)
		{
			ZombieBase zombie = hypnoZombies[i];
			if (zombie != null && zombie.OnlineId == onlineId)
				return zombie;
		}

		return null;
	}

	public int GetZombieNum()
	{
		zombies.RemoveAll(zombie => zombie == null);
		return zombies.Count;
	}

	public bool IsGargantuar(ZombieType type)
	{
		return Gargantuar.Contains(type);
	}

	public ZombieType RottenGetZombieType()
	{
		if (RottenZombieType == null || RottenZombieType.Count == 0)
			return ZombieType.NormalZombie;
		return RottenZombieType[UnityEngine.Random.Range(0, RottenZombieType.Count)];
	}

	public void ResetAllSpeedRate()
	{
		for (int i = 0; i < zombies.Count; i++)
		{
			if (zombies[i] != null) zombies[i].ResetSpeedRate();
		}
		for (int j = 0; j < hypnoZombies.Count; j++)
		{
			if (hypnoZombies[j] != null) hypnoZombies[j].ResetSpeedRate();
		}
	}

	public void GameOverPause()
	{
		for (int i = 0; i < zombies.Count; i++)
		{
			if (zombies[i] != null) zombies[i].GameOverFakeDeath();
		}
		for (int j = 0; j < hypnoZombies.Count; j++)
		{
			if (hypnoZombies[j] != null) hypnoZombies[j].GameOverFakeDeath();
		}
	}

	public void ClearAllZombie()
	{
		AllZombieDeadAction = null;
		while (zombies.Count > 0)
		{
			ZombieBase zombie = zombies[0];
			if (zombie != null)
				zombie.DirectDead(canDropItem: false, 0f, synClient: true);
			else
				zombies.RemoveAt(0);
		}
		while (hypnoZombies.Count > 0)
		{
			ZombieBase zombie = hypnoZombies[0];
			if (zombie != null)
				zombie.DirectDead(canDropItem: false, 0f, synClient: true);
			else
				hypnoZombies.RemoveAt(0);
		}
		zombies.Clear();
		hypnoZombies.Clear();
	}

	public void LvReset()
	{
		AllZombieDeadAction = null;
		for (int i = 0; i < zombies.Count; i++)
		{
			if (zombies[i] != null)
			{
				UnityEngine.Object.Destroy(zombies[i].gameObject);
			}
		}
		for (int j = 0; j < hypnoZombies.Count; j++)
		{
			if (hypnoZombies[j] != null)
			{
				UnityEngine.Object.Destroy(hypnoZombies[j].gameObject);
			}
		}
		zombies.Clear();
		hypnoZombies.Clear();
	}

	public int BigHurtAllZombie()
	{
		List<ZombieBase> list = new List<ZombieBase>(zombies);
		int count = 0;
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] == null) continue;
			count++;
			list[i].Hurt(1000000, Vector2.zero, isHard: false, HitSound: false);
		}
		return count;
	}

	public int BigHurtMapZombie(MapBase map)
	{
		List<ZombieBase> list = new List<ZombieBase>(zombies);
		int num = 0;
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] != null && MapManager.Instance != null &&
			    MapManager.Instance.GetCurrMap(list[i].transform.position) == map)
			{
				num++;
				list[i].Hurt(1000000, Vector2.zero, isHard: false, HitSound: false);
			}
		}
		return num;
	}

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
					summonZombie.transform.SetParent(base.transform);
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
			Azombie.transform.SetParent(base.transform);
			Azombie.CreateInit(inGrid: false, grid, isRat: false, 1);
			if (GameManager.Instance.GameConf == null || GameManager.Instance.GameConf.ZombieOutGround == null)
			{
				UnityEngine.Object.Destroy(Azombie.gameObject);
				return null;
			}
			GameObject outGroundObject = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.ZombieOutGround);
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
			Azombie.transform.SetParent(base.transform);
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
			component.transform.SetParent(base.transform);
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
			Azombie.transform.SetParent(base.transform);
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
		if (GameManager.Instance != null && GameManager.Instance.isServer &&
		    OnlineNetworkServer.Instance != null && zombie != null && SPcode != null && LV.Instance != null)
		{
			if (LV.Instance.CurrLVType == LVType.PvP && PvPSelector.Instance == null)
			{
				Debug.LogError("[ZombieManager] PvP selector is missing; zombie spawn cannot be synchronized safely.");
				return;
			}
			ZombieSpawn zombieSpawn = new ZombieSpawn();
			zombieSpawn.SpawnPos = pos;
			zombieSpawn.SpCode = SPcode;
			if (LV.Instance.CurrLVType == LVType.PvP && !PvPSelector.Instance.IsSameTeam(zombie.PlacePlayer))
			{
				zombieSpawn.SpawnPos = new Vector2(0f - zombieSpawn.SpawnPos.x, zombieSpawn.SpawnPos.y);
			}
			for (int i = 0; i < zombie.OnlineIdNum; i++)
			{
				zombieSpawn.OnlineId = OnlineNetworkServer.Instance.ItemId;
			}
			zombie.OnlineId = zombieSpawn.OnlineId;
			zombieSpawn.PlacePlayer = zombie.PlacePlayer;
			zombieSpawn.Type = zombieType;
			zombieSpawn.UpdateLine = UpdateLine;
			OnlineNetworkServer.Instance.SpawnZombie(zombieSpawn);
			zombie.ServerInitInfo();
		}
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
			zombie.transform.SetParent(base.transform);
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
				zombieBase.transform.SetParent(base.transform);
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
		if (prefab == null || PoolManager.Instance == null) return null;
		GameObject zombieObject = PoolManager.Instance.GetObj(prefab);
		ZombieBase component = zombieObject != null ? zombieObject.GetComponent<ZombieBase>() : null;
		if (component == null)
		{
			if (zombieObject != null) UnityEngine.Object.Destroy(zombieObject);
			Debug.LogError("[ZombieManager] Zombie prefab is missing ZombieBase: " + prefab.name);
			return null;
		}
		_ = CurrOrderNum;
		AddZombie(component);
		component.transform.SetParent(base.transform);
		return component.gameObject;
	}

	public GameObject CreateOneZombie(GameObject prefab, int lineNum, Vector2 vector)
	{
		if (prefab == null || PoolManager.Instance == null)
		{
			return null;
		}
		MapBase map = MapManager.Instance != null ? MapManager.Instance.GetCurrMap(vector) : null;
		if (map == null || map.MapGridNum.y <= lineNum || lineNum < 0)
			return null;

		GameObject zombieObject = PoolManager.Instance.GetObj(prefab);
		ZombieBase component = zombieObject != null ? zombieObject.GetComponent<ZombieBase>() : null;
		if (component == null)
		{
			if (zombieObject != null) UnityEngine.Object.Destroy(zombieObject);
			Debug.LogError("[ZombieManager] Zombie prefab is missing ZombieBase: " + prefab.name);
			return null;
		}
		AddZombie(component);
		component.transform.SetParent(base.transform);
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

	private GameObject GetZombiePrefab(ZombieType type)
	{
		if (GameManager.Instance == null || GameManager.Instance.GameConf == null)
			return null;

		return type switch
		{
\t\t\tZombieType.PvPTarget => GameManager.Instance.GameConf.PvPTarget,
\t\t\tZombieType.IZombieBrain => GameManager.Instance.GameConf.IZombieBrain,
\t\t\tZombieType.NormalZombie => GameManager.Instance.GameConf.Zombie,
\t\t\tZombieType.FlagZombie => GameManager.Instance.GameConf.Zombie,
            ZombieType.FlagConeZombie => GameManager.Instance.GameConf.Zombie,
\t\t\tZombieType.FlagBucketZombie => GameManager.Instance.GameConf.Zombie,
\t\t\tZombieType.TubeZombie => GameManager.Instance.GameConf.Zombie,
\t\t\tZombieType.TubeConeZombie => GameManager.Instance.GameConf.Zombie,
\t\t\tZombieType.TubeBucketZombie => GameManager.Instance.GameConf.Zombie,
\t\t\tZombieType.TubeDoorZombie => GameManager.Instance.GameConf.Zombie,
\t\t\tZombieType.TubeDoorConeZombie => GameManager.Instance.GameConf.Zombie,
\t\t\tZombieType.TubeDoorBucketZombie => GameManager.Instance.GameConf.Zombie,
\t\t\tZombieType.BobsledZombie => GameManager.Instance.GameConf.BobsledZombie,
\t\t\tZombieType.BobsledZombieHelmet => GameManager.Instance.GameConf.BobsledZombie,
\t\t\tZombieType.BobsledZombieSled => GameManager.Instance.GameConf.BobsledZombie,
\t\t\tZombieType.BobsledZombieHelmetSled => GameManager.Instance.GameConf.BobsledZombie,
\t\t\tZombieType.ImpZpmbie => GameManager.Instance.GameConf.ImpZombie,
\t\t\tZombieType.ConeZombie => GameManager.Instance.GameConf.Zombie,
\t\t\tZombieType.Polevaulter => GameManager.Instance.GameConf.Polevaulter,
\t\t\tZombieType.PaperZombie => GameManager.Instance.GameConf.PaperZombie,
\t\t\tZombieType.DiggerZombie => GameManager.Instance.GameConf.DiggerZombie,
\t\t\tZombieType.BalloonZombie => GameManager.Instance.GameConf.BalloonZombie,
\t\t\tZombieType.JacksonZombie => GameManager.Instance.GameConf.JacksonZombie,
\t\t\tZombieType.DancerZombie => GameManager.Instance.GameConf.DancerZombie,
\t\t\tZombieType.SnorkleZombie => GameManager.Instance.GameConf.SnorkleZombie,
\t\t\tZombieType.SnorkleZombieHelmet => GameManager.Instance.GameConf.SnorkleZombie,
\t\t\tZombieType.LadderZombie => GameManager.Instance.GameConf.LadderZombie,
\t\t\tZombieType.DolphinriderZombie => GameManager.Instance.GameConf.DolphinriderZombie,
\t\t\tZombieType.BucketZombie => GameManager.Instance.GameConf.Zombie,
\t\t\tZombieType.DoorZombie => GameManager.Instance.GameConf.Zombie,
\t\t\tZombieType.Yeti => GameManager.Instance.GameConf.Yeti,
\t\t\tZombieType.JackboxZombie => GameManager.Instance.GameConf.JackboxZombie,
\t\t\tZombieType.PogoZombie => GameManager.Instance.GameConf.PogoZombie,
\t\t\tZombieType.DoorAndCone => GameManager.Instance.GameConf.Zombie,
\t\t\tZombieType.FootballZombie => GameManager.Instance.GameConf.Zombie_Football,
\t\t\tZombieType.Zomboni => GameManager.Instance.GameConf.ZamboniZombie,
\t\t\tZombieType.BungiZombie => GameManager.Instance.GameConf.BungiZombie,
\t\t\tZombieType.HeavyBungiZombie => GameManager.Instance.GameConf.BungiZombie,
\t\t\tZombieType.GargantuarInjured => GameManager.Instance.GameConf.Gargantuar,
\t\t\tZombieType.CatapultZombie => GameManager.Instance.GameConf.CatapultZombie,
\t\t\tZombieType.RockCatapultZombie => GameManager.Instance.GameConf.CatapultZombie,
\t\t\tZombieType.RoadrollerZombie => GameManager.Instance.GameConf.RoadrollerZombie,
\t\t\tZombieType.DoorAndBucket => GameManager.Instance.GameConf.Zombie,
\t\t\tZombieType.BlackFootball => GameManager.Instance.GameConf.Zombie_BlackFootball,
\t\t\tZombieType.Gargantuar => GameManager.Instance.GameConf.Gargantuar,
\t\t\tZombieType.GargantuarRedeye => GameManager.Instance.GameConf.Gargantuar,
\t\t\tZombieType.GargantuarHelmet => GameManager.Instance.GameConf.Gargantuar,
\t\t\tZombieType.GargantuarHelmetRedeye => GameManager.Instance.GameConf.Gargantuar,
\t\t\tZombieType.SwampNormal => GameManager.Instance.GameConf.SwampZombie,
\t\t\tZombieType.FlagSwampZombie => GameManager.Instance.GameConf.SwampZombie,
            ZombieType.FlagStoolZombie => GameManager.Instance.GameConf.SwampZombie,
            ZombieType.FlagBucketSwampZombie => GameManager.Instance.GameConf.SwampZombie,
\t\t\tZombieType.StoolZombie => GameManager.Instance.GameConf.SwampZombie,
\t\t\tZombieType.SwampBucket => GameManager.Instance.GameConf.SwampZombie,
\t\t\tZombieType.SwampDoor => GameManager.Instance.GameConf.SwampZombie,
\t\t\tZombieType.SwampDoorAndStool => GameManager.Instance.GameConf.SwampZombie,
\t\t\tZombieType.SwampDoorAndBucket => GameManager.Instance.GameConf.SwampZombie,
\t\t\tZombieType.Ghost => GameManager.Instance.GameConf.GhostZombie,
\t\t\tZombieType.Crocodile => GameManager.Instance.GameConf.Crocodile,
\t\t\tZombieType.StarveZombie => GameManager.Instance.GameConf.StarveZombie,
\t\t\tZombieType.SlimeZombie => GameManager.Instance.GameConf.SlimeZombie,
\t\t\tZombieType.SwampGargantuar => GameManager.Instance.GameConf.SwampGargantuar,
\t\t\tZombieType.SwampGargantuarNoCro => GameManager.Instance.GameConf.SwampGargantuar,
\t\t\tZombieType.SwampGargantuarBlueEye => GameManager.Instance.GameConf.SwampGargantuar,
\t\t\tZombieType.SwampGargantuarBlueEyeNoCro => GameManager.Instance.GameConf.SwampGargantuar,
\t\t\tZombieType.PeaShooterZombie => GameManager.Instance.GameConf.PeaShooterZombie,
\t\t\tZombieType.SnowpeaShooterZombie => GameManager.Instance.GameConf.SnowpeaShooterZombie,
\t\t\tZombieType.TorchwoodZombie => GameManager.Instance.GameConf.TorchwoodZombie,
\t\t\tZombieType.HyponShroomZombie => GameManager.Instance.GameConf.HyponShroomZombie,
\t\t\tZombieType.WallNutZombie => GameManager.Instance.GameConf.WallnutZombie,
\t\t\tZombieType.TallNutZombie => GameManager.Instance.GameConf.TallnutZombie,
\t\t\tZombieType.RepeaterZombie => GameManager.Instance.GameConf.RepeaterZombie,
\t\t\tZombieType.GatlingZombie => GameManager.Instance.GameConf.GatlingZombie,
\t\t\tZombieType.JalapenoZombie => GameManager.Instance.GameConf.JalapenoZombie,
\t\t\tZombieType.IceShroomZombie => GameManager.Instance.GameConf.IceShroomZombie,
\t\t\tZombieType.DoomShroomZombie => GameManager.Instance.GameConf.DoomShroomZombie,
\t\t\tZombieType.SnowRepeaterZombie => GameManager.Instance.GameConf.SnowRepeaterZombie,
\t\t\tZombieType.FumeShroomZombie => GameManager.Instance.GameConf.FumeShroomZombie,
\t\t\tZombieType.GloomShroomZombie => GameManager.Instance.GameConf.GloomShroomZombie,
\t\t\tZombieType.StarfruitZombie => GameManager.Instance.GameConf.StarfruitZombie,
\t\t\tZombieType.SunflowerZombie => GameManager.Instance.GameConf.SunflowerZombie,
\t\t\tZombieType.SquashZombie => GameManager.Instance.GameConf.SquashZombie,
\t\t\tZombieType.UmbrellaZombie => GameManager.Instance.GameConf.UmbrallaZombie,
\t\t\tZombieType.MelonpultZombie => GameManager.Instance.GameConf.WaterMelonZombie,
\t\t\tZombieType.WinterMelonZombie => GameManager.Instance.GameConf.WinterMelonZombie,
\t\t\tZombieType.CabbagepultZombie => GameManager.Instance.GameConf.CabbagepultZombie,
			_ => null
		};
	}

	private System.Type GetZombieComponentType(ZombieType type)
	{
		return type switch
		{
\t\t\tZombieType.PvPTarget => typeof(ZombieBase),
\t\t\tZombieType.IZombieBrain => typeof(ZombieBase),
\t\t\tZombieType.NormalZombie => typeof(Zombie),
\t\t\tZombieType.FlagZombie => typeof(Zombie),
            ZombieType.FlagConeZombie => typeof(Zombie),
\t\t\tZombieType.FlagBucketZombie => typeof(Zombie),
\t\t\tZombieType.TubeZombie => typeof(Zombie),
\t\t\tZombieType.TubeConeZombie => typeof(Zombie),
\t\t\tZombieType.TubeBucketZombie => typeof(Zombie),
\t\t\tZombieType.TubeDoorZombie => typeof(Zombie),
\t\t\tZombieType.TubeDoorConeZombie => typeof(Zombie),
\t\t\tZombieType.TubeDoorBucketZombie => typeof(Zombie),
\t\t\tZombieType.BobsledZombie => typeof(BobsledZombie),
\t\t\tZombieType.BobsledZombieHelmet => typeof(BobsledZombie),
\t\t\tZombieType.BobsledZombieSled => typeof(BobsledZombie),
\t\t\tZombieType.BobsledZombieHelmetSled => typeof(BobsledZombie),
\t\t\tZombieType.ImpZpmbie => typeof(ImpZombie),
\t\t\tZombieType.ConeZombie => typeof(Zombie),
\t\t\tZombieType.Polevaulter => typeof(Polevaulter),
\t\t\tZombieType.PaperZombie => typeof(PaperZombie),
\t\t\tZombieType.DiggerZombie => typeof(DiggerZombie),
\t\t\tZombieType.BalloonZombie => typeof(BalloonZombie),
\t\t\tZombieType.JacksonZombie => typeof(JacksonZombie),
\t\t\tZombieType.DancerZombie => typeof(DancerZombie),
\t\t\tZombieType.SnorkleZombie => typeof(SnorkleZombie),
\t\t\tZombieType.SnorkleZombieHelmet => typeof(SnorkleZombie),
\t\t\tZombieType.LadderZombie => typeof(LadderZombie),
\t\t\tZombieType.DolphinriderZombie => typeof(DolphinriderZombie),
\t\t\tZombieType.BucketZombie => typeof(Zombie),
\t\t\tZombieType.DoorZombie => typeof(Zombie),
\t\t\tZombieType.Yeti => typeof(Yeti),
\t\t\tZombieType.JackboxZombie => typeof(JackboxZombie),
\t\t\tZombieType.PogoZombie => typeof(PogoZombie),
\t\t\tZombieType.DoorAndCone => typeof(Zombie),
\t\t\tZombieType.FootballZombie => typeof(FootballZombie),
\t\t\tZombieType.Zomboni => typeof(Zamboni),
\t\t\tZombieType.BungiZombie => typeof(BungiZombie),
\t\t\tZombieType.HeavyBungiZombie => typeof(BungiZombie),
\t\t\tZombieType.GargantuarInjured => typeof(Gargantuar),
\t\t\tZombieType.CatapultZombie => typeof(CatapultZombie),
\t\t\tZombieType.RockCatapultZombie => typeof(CatapultZombie),
\t\t\tZombieType.RoadrollerZombie => typeof(RoadrollerZombie),
\t\t\tZombieType.DoorAndBucket => typeof(Zombie),
\t\t\tZombieType.BlackFootball => typeof(FootballZombie),
\t\t\tZombieType.Gargantuar => typeof(Gargantuar),
\t\t\tZombieType.GargantuarRedeye => typeof(Gargantuar),
\t\t\tZombieType.GargantuarHelmet => typeof(Gargantuar),
\t\t\tZombieType.GargantuarHelmetRedeye => typeof(Gargantuar),
\t\t\tZombieType.SwampNormal => typeof(SwampZombie),
\t\t\tZombieType.FlagSwampZombie => typeof(SwampZombie),
            ZombieType.FlagStoolZombie => typeof(SwampZombie),
            ZombieType.FlagBucketSwampZombie => typeof(SwampZombie),
\t\t\tZombieType.StoolZombie => typeof(SwampZombie),
\t\t\tZombieType.SwampBucket => typeof(SwampZombie),
\t\t\tZombieType.SwampDoor => typeof(SwampZombie),
\t\t\tZombieType.SwampDoorAndStool => typeof(SwampZombie),
\t\t\tZombieType.SwampDoorAndBucket => typeof(SwampZombie),
\t\t\tZombieType.Ghost => typeof(Ghost),
\t\t\tZombieType.Crocodile => typeof(Crocodile),
\t\t\tZombieType.StarveZombie => typeof(StarveZombie),
\t\t\tZombieType.SlimeZombie => typeof(SlimeZombie),
\t\t\tZombieType.SwampGargantuar => typeof(SwampGargantuar),
\t\t\tZombieType.SwampGargantuarNoCro => typeof(SwampGargantuar),
\t\t\tZombieType.SwampGargantuarBlueEye => typeof(SwampGargantuar),
\t\t\tZombieType.SwampGargantuarBlueEyeNoCro => typeof(SwampGargantuar),
\t\t\tZombieType.PeaShooterZombie => typeof(PlantZombie),
\t\t\tZombieType.SnowpeaShooterZombie => typeof(PlantZombie),
\t\t\tZombieType.TorchwoodZombie => typeof(PlantZombie),
\t\t\tZombieType.HyponShroomZombie => typeof(PlantZombie),
\t\t\tZombieType.WallNutZombie => typeof(PlantZombie),
\t\t\tZombieType.TallNutZombie => typeof(PlantZombie),
\t\t\tZombieType.RepeaterZombie => typeof(PlantZombie),
\t\t\tZombieType.GatlingZombie => typeof(PlantZombie),
\t\t\tZombieType.JalapenoZombie => typeof(PlantZombie),
\t\t\tZombieType.IceShroomZombie => typeof(PlantZombie),
\t\t\tZombieType.DoomShroomZombie => typeof(PlantZombie),
\t\t\tZombieType.SnowRepeaterZombie => typeof(PlantZombie),
\t\t\tZombieType.FumeShroomZombie => typeof(PlantZombie),
\t\t\tZombieType.GloomShroomZombie => typeof(PlantZombie),
\t\t\tZombieType.StarfruitZombie => typeof(PlantZombie),
\t\t\tZombieType.SunflowerZombie => typeof(PlantZombie),
\t\t\tZombieType.SquashZombie => typeof(PlantZombie),
\t\t\tZombieType.UmbrellaZombie => typeof(PlantZombie),
\t\t\tZombieType.MelonpultZombie => typeof(PlantZombie),
\t\t\tZombieType.WinterMelonZombie => typeof(PlantZombie),
\t\t\tZombieType.CabbagepultZombie => typeof(PlantZombie),
			_ => null
		};
	}

	private T GetPooledComponent<T>(GameObject prefab, ZombieType type) where T : Component
	{
		if (prefab == null || PoolManager.Instance == null)
		{
			Debug.LogError("[ZombieManager] Cannot spawn " + type + ": prefab or pool manager is missing.");
			return null;
		}

		GameObject pooledObject = PoolManager.Instance.GetObj(prefab);
		if (pooledObject == null)
		{
			Debug.LogError("[ZombieManager] Pool failed to provide an instance for zombie type " + type + ".");
			return null;
		}

		T component = pooledObject.GetComponent<T>();
		if (component == null)
		{
			Debug.LogError("[ZombieManager] Pooled object '" + pooledObject.name +
			               "' is missing component " + typeof(T).Name + " for zombie type " + type + ".");
			UnityEngine.Object.Destroy(pooledObject);
			return null;
		}

		return component;
	}

	private ZombieBase GetSummonZombie(ZombieType Type, Vector2 mapPos, bool needSpawnLimit, ref int updateLine)
	{
		if (GameManager.Instance == null || GameManager.Instance.GameConf == null ||
		    MapManager.Instance == null || PoolManager.Instance == null)
			return null;

		GameObject requiredPrefab = GetZombiePrefab(Type);
		System.Type requiredComponent = GetZombieComponentType(Type);
		if (requiredPrefab == null || requiredComponent == null)
		{
			Debug.LogError("[ZombieManager] Missing prefab or component mapping for zombie type: " + Type);
			return null;
		}
		if (requiredPrefab.GetComponent(requiredComponent) == null)
		{
			Debug.LogError("[ZombieManager] Prefab '" + requiredPrefab.name +
			               "' does not contain " + requiredComponent.Name +
			               " required by zombie type " + Type + ".");
			return null;
		}

		ZombieBase zombieBase = null;
		switch (Type)
		{
		case ZombieType.PvPTarget:
			zombieBase = GetPooledComponent<ZombieBase>(GameManager.Instance.GameConf.PvPTarget, Type);
			break;
		case ZombieType.IZombieBrain:
			zombieBase = GetPooledComponent<ZombieBase>(GameManager.Instance.GameConf.IZombieBrain, Type);
			break;
		case ZombieType.NormalZombie:
		{
			Zombie component35 = GetPooledComponent<Zombie>(GameManager.Instance.GameConf.Zombie, Type);
			if (component35 != null) component35.Type = NormalZombieType.Normal;
			zombieBase = component35;
			break;
		}
		case ZombieType.FlagZombie:
		{
			Zombie component32 = GetPooledComponent<Zombie>(GameManager.Instance.GameConf.Zombie, Type);
			if (component32 != null) component32.Type = NormalZombieType.Flag;
			zombieBase = component32;
			break;
		}
		        case ZombieType.FlagConeZombie:
        {
            Zombie componentFlagCone = GetPooledComponent<Zombie>(GameManager.Instance.GameConf.Zombie, Type);
            if (componentFlagCone != null) componentFlagCone.Type = NormalZombieType.FlagCone;
            zombieBase = componentFlagCone;
            break;
        }
case ZombieType.FlagBucketZombie:
		{
			Zombie component24 = GetPooledComponent<Zombie>(GameManager.Instance.GameConf.Zombie, Type);
			if (component24 != null) component24.Type = NormalZombieType.FlagBucket;
			zombieBase = component24;
			break;
		}
		case ZombieType.TubeZombie:
		{
			Grid waterGrid8 = MapManager.Instance.GetWaterGrid(mapPos);
			Zombie component34 = GetPooledComponent<Zombie>(GameManager.Instance.GameConf.Zombie, Type);
			if (component34 != null) component34.Type = NormalZombieType.Tube;
			zombieBase = component34;
			if (waterGrid8 != null)
			{
				updateLine = waterGrid8.Point.y;
			}
			break;
		}
		case ZombieType.TubeConeZombie:
		{
			Grid waterGrid6 = MapManager.Instance.GetWaterGrid(mapPos);
			Zombie component33 = GetPooledComponent<Zombie>(GameManager.Instance.GameConf.Zombie, Type);
			if (component33 != null) component33.Type = NormalZombieType.TubeCone;
			zombieBase = component33;
			if (waterGrid6 != null)
			{
				updateLine = waterGrid6.Point.y;
			}
			break;
		}
		case ZombieType.TubeBucketZombie:
		{
			Grid waterGrid9 = MapManager.Instance.GetWaterGrid(mapPos);
			Zombie component41 = GetPooledComponent<Zombie>(GameManager.Instance.GameConf.Zombie, Type);
			if (component41 != null) component41.Type = NormalZombieType.TubeBucket;
			zombieBase = component41;
			if (waterGrid9 != null)
			{
				updateLine = waterGrid9.Point.y;
			}
			break;
		}
		case ZombieType.TubeDoorZombie:
		{
			Grid waterGrid4 = MapManager.Instance.GetWaterGrid(mapPos);
			Zombie component27 = GetPooledComponent<Zombie>(GameManager.Instance.GameConf.Zombie, Type);
			if (component27 != null) component27.Type = NormalZombieType.TubeDoor;
			zombieBase = component27;
			if (waterGrid4 != null)
			{
				updateLine = waterGrid4.Point.y;
			}
			break;
		}
		case ZombieType.TubeDoorConeZombie:
		{
			Grid waterGrid = MapManager.Instance.GetWaterGrid(mapPos);
			Zombie component14 = GetPooledComponent<Zombie>(GameManager.Instance.GameConf.Zombie, Type);
			if (component14 != null) component14.Type = NormalZombieType.TubeDoorCone;
			zombieBase = component14;
			if (waterGrid != null)
			{
				updateLine = waterGrid.Point.y;
			}
			break;
		}
		case ZombieType.TubeDoorBucketZombie:
		{
			Grid waterGrid3 = MapManager.Instance.GetWaterGrid(mapPos);
			Zombie component26 = GetPooledComponent<Zombie>(GameManager.Instance.GameConf.Zombie, Type);
			if (component26 != null) component26.Type = NormalZombieType.TubeDoorBucket;
			zombieBase = component26;
			if (waterGrid3 != null)
			{
				updateLine = waterGrid3.Point.y;
			}
			break;
		}
		case ZombieType.BobsledZombie:
		{
			BobsledZombie component43 = GetPooledComponent<BobsledZombie>(GameManager.Instance.GameConf.BobsledZombie, Type);
			if (component43 != null) component43.Type = BobsledType.Normal;
			zombieBase = component43;
			break;
		}
		case ZombieType.BobsledZombieHelmet:
		{
			BobsledZombie component46 = GetPooledComponent<BobsledZombie>(GameManager.Instance.GameConf.BobsledZombie, Type);
			if (component46 != null) component46.Type = BobsledType.Helmet;
			zombieBase = component46;
			break;
		}
		case ZombieType.BobsledZombieSled:
			if (LVManager.Instance != null && LVManager.Instance.CurrLVState == LVState.Fighting)
			{
				Grid haveIceFirstGrid = MapManager.Instance.GetHaveIceFirstGrid(mapPos);
				if (haveIceFirstGrid != null || !needSpawnLimit)
				{
					if (haveIceFirstGrid != null)
					{
						updateLine = haveIceFirstGrid.Point.y;
					}
					BobsledZombie component36 = GetPooledComponent<BobsledZombie>(GameManager.Instance.GameConf.BobsledZombie, Type);
					if (component36 != null) component36.Type = BobsledType.Sled;
					zombieBase = component36;
				}
			}
			else
			{
				BobsledZombie component37 = GetPooledComponent<BobsledZombie>(GameManager.Instance.GameConf.BobsledZombie, Type);
				if (component37 != null) component37.Type = BobsledType.Sled;
				zombieBase = component37;
			}
			break;
		case ZombieType.BobsledZombieHelmetSled:
			if (LVManager.Instance != null && LVManager.Instance.CurrLVState == LVState.Fighting)
			{
				Grid haveIceFirstGrid2 = MapManager.Instance.GetHaveIceFirstGrid(mapPos);
				if (haveIceFirstGrid2 != null || !needSpawnLimit)
				{
					if (haveIceFirstGrid2 != null)
					{
						updateLine = haveIceFirstGrid2.Point.y;
					}
					BobsledZombie component44 = GetPooledComponent<BobsledZombie>(GameManager.Instance.GameConf.BobsledZombie, Type);
					if (component44 != null) component44.Type = BobsledType.HelmetAndSled;
					zombieBase = component44;
				}
			}
			else
			{
				BobsledZombie component45 = GetPooledComponent<BobsledZombie>(GameManager.Instance.GameConf.BobsledZombie, Type);
				if (component45 != null) component45.Type = BobsledType.Helmet;
				zombieBase = component45;
			}
			break;
		case ZombieType.ImpZpmbie:
			zombieBase = GetPooledComponent<ImpZombie>(GameManager.Instance.GameConf.ImpZombie, Type);
			break;
		case ZombieType.ConeZombie:
		{
			Zombie component42 = GetPooledComponent<Zombie>(GameManager.Instance.GameConf.Zombie, Type);
			if (component42 != null) component42.Type = NormalZombieType.Cone;
			zombieBase = component42;
			break;
		}
		case ZombieType.Polevaulter:
			zombieBase = GetPooledComponent<Polevaulter>(GameManager.Instance.GameConf.Polevaulter, Type);
			break;
		case ZombieType.PaperZombie:
			zombieBase = GetPooledComponent<PaperZombie>(GameManager.Instance.GameConf.PaperZombie, Type);
			break;
		case ZombieType.DiggerZombie:
		{
			int noWaterGrid7 = MapManager.Instance.GetNoWaterGrid(mapPos, moveOnIce: false);
			if (noWaterGrid7 != -1 || !needSpawnLimit)
			{
				DiggerZombie component40 = GetPooledComponent<DiggerZombie>(GameManager.Instance.GameConf.DiggerZombie, Type);
				updateLine = noWaterGrid7;
				zombieBase = component40;
			}
			break;
		}
		case ZombieType.BalloonZombie:
			zombieBase = GetPooledComponent<BalloonZombie>(GameManager.Instance.GameConf.BalloonZombie, Type);
			break;
		case ZombieType.JacksonZombie:
			zombieBase = GetPooledComponent<JacksonZombie>(GameManager.Instance.GameConf.JacksonZombie, Type);
			break;
		case ZombieType.DancerZombie:
			zombieBase = GetPooledComponent<DancerZombie>(GameManager.Instance.GameConf.DancerZombie, Type);
			break;
		case ZombieType.SnorkleZombie:
		{
			Grid waterGrid7 = MapManager.Instance.GetWaterGrid(mapPos);
			if (waterGrid7 != null || !needSpawnLimit)
			{
				zombieBase = GetPooledComponent<SnorkleZombie>(GameManager.Instance.GameConf.SnorkleZombie, Type);
				if (waterGrid7 != null)
				{
					updateLine = waterGrid7.Point.y;
				}
			}
			break;
		}
		case ZombieType.SnorkleZombieHelmet:
		{
			Grid waterGrid5 = MapManager.Instance.GetWaterGrid(mapPos);
			if (waterGrid5 != null || !needSpawnLimit)
			{
				SnorkleZombie component29 = GetPooledComponent<SnorkleZombie>(GameManager.Instance.GameConf.SnorkleZombie, Type);
				if (component29 != null) component29.Type = SnorkleType.Helmet;
				zombieBase = component29;
				if (waterGrid5 != null)
				{
					updateLine = waterGrid5.Point.y;
				}
			}
			break;
		}
		case ZombieType.LadderZombie:
			zombieBase = GetPooledComponent<LadderZombie>(GameManager.Instance.GameConf.LadderZombie, Type);
			break;
		case ZombieType.DolphinriderZombie:
		{
			Grid waterGrid2 = MapManager.Instance.GetWaterGrid(mapPos);
			if (waterGrid2 != null || !needSpawnLimit)
			{
				zombieBase = GetPooledComponent<DolphinriderZombie>(GameManager.Instance.GameConf.DolphinriderZombie, Type);
				if (waterGrid2 != null)
				{
					updateLine = waterGrid2.Point.y;
				}
			}
			break;
		}
		case ZombieType.BucketZombie:
		{
			Zombie component21 = GetPooledComponent<Zombie>(GameManager.Instance.GameConf.Zombie, Type);
			if (component21 != null) component21.Type = NormalZombieType.Bucket;
			zombieBase = component21;
			break;
		}
		case ZombieType.DoorZombie:
		{
			Zombie component22 = GetPooledComponent<Zombie>(GameManager.Instance.GameConf.Zombie, Type);
			if (component22 != null) component22.Type = NormalZombieType.Door;
			zombieBase = component22;
			break;
		}
		case ZombieType.Yeti:
			zombieBase = GetPooledComponent<Yeti>(GameManager.Instance.GameConf.Yeti, Type);
			break;
		case ZombieType.JackboxZombie:
			zombieBase = GetPooledComponent<JackboxZombie>(GameManager.Instance.GameConf.JackboxZombie, Type);
			break;
		case ZombieType.PogoZombie:
			zombieBase = GetPooledComponent<PogoZombie>(GameManager.Instance.GameConf.PogoZombie, Type);
			break;
		case ZombieType.DoorAndCone:
		{
			Zombie component16 = GetPooledComponent<Zombie>(GameManager.Instance.GameConf.Zombie, Type);
			if (component16 != null) component16.Type = NormalZombieType.DoorAndCone;
			zombieBase = component16;
			break;
		}
		case ZombieType.FootballZombie:
		{
			FootballZombie component13 = GetPooledComponent<FootballZombie>(GameManager.Instance.GameConf.Zombie_Football, Type);
			if (component13 != null) component13.Type = FootballZombieType.Normal;
			zombieBase = component13;
			break;
		}
		case ZombieType.Zomboni:
		{
			int noWaterGrid8 = MapManager.Instance.GetNoWaterGrid(mapPos, moveOnIce: true);
			if (noWaterGrid8 != -1 || !needSpawnLimit)
			{
				zombieBase = GetPooledComponent<Zamboni>(GameManager.Instance.GameConf.ZamboniZombie, Type);
				updateLine = noWaterGrid8;
			}
			break;
		}
		case ZombieType.BungiZombie:
			if (needSpawnLimit)
			{
				Grid havePlantGrid2 = MapManager.Instance.GetHavePlantGrid(mapPos);
				if (havePlantGrid2 != null && !havePlantGrid2.isZombieSigned && havePlantGrid2.CurrPlantBase != null && havePlantGrid2.CurrPlantBase.GetPlantType() != PlantType.CobCannon && havePlantGrid2.Cage == null && (!(havePlantGrid2.CurrPlantBase.CarryPlant != null) || havePlantGrid2.CurrPlantBase.CarryPlant.GetPlantType() != PlantType.CobCannon))
				{
					BungiZombie component38 = GetPooledComponent<BungiZombie>(GameManager.Instance.GameConf.BungiZombie, Type);
					if (component38 != null) component38.SpawnGrid = havePlantGrid2;
					if (component38 != null) component38.Type = BungiZombieType.Normal;
					zombieBase = component38;
				}
			}
			else
			{
				BungiZombie component39 = GetPooledComponent<BungiZombie>(GameManager.Instance.GameConf.BungiZombie, Type);
				if (component39 != null) component39.Type = BungiZombieType.Normal;
				updateLine = 0;
				zombieBase = component39;
			}
			break;
		case ZombieType.HeavyBungiZombie:
			if (needSpawnLimit)
			{
				Grid havePlantGrid = MapManager.Instance.GetHavePlantGrid(mapPos);
				if (havePlantGrid != null && !havePlantGrid.isZombieSigned && !havePlantGrid.isNoIceWater && havePlantGrid.CurrPlantBase != null && havePlantGrid.CurrPlantBase.GetPlantType() != PlantType.CobCannon && havePlantGrid.Cage == null && (!(havePlantGrid.CurrPlantBase.CarryPlant != null) || havePlantGrid.CurrPlantBase.CarryPlant.GetPlantType() != PlantType.CobCannon))
				{
					BungiZombie component30 = GetPooledComponent<BungiZombie>(GameManager.Instance.GameConf.BungiZombie, Type);
					if (component30 != null) component30.Type = BungiZombieType.Heavy;
					if (component30 != null) component30.SpawnGrid = havePlantGrid;
					zombieBase = component30;
				}
			}
			else
			{
				BungiZombie component31 = GetPooledComponent<BungiZombie>(GameManager.Instance.GameConf.BungiZombie, Type);
				if (component31 != null) component31.Type = BungiZombieType.Heavy;
				updateLine = 0;
				zombieBase = component31;
			}
			break;
		case ZombieType.GargantuarInjured:
		{
			int noWaterGrid6 = MapManager.Instance.GetNoWaterGrid(mapPos, moveOnIce: true);
			if (noWaterGrid6 != -1 || !needSpawnLimit)
			{
				Gargantuar component28 = GetPooledComponent<Gargantuar>(GameManager.Instance.GameConf.Gargantuar, Type);
				if (component28 != null) component28.Type = GargantuarType.Injured;
				zombieBase = component28;
				updateLine = noWaterGrid6;
			}
			break;
		}
		case ZombieType.CatapultZombie:
		{
			int noWaterGrid5 = MapManager.Instance.GetNoWaterGrid(mapPos, moveOnIce: true);
			if (noWaterGrid5 != -1 || !needSpawnLimit)
			{
				CatapultZombie component25 = GetPooledComponent<CatapultZombie>(GameManager.Instance.GameConf.CatapultZombie, Type);
				if (component25 != null) component25.Type = CatapultZombieType.Normal;
				zombieBase = component25;
				updateLine = noWaterGrid5;
			}
			break;
		}
		case ZombieType.RockCatapultZombie:
		{
			int noWaterGrid4 = MapManager.Instance.GetNoWaterGrid(mapPos, moveOnIce: true);
			if (noWaterGrid4 != -1 || !needSpawnLimit)
			{
				CatapultZombie component23 = GetPooledComponent<CatapultZombie>(GameManager.Instance.GameConf.CatapultZombie, Type);
				if (component23 != null) component23.Type = CatapultZombieType.Rockpult;
				zombieBase = component23;
				updateLine = noWaterGrid4;
			}
			break;
		}
		case ZombieType.RoadrollerZombie:
			if (updateLine > 0 || !needSpawnLimit)
			{
				zombieBase = GetPooledComponent<RoadrollerZombie>(GameManager.Instance.GameConf.RoadrollerZombie, Type);
			}
			break;
		case ZombieType.DoorAndBucket:
		{
			Zombie component20 = GetPooledComponent<Zombie>(GameManager.Instance.GameConf.Zombie, Type);
			if (component20 != null) component20.Type = NormalZombieType.DoorAndBucket;
			zombieBase = component20;
			break;
		}
		case ZombieType.BlackFootball:
		{
			FootballZombie component19 = GetPooledComponent<FootballZombie>(GameManager.Instance.GameConf.Zombie_BlackFootball, Type);
			if (component19 != null) component19.Type = FootballZombieType.Black;
			zombieBase = component19;
			break;
		}
		case ZombieType.Gargantuar:
		{
			Gargantuar component18 = GetPooledComponent<Gargantuar>(GameManager.Instance.GameConf.Gargantuar, Type);
			if (component18 != null) component18.Type = GargantuarType.Normal;
			zombieBase = component18;
			break;
		}
		case ZombieType.GargantuarRedeye:
		{
			int noWaterGrid3 = MapManager.Instance.GetNoWaterGrid(mapPos, moveOnIce: true);
			if (noWaterGrid3 != -1 || !needSpawnLimit)
			{
				Gargantuar component17 = GetPooledComponent<Gargantuar>(GameManager.Instance.GameConf.Gargantuar, Type);
				if (component17 != null) component17.Type = GargantuarType.Redeye;
				zombieBase = component17;
				updateLine = noWaterGrid3;
			}
			break;
		}
		case ZombieType.GargantuarHelmet:
		{
			int noWaterGrid2 = MapManager.Instance.GetNoWaterGrid(mapPos, moveOnIce: true);
			if (noWaterGrid2 != -1 || !needSpawnLimit)
			{
				Gargantuar component15 = GetPooledComponent<Gargantuar>(GameManager.Instance.GameConf.Gargantuar, Type);
				if (component15 != null) component15.Type = GargantuarType.Helmet;
				zombieBase = component15;
				updateLine = noWaterGrid2;
			}
			break;
		}
		case ZombieType.GargantuarHelmetRedeye:
		{
			int noWaterGrid = MapManager.Instance.GetNoWaterGrid(mapPos, moveOnIce: true);
			if (noWaterGrid != -1 || !needSpawnLimit)
			{
				Gargantuar component12 = GetPooledComponent<Gargantuar>(GameManager.Instance.GameConf.Gargantuar, Type);
				if (component12 != null) component12.Type = GargantuarType.RedeyeAndHelmet;
				zombieBase = component12;
				updateLine = noWaterGrid;
			}
			break;
		}
		case ZombieType.SwampNormal:
		{
			SwampZombie component11 = GetPooledComponent<SwampZombie>(GameManager.Instance.GameConf.SwampZombie, Type);
			if (component11 != null) component11.Type = SwampZombieType.Normal;
			zombieBase = component11;
			break;
		}
		case ZombieType.FlagSwampZombie:
		{
			SwampZombie component10 = GetPooledComponent<SwampZombie>(GameManager.Instance.GameConf.SwampZombie, Type);
			if (component10 != null) component10.Type = SwampZombieType.Flag;
			zombieBase = component10;
			break;
		}
		        case ZombieType.FlagStoolZombie:
        {
            SwampZombie componentFlagStool = GetPooledComponent<SwampZombie>(GameManager.Instance.GameConf.SwampZombie, Type);
            if (componentFlagStool != null) componentFlagStool.Type = SwampZombieType.FlagStool;
            zombieBase = componentFlagStool;
            break;
        }
        case ZombieType.FlagBucketSwampZombie:
        {
            SwampZombie componentFlagBucket = GetPooledComponent<SwampZombie>(GameManager.Instance.GameConf.SwampZombie, Type);
            if (componentFlagBucket != null) componentFlagBucket.Type = SwampZombieType.FlagBucket;
            zombieBase = componentFlagBucket;
            break;
        }
case ZombieType.StoolZombie:
		{
			SwampZombie component9 = GetPooledComponent<SwampZombie>(GameManager.Instance.GameConf.SwampZombie, Type);
			if (component9 != null) component9.Type = SwampZombieType.Stool;
			zombieBase = component9;
			break;
		}
		case ZombieType.SwampBucket:
		{
			SwampZombie component8 = GetPooledComponent<SwampZombie>(GameManager.Instance.GameConf.SwampZombie, Type);
			if (component8 != null) component8.Type = SwampZombieType.Bucket;
			zombieBase = component8;
			break;
		}
		case ZombieType.SwampDoor:
		{
			SwampZombie component7 = GetPooledComponent<SwampZombie>(GameManager.Instance.GameConf.SwampZombie, Type);
			if (component7 != null) component7.Type = SwampZombieType.Door;
			zombieBase = component7;
			break;
		}
		case ZombieType.SwampDoorAndStool:
		{
			SwampZombie component6 = GetPooledComponent<SwampZombie>(GameManager.Instance.GameConf.SwampZombie, Type);
			if (component6 != null) component6.Type = SwampZombieType.DoorAndStool;
			zombieBase = component6;
			break;
		}
		case ZombieType.SwampDoorAndBucket:
		{
			SwampZombie component5 = GetPooledComponent<SwampZombie>(GameManager.Instance.GameConf.SwampZombie, Type);
			if (component5 != null) component5.Type = SwampZombieType.DoorAndBucket;
			zombieBase = component5;
			break;
		}
		case ZombieType.Ghost:
			zombieBase = GetPooledComponent<Ghost>(GameManager.Instance.GameConf.GhostZombie, Type);
			break;
		case ZombieType.Crocodile:
			zombieBase = GetPooledComponent<Crocodile>(GameManager.Instance.GameConf.Crocodile, Type);
			break;
		case ZombieType.StarveZombie:
			zombieBase = GetPooledComponent<StarveZombie>(GameManager.Instance.GameConf.StarveZombie, Type);
			break;
		case ZombieType.SlimeZombie:
			zombieBase = GetPooledComponent<SlimeZombie>(GameManager.Instance.GameConf.SlimeZombie, Type);
			break;
		case ZombieType.SwampGargantuar:
		{
			SwampGargantuar component4 = GetPooledComponent<SwampGargantuar>(GameManager.Instance.GameConf.SwampGargantuar, Type);
			if (component4 != null) component4.Type = SwampGargantuarType.Normal;
			zombieBase = component4;
			break;
		}
		case ZombieType.SwampGargantuarNoCro:
		{
			SwampGargantuar component3 = GetPooledComponent<SwampGargantuar>(GameManager.Instance.GameConf.SwampGargantuar, Type);
			if (component3 != null) component3.Type = SwampGargantuarType.NoCrocodile;
			zombieBase = component3;
			break;
		}
		case ZombieType.SwampGargantuarBlueEye:
		{
			SwampGargantuar component2 = GetPooledComponent<SwampGargantuar>(GameManager.Instance.GameConf.SwampGargantuar, Type);
			if (component2 != null) component2.Type = SwampGargantuarType.Blueeye;
			zombieBase = component2;
			break;
		}
		case ZombieType.SwampGargantuarBlueEyeNoCro:
		{
			SwampGargantuar component = GetPooledComponent<SwampGargantuar>(GameManager.Instance.GameConf.SwampGargantuar, Type);
			if (component != null)
				component.Type = SwampGargantuarType.BlueeyeNoCrocodile;
			zombieBase = component;
			break;
		}
		case ZombieType.PeaShooterZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.PeaShooterZombie, Type);
			break;
		case ZombieType.SnowpeaShooterZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.SnowpeaShooterZombie, Type);
			break;
		case ZombieType.TorchwoodZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.TorchwoodZombie, Type);
			break;
		case ZombieType.HyponShroomZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.HyponShroomZombie, Type);
			break;
		case ZombieType.WallNutZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.WallnutZombie, Type);
			break;
		case ZombieType.TallNutZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.TallnutZombie, Type);
			break;
		case ZombieType.RepeaterZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.RepeaterZombie, Type);
			break;
		case ZombieType.GatlingZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.GatlingZombie, Type);
			break;
		case ZombieType.JalapenoZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.JalapenoZombie, Type);
			break;
		case ZombieType.IceShroomZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.IceShroomZombie, Type);
			break;
		case ZombieType.DoomShroomZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.DoomShroomZombie, Type);
			break;
		case ZombieType.SnowRepeaterZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.SnowRepeaterZombie, Type);
			break;
		case ZombieType.FumeShroomZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.FumeShroomZombie, Type);
			break;
		case ZombieType.GloomShroomZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.GloomShroomZombie, Type);
			break;
		case ZombieType.StarfruitZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.StarfruitZombie, Type);
			break;
		case ZombieType.SunflowerZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.SunflowerZombie, Type);
			break;
		case ZombieType.SquashZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.SquashZombie, Type);
			break;
		case ZombieType.UmbrellaZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.UmbrallaZombie, Type);
			break;
		case ZombieType.MelonpultZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.WaterMelonZombie, Type);
			break;
		case ZombieType.WinterMelonZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.WinterMelonZombie, Type);
			break;
		case ZombieType.CabbagepultZombie:
			zombieBase = GetPooledComponent<PlantZombie>(GameManager.Instance.GameConf.CabbagepultZombie, Type);
			break;
		default:
			Debug.Log("无该类型僵尸:" + Type);
			break;
		}
		if (zombieBase != null)
		{
			zombieBase.SummonInit();
			zombieBase.PlacePlayer = null;
			zombieBase.zombieType = Type;
			zombieBase.transform.SetParent(base.transform);
		}
		return zombieBase;
	}

	public int GetZombieWeight(ZombieType type)
	{
		int num = -1;
		return type switch
		{
			ZombieType.NormalZombie => 1, 
			ZombieType.ConeZombie => 2, 
			ZombieType.BucketZombie => 4, 
			ZombieType.DoorZombie => 4, 
			ZombieType.DoorAndCone => 5, 
			ZombieType.DoorAndBucket => 6, 
			ZombieType.Polevaulter => 2, 
			ZombieType.PaperZombie => 2, 
			ZombieType.JacksonZombie => 5, 
			ZombieType.DancerZombie => 1, 
			ZombieType.FootballZombie => 5, 
			ZombieType.BlackFootball => 6, 
			ZombieType.Zomboni => 5, 
			ZombieType.JackboxZombie => 4, 
			ZombieType.BalloonZombie => 3, 
			ZombieType.DiggerZombie => 3, 
			ZombieType.PogoZombie => 4, 
			ZombieType.BungiZombie => 4, 
			ZombieType.HeavyBungiZombie => 6, 
			ZombieType.CatapultZombie => 5, 
			ZombieType.RockCatapultZombie => 7, 
			ZombieType.RoadrollerZombie => 10, 
			ZombieType.Gargantuar => 9, 
			ZombieType.GargantuarHelmet => 14, 
			ZombieType.GargantuarRedeye => 12, 
			ZombieType.GargantuarHelmetRedeye => 19, 
			ZombieType.GargantuarInjured => 5, 
			ZombieType.ImpZpmbie => 1, 
			ZombieType.LadderZombie => 4, 
			ZombieType.Yeti => 4, 
			ZombieType.DolphinriderZombie => 3, 
			ZombieType.SnorkleZombie => 2, 
			ZombieType.SnorkleZombieHelmet => 5, 
			ZombieType.BobsledZombie => 1, 
			ZombieType.BobsledZombieHelmet => 4, 
			ZombieType.BobsledZombieSled => 7, 
			ZombieType.BobsledZombieHelmetSled => 12, 
			ZombieType.DiscoZombie => 3, 
			ZombieType.BackupZombie => 1, 
			ZombieType.TubeZombie => 2, 
			ZombieType.TubeConeZombie => 3, 
			ZombieType.TubeBucketZombie => 5, 
			ZombieType.TubeDoorZombie => 5, 
			ZombieType.TubeDoorConeZombie => 6, 
			ZombieType.TubeDoorBucketZombie => 7, 
			ZombieType.SwampNormal => 1, 
			ZombieType.StoolZombie => 2, 
			ZombieType.SwampBucket => 4, 
			ZombieType.SwampDoor => 3, 
			ZombieType.SwampDoorAndStool => 4, 
			ZombieType.SwampDoorAndBucket => 5, 
			ZombieType.Ghost => 3, 
			ZombieType.Crocodile => 4, 
			ZombieType.StarveZombie => 5, 
			ZombieType.SlimeZombie => 4, 
			ZombieType.SwampGargantuar => 10, 
			ZombieType.SwampGargantuarNoCro => 7, 
			ZombieType.SwampGargantuarBlueEye => 15, 
			ZombieType.SwampGargantuarBlueEyeNoCro => 12, 
			ZombieType.PeaShooterZombie => 1, 
			ZombieType.SnowpeaShooterZombie => 1, 
			ZombieType.RepeaterZombie => 1, 
			ZombieType.GatlingZombie => 3, 
			ZombieType.TorchwoodZombie => 1, 
			ZombieType.WallNutZombie => 3, 
			ZombieType.TallNutZombie => 6, 
			ZombieType.HyponShroomZombie => 1, 
			ZombieType.IceShroomZombie => 3, 
			ZombieType.DoomShroomZombie => 3, 
			ZombieType.JalapenoZombie => 3, 
			ZombieType.SquashZombie => 3, 
			ZombieType.SnowRepeaterZombie => 4, 
			ZombieType.FumeShroomZombie => 1, 
			ZombieType.GloomShroomZombie => 3, 
			ZombieType.StarfruitZombie => 1, 
			ZombieType.SunflowerZombie => 1, 
			ZombieType.BloverZombie => 3, 
			ZombieType.UmbrellaZombie => 1, 
			ZombieType.CabbagepultZombie => 2, 
			ZombieType.CornpultZombie => 2, 
			ZombieType.MelonpultZombie => 3, 
			ZombieType.WinterMelonZombie => 3, 
			_ => 1, 
		};
	}

	private Grid GetPosByGridVertical(Vector3 pos, int verticalNum, float x)
	{
		return MapManager.Instance.GetGridByWorldPos(pos, verticalNum);
	}

	private void AddZombie(ZombieBase zombie)
	{
		if (zombie == null) return;
		if (!zombies.Contains(zombie))
		{
			zombies.Add(zombie);
			if (LVManager.Instance != null)
				LVManager.Instance.ZombieNumChange(zombies.Count);
		}
	}

	public void RemoveZombie(ZombieBase zombie)
	{
		if (zombie == null) return;
		if (zombie.isHypno)
		{
			hypnoZombies.Remove(zombie);
		}
		else if (zombies.Remove(zombie))
		{
			CheckAllZombieDeadForLV(zombie);
			if (LVManager.Instance != null)
				LVManager.Instance.ZombieNumChange(zombies.Count);
		}
	}

	public void ZombieHypno(ZombieBase zombie)
	{
		if (zombie == null) return;
		if (zombies.Remove(zombie))
		{
			if (!hypnoZombies.Contains(zombie))
			{
				hypnoZombies.Add(zombie);
			}
			CheckAllZombieDeadForLV(zombie);
		}
		else if (hypnoZombies.Remove(zombie) && !zombies.Contains(zombie))
		{
			zombies.Add(zombie);
		}
	}

	public ZombieBase GetLastZombieByLine(int lineNum, Vector3 pos, bool getRight = false, bool getHyp = false)
	{
		List<ZombieBase> list = ((!getHyp) ? zombies : hypnoZombies);
		MapBase currMap = MapManager.Instance.GetCurrMap(pos);
		ZombieBase result = null;
		float maxSqrDistance = 0f;
		for (int i = 0; i < list.Count; i++)
		{
 			if (list[i] == null) continue;
			Vector3 zombieWorldPosition = list[i].transform.position;
			MapBase currMap2 = MapManager.Instance.GetCurrMap(zombieWorldPosition);
			if (currMap != currMap2)
			{
				continue;
			}
			float sqrDistance = ((Vector2)pos - (Vector2)zombieWorldPosition).sqrMagnitude;
			if (getRight)
			{
				if (list[i].ContainLine(lineNum) && list[i].collider2d.enabled && list[i].transform.position.x >= pos.x && sqrDistance >= maxSqrDistance && list[i].Hp > 0)
				{
					maxSqrDistance = sqrDistance;
					result = list[i];
				}
			}
			else if (list[i].ContainLine(lineNum) && list[i].collider2d.enabled && list[i].transform.position.x <= pos.x && sqrDistance >= maxSqrDistance && list[i].Hp > 0)
			{
				maxSqrDistance = sqrDistance;
				result = list[i];
			}
		}
		return result;
	}

	public ZombieBase GetZombieByLineMinDistance(int lineNum, Vector3 pos, bool getLeft, bool getHyp, bool needCapsule = true)
	{
		List<ZombieBase> list = ((!getHyp) ? zombies : hypnoZombies);
		MapBase currMap = MapManager.Instance.GetCurrMap(pos);
		ZombieBase result = null;
		float minSqrDistance = 10000f * 10000f;
		for (int i = 0; i < list.Count; i++)
		{
 			if (list[i] == null) continue;
			Vector3 zombieWorldPosition = list[i].transform.position;
			MapBase currMap2 = MapManager.Instance.GetCurrMap(zombieWorldPosition);
			if (currMap != currMap2 || (needCapsule && !list[i].collider2d.enabled))
			{
				continue;
			}
			float sqrDistance = ((Vector2)pos - (Vector2)zombieWorldPosition).sqrMagnitude;
			if (getLeft)
			{
				if (list[i].transform.position.x > pos.x)
				{
					continue;
				}
			}
			else if (list[i].transform.position.x < pos.x)
			{
				continue;
			}
			if (list[i].ContainLine(lineNum) && sqrDistance < minSqrDistance && list[i].Hp > 0)
			{
				minSqrDistance = sqrDistance;
				result = list[i];
			}
		}
		return result;
	}

	public ZombieBase GetZombieByLineMinDisCanNoCollGet(int lineNum, Vector3 pos, bool getLeft, bool getHyp)
	{
		List<ZombieBase> list = ((!getHyp) ? zombies : hypnoZombies);
		MapBase currMap = MapManager.Instance.GetCurrMap(pos);
		ZombieBase result = null;
		float minSqrDistance = 10000f * 10000f;
		for (int i = 0; i < list.Count; i++)
		{
 			if (list[i] == null) continue;
			Vector3 zombieWorldPosition = list[i].transform.position;
			MapBase currMap2 = MapManager.Instance.GetCurrMap(zombieWorldPosition);
			if (currMap != currMap2 || (!list[i].CanNoCollGet && !list[i].collider2d.enabled))
			{
				continue;
			}
			float sqrDistance = ((Vector2)pos - (Vector2)zombieWorldPosition).sqrMagnitude;
			if (getLeft)
			{
				if (list[i].transform.position.x > pos.x)
				{
					continue;
				}
			}
			else if (list[i].transform.position.x < pos.x)
			{
				continue;
			}
			if (list[i].ContainLine(lineNum) && sqrDistance < minSqrDistance && list[i].Hp > 0)
			{
				minSqrDistance = sqrDistance;
				result = list[i];
			}
		}
		return result;
	}

	public ZombieBase GetZombieByLineMinDisNoDir(int lineNum, Vector3 pos, bool getHyp, bool needCapsule = true)
	{
		List<ZombieBase> list = ((!getHyp) ? zombies : hypnoZombies);
		MapBase currMap = MapManager.Instance.GetCurrMap(pos);
		ZombieBase result = null;
		float minSqrDistance = 10000f * 10000f;
		for (int i = 0; i < list.Count; i++)
		{
			ZombieBase zombie = list[i];
			if (zombie == null)
				continue;

			Vector3 zombieWorldPosition = zombie.transform.position;
			MapBase currMap2 = MapManager.Instance.GetCurrMap(zombieWorldPosition);
			if (currMap == currMap2 &&
				(!needCapsule || zombie.collider2d.enabled) &&
				zombie.ContainLine(lineNum) &&
				zombie.Hp > 0)
			{
				float sqrDistance =
					((Vector2)pos - (Vector2)zombieWorldPosition).sqrMagnitude;
				if (sqrDistance < minSqrDistance)
				{
					minSqrDistance = sqrDistance;
					result = zombie;
				}
			}
		}
		return result;
	}

	public List<ZombieBase> GetZombiesByLine(int lineNum, Vector3 pos, bool getLeft, bool getHyp, bool needCapsule = true)
	{
		List<ZombieBase> list = ((!getHyp) ? zombies : hypnoZombies);
		MapBase currMap = MapManager.Instance.GetCurrMap(pos);
		List<ZombieBase> list2 = new List<ZombieBase>();
		for (int i = 0; i < list.Count; i++)
		{
 			if (list[i] == null) continue;
			MapBase currMap2 = MapManager.Instance.GetCurrMap(list[i].transform.position);
			if (currMap != currMap2 || (needCapsule && !list[i].collider2d.enabled))
			{
				continue;
			}
			if (getLeft)
			{
				if (list[i].transform.position.x > pos.x)
				{
					continue;
				}
			}
			else if (list[i].transform.position.x < pos.x)
			{
				continue;
			}
			if (list[i].ContainLine(lineNum) && list[i].Hp > 0)
			{
				list2.Add(list[i]);
			}
		}
		return list2;
	}

	public List<ZombieBase> GetZombiesByLine(int lineNum, Vector2 targetPos, float dis, bool needCapsule)
	{
		MapBase currMap = MapManager.Instance.GetCurrMap(targetPos);
		List<ZombieBase> list = new List<ZombieBase>();
		for (int i = 0; i < zombies.Count; i++)
		{
			if (zombies[i] == null) continue;
			if (!needCapsule || zombies[i].collider2d.enabled)
			{
				MapBase currMap2 = MapManager.Instance.GetCurrMap(zombies[i].transform.position);
				if (currMap == currMap2 && zombies[i].ContainLine(lineNum) && Mathf.Abs(targetPos.x - zombies[i].transform.position.x) < dis)
				{
					list.Add(zombies[i]);
				}
			}
		}
		for (int j = 0; j < hypnoZombies.Count; j++)
		{
			if (hypnoZombies[j] == null) continue;
			if (!needCapsule || hypnoZombies[j].collider2d.enabled)
			{
				MapBase currMap3 = MapManager.Instance.GetCurrMap(hypnoZombies[j].transform.position);
				if (currMap == currMap3 && hypnoZombies[j].ContainLine(lineNum) && Mathf.Abs(targetPos.x - hypnoZombies[j].transform.position.x) < dis)
				{
					list.Add(hypnoZombies[j]);
				}
			}
		}
		return list;
	}

	public List<ZombieBase> GetZombiesByLine(int lineNum, Vector2 targetPos, float dis, bool getHyp, bool needCapsule)
	{
		List<ZombieBase> list = ((!getHyp) ? zombies : hypnoZombies);
		MapBase currMap = MapManager.Instance.GetCurrMap(targetPos);
		List<ZombieBase> list2 = new List<ZombieBase>();
		for (int i = 0; i < list.Count; i++)
		{
 			if (list[i] == null) continue;
			if (!needCapsule || list[i].collider2d.enabled)
			{
				MapBase currMap2 = MapManager.Instance.GetCurrMap(list[i].transform.position);
				if (currMap == currMap2 && list[i].ContainLine(lineNum) && Mathf.Abs(targetPos.x - list[i].transform.position.x) < dis)
				{
					list2.Add(list[i]);
				}
			}
		}
		return list2;
	}

	public List<ZombieBase> GetZombies(Vector2 targetPos, float dis, bool getHyp, bool needCapsule)
	{
		List<ZombieBase> list = ((!getHyp) ? zombies : hypnoZombies);
		MapBase currMap = MapManager.Instance.GetCurrMap(targetPos);
		List<ZombieBase> list2 = new List<ZombieBase>();
		if (dis <= 0f)
			return list2;
		float maxSqrDistance = dis * dis;
		for (int i = 0; i < list.Count; i++)
		{
 			if (list[i] == null) continue;
			if (!needCapsule || list[i].collider2d.enabled)
			{
				Vector3 zombieWorldPosition = list[i].transform.position;
				MapBase currMap2 = MapManager.Instance.GetCurrMap(zombieWorldPosition);
				float sqrDistance = ((Vector2)targetPos - (Vector2)zombieWorldPosition).sqrMagnitude;
				if (currMap == currMap2 && sqrDistance < maxSqrDistance)
				{
					list2.Add(list[i]);
				}
			}
		}
		return list2;
	}

	public List<ZombieBase> GetAllZombies()
	{
		zombies.RemoveAll(zombie => zombie == null);
		return zombies;
	}

	public List<ZombieBase> GetAllHypZombies()
	{
		hypnoZombies.RemoveAll(zombie => zombie == null);
		return hypnoZombies;
	}

	public List<ZombieBase> GetAllZombies(Vector2 pos, bool getHyp, bool needCapsule = false)
	{
		List<ZombieBase> list = ((!getHyp) ? zombies : hypnoZombies);
		List<ZombieBase> list2 = new List<ZombieBase>();
		MapBase currMap = MapManager.Instance.GetCurrMap(pos);
		for (int i = 0; i < list.Count; i++)
		{
 			if (list[i] == null) continue;
			if ((!needCapsule || list[i].collider2d.enabled) && MapManager.Instance.GetCurrMap(list[i].transform.position) == currMap && list[i].Hp > 0)
			{
				list2.Add(list[i]);
			}
		}
		return list2;
	}

	public void ZombieStartIdel()
	{
		if (zombies.Count != 0)
		{
			for (int i = 0; i < zombies.Count; i++)
			{
				if (zombies[i] != null) zombies[i].StartIdel();
			}
		}
	}

	private void CheckAllZombieDeadForLV(ZombieBase zombie)
	{
		if (GameManager.Instance == null || GameManager.Instance.isClient ||
		    LVManager.Instance == null || !LVManager.Instance.InGame || LV.Instance == null)
			return;
		if (LV.Instance.CurrLVType == LVType.IZombie && zombies.Count == 0 &&
		    LvItemManager.Instance != null && LvItemManager.Instance.GetIZbrainNum() > 0 &&
		    SeedBank.Instance != null && SeedBank.Instance.AllNoSunPlace())
		{
			LVManager.Instance.GameOver2();
		}
		LVManager.Instance.OnZombieDeadEvent();
		if (zombies.Count == 0)
		{
			if (AllZombieDeadAction != null)
			{
				AllZombieDeadAction();
			}
			if (LVManager.Instance.LvSpawnisOver)
			{
				LVManager.Instance.SettleLv(zombie.transform.position);
			}
			if (LV.Instance.CurrLVType == LVType.VaseBreaker &&
			    LvItemManager.Instance != null && LvItemManager.Instance.GetVaseNum() == 0)
			{
				LVManager.Instance.SettleLv(zombie.transform.position);
			}
		}
		if (MapManager.Instance != null && MapManager.Instance.mapList != null)
		{
			for (int i = 0; i < MapManager.Instance.mapList.Count; i++)
			{
				if (MapManager.Instance.mapList[i] != null)
					MapManager.Instance.mapList[i].ZombieDeadEvent(zombie);
			}
		}
	}

	public void AddAllZombieDeadAction(UnityAction action)
	{
		AllZombieDeadAction = (UnityAction)Delegate.Combine(AllZombieDeadAction, action);
	}

	public void RemoveAllZombieDeadAction(UnityAction action)
	{
		AllZombieDeadAction = (UnityAction)Delegate.Remove(AllZombieDeadAction, action);
	}

	private void Yell()
	{
	}

	private IEnumerator DoYell()
	{
		while (true)
		{
			if (zombies.Count > 0 && UnityEngine.Random.Range(0, 10) > 8)
			{
				AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.ZombieYell, base.transform.position, isAll: true);
			}
			yield return new WaitForSeconds(5f);
		}
	}

	public string GetZombieName(ZombieType zombieType)
	{
		string result = "???";
		switch (zombieType)
		{
		case ZombieType.NormalZombie:
			result = "普通僵尸";
			break;
		case ZombieType.ConeZombie:
			result = "路障僵尸";
			break;
		case ZombieType.BucketZombie:
			result = "铁桶僵尸";
			break;
		case ZombieType.DoorZombie:
			result = "铁门僵尸";
			break;
		case ZombieType.DoorAndCone:
			result = "铁门路障僵尸";
			break;
		case ZombieType.DoorAndBucket:
			result = "铁门铁桶僵尸";
			break;
		case ZombieType.Polevaulter:
			result = "撑杆僵尸";
			break;
		case ZombieType.PaperZombie:
			result = "读报僵尸";
			break;
		case ZombieType.FootballZombie:
			result = "橄榄球僵尸";
			break;
		case ZombieType.BlackFootball:
			result = "黑橄榄球僵尸";
			break;
		case ZombieType.Zomboni:
			result = "冰车僵尸";
			break;
		case ZombieType.JackboxZombie:
			result = "小丑僵尸";
			break;
		case ZombieType.BalloonZombie:
			result = "气球僵尸";
			break;
		case ZombieType.DiggerZombie:
			result = "矿工僵尸";
			break;
		case ZombieType.PogoZombie:
			result = "跳跳僵尸";
			break;
		case ZombieType.BungiZombie:
			result = "蹦极僵尸";
			break;
		case ZombieType.CatapultZombie:
			result = "投篮车僵尸";
			break;
		case ZombieType.Gargantuar:
			result = "巨人僵尸";
			break;
		case ZombieType.GargantuarHelmet:
			result = "头盔巨人僵尸";
			break;
		case ZombieType.GargantuarRedeye:
			result = "红眼巨人僵尸";
			break;
		case ZombieType.GargantuarHelmetRedeye:
			result = "头盔红眼巨人僵尸";
			break;
		case ZombieType.GargantuarInjured:
			result = "战损巨人僵尸";
			break;
		case ZombieType.ImpZpmbie:
			result = "小鬼僵尸";
			break;
		case ZombieType.LadderZombie:
			result = "梯子僵尸";
			break;
		case ZombieType.Yeti:
			result = "雪人僵尸";
			break;
		case ZombieType.SwampNormal:
			result = "沼泽普通僵尸";
			break;
		case ZombieType.StoolZombie:
			result = "凳子僵尸";
			break;
		case ZombieType.SwampBucket:
			result = "沼泽铁桶僵尸";
			break;
		case ZombieType.SwampDoor:
			result = "木门僵尸";
			break;
		case ZombieType.SwampDoorAndStool:
			result = "木门凳子僵尸";
			break;
		case ZombieType.SwampDoorAndBucket:
			result = "木门铁桶僵尸";
			break;
		case ZombieType.Ghost:
			result = "幽灵僵尸";
			break;
		case ZombieType.PvPTarget:
			result = "对战标靶";
			break;
		case ZombieType.FlagZombie:
			result = "旗帜僵尸";
			break;
		case ZombieType.FlagConeZombie:
			result = "旗帜路障僵尸";
			break;
		case ZombieType.FlagBucketZombie:
			result = "旗帜铁桶僵尸";
			break;
		case ZombieType.FlagSwampZombie:
			result = "沼泽旗帜僵尸";
			break;
		case ZombieType.FlagStoolZombie:
			result = "旗帜木凳僵尸";
			break;
		case ZombieType.FlagBucketSwampZombie:
			result = "旗帜铁桶僵尸";
			break;
		case ZombieType.Crocodile:
			result = "僵尸鳄鱼";
			break;
		case ZombieType.SwampGargantuar:
			result = "沼泽巨人僵尸";
			break;
		case ZombieType.SwampGargantuarNoCro:
			result = "沼泽巨人僵尸";
			break;
		case ZombieType.SwampGargantuarBlueEye:
			result = "蓝眼沼泽巨人僵尸";
			break;
		case ZombieType.SwampGargantuarBlueEyeNoCro:
			result = "蓝眼沼泽巨人僵尸";
			break;
		case ZombieType.JacksonZombie:
			result = "舞王僵尸";
			break;
		case ZombieType.DancerZombie:
			result = "伴舞僵尸";
			break;
		case ZombieType.DiscoZombie:
			result = "迪斯科僵尸";
			break;
		case ZombieType.BackupZombie:
			result = "舞伴僵尸";
			break;
		case ZombieType.SnorkleZombie:
			result = "潜水僵尸";
			break;
		case ZombieType.SnorkleZombieHelmet:
			result = "头盔潜水僵尸";
			break;
		case ZombieType.DolphinriderZombie:
			result = "海豚僵尸";
			break;
		case ZombieType.IZombieBrain:
			result = "我是僵尸大脑";
			break;
		case ZombieType.BobsledZombie:
			result = "雪橇车僵尸";
			break;
		case ZombieType.BobsledZombieHelmet:
			result = "头盔雪橇车僵尸";
			break;
		case ZombieType.BobsledZombieSled:
			result = "雪橇车僵尸";
			break;
		case ZombieType.BobsledZombieHelmetSled:
			result = "头盔雪橇车僵尸";
			break;
		case ZombieType.TubeZombie:
			result = "鸭子泳圈僵尸";
			break;
		case ZombieType.TubeConeZombie:
			result = "泳圈路障僵尸";
			break;
		case ZombieType.TubeBucketZombie:
			result = "泳圈铁桶僵尸";
			break;
		case ZombieType.TubeDoorZombie:
			result = "泳圈铁门僵尸";
			break;
		case ZombieType.TubeDoorConeZombie:
			result = "泳圈铁门路障僵尸";
			break;
		case ZombieType.TubeDoorBucketZombie:
			result = "泳圈铁门铁桶僵尸";
			break;
		case ZombieType.PeaShooterZombie:
			result = "豌豆射手僵尸";
			break;
		case ZombieType.SnowpeaShooterZombie:
			result = "寒冰射手僵尸";
			break;
		case ZombieType.RepeaterZombie:
			result = "双发射手僵尸";
			break;
		case ZombieType.GatlingZombie:
			result = "机枪射手僵尸";
			break;
		case ZombieType.TorchwoodZombie:
			result = "火炬树桩僵尸";
			break;
		case ZombieType.WallNutZombie:
			result = "坚果墙僵尸";
			break;
		case ZombieType.TallNutZombie:
			result = "高坚果僵尸";
			break;
		case ZombieType.HyponShroomZombie:
			result = "魅惑菇僵尸";
			break;
		case ZombieType.IceShroomZombie:
			result = "寒冰菇僵尸";
			break;
		case ZombieType.DoomShroomZombie:
			result = "毁灭菇僵尸";
			break;
		case ZombieType.JalapenoZombie:
			result = "火爆辣椒僵尸";
			break;
		case ZombieType.SquashZombie:
			result = "窝瓜僵尸";
			break;
		case ZombieType.SnowRepeaterZombie:
			result = "极冻射手僵尸";
			break;
		case ZombieType.FumeShroomZombie:
			result = "大喷菇僵尸";
			break;
		case ZombieType.GloomShroomZombie:
			result = "忧郁菇僵尸";
			break;
		case ZombieType.StarfruitZombie:
			result = "杨桃僵尸";
			break;
		case ZombieType.SunflowerZombie:
			result = "向日葵僵尸";
			break;
		case ZombieType.BloverZombie:
			result = "三叶草僵尸";
			break;
		case ZombieType.UmbrellaZombie:
			result = "保护伞僵尸";
			break;
		case ZombieType.CabbagepultZombie:
			result = "卷心菜投手僵尸";
			break;
		case ZombieType.CornpultZombie:
			result = "玉米投手僵尸";
			break;
		case ZombieType.MelonpultZombie:
			result = "西瓜投手僵尸";
			break;
		case ZombieType.WinterMelonZombie:
			result = "冰瓜投手僵尸";
			break;
		case ZombieType.RoadrollerZombie:
			result = "压路机僵尸";
			break;
		case ZombieType.StarveZombie:
			result = "饿殍僵尸";
			break;
		case ZombieType.RockCatapultZombie:
			result = "投石车僵尸";
			break;
		case ZombieType.HeavyBungiZombie:
			result = "重型蹦极僵尸";
			break;
		case ZombieType.SlimeZombie:
			result = "史莱姆僵尸";
			break;
		}
		return result;
	}
}
