using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public class LvItemManager : MonoBehaviour
{
	public static LvItemManager Instance;

	private int IZBrainNum;

	public List<Vase> AllVase = new List<Vase>();

	private List<IZombieBrain> IZbrains = new List<IZombieBrain>();

	private float MeltZSort;

	private bool vaseAlwaysLight;

	[System.NonSerialized] private ISeedBankVaseContext seedBankVaseContext;

	public void BindSeedBankVaseContext(ISeedBankVaseContext context)
	{
		seedBankVaseContext = context;
		if (AllVase == null)
			return;

		for (int i = 0; i < AllVase.Count; i++)
		{
			if (AllVase[i] != null)
				AllVase[i].BindSeedBankContext(context);
		}
	}

	public void UnbindSeedBankVaseContext(ISeedBankVaseContext context)
	{
		if (ReferenceEquals(seedBankVaseContext, context))
		{
			seedBankVaseContext = null;
			if (AllVase == null)
				return;

			for (int i = 0; i < AllVase.Count; i++)
			{
				if (AllVase[i] != null)
					AllVase[i].UnbindSeedBankContext(context);
			}
		}
	}

	public bool VaseAlwaysLight
	{
		get
		{
			return vaseAlwaysLight;
		}
		set
		{
			vaseAlwaysLight = value;
			if (AllVase != null)
			{
				for (int i = 0; i < AllVase.Count; i++)
				{
					if (AllVase[i] != null) AllVase[i].CheckLight();
				}
			}
			if (GameManager.Instance != null && GameManager.Instance.isServer &&
			    OnlineNetworkServer.Instance != null)
			{
				OnlineNetworkServer.Instance.SendCommandBag();
			}
		}
	}

	private void Awake()
	{
		Instance = this;
		BindSeedBankVaseContext(SeedBankVaseContextRegistry.Current);
	}

	private void OnDestroy()
	{
		UnbindSeedBankVaseContext(seedBankVaseContext);
		if (Instance == this)
			Instance = null;
	}

	private float GetMeltZ()
	{
		MeltZSort += 0.01f;
		if (MeltZSort > 1f)
		{
			MeltZSort = 0f;
		}
		return 0f - MeltZSort;
	}

	public void LvReset()
	{
		MeltZSort = 0f;
		IZBrainNum = 0;

		if (AllVase != null)
		{
			List<Vase> vases = new List<Vase>(AllVase);
			AllVase.Clear();
			for (int i = 0; i < vases.Count; i++)
			{
				if (vases[i] != null)
					Object.Destroy(vases[i].gameObject);
			}
		}

		if (IZbrains != null)
			IZbrains.Clear();

		if (FlagMeter.Instance != null)
			FlagMeter.Instance.IZUpdate(0, 0);
	}

	public int GetVaseNum()
	{
		if (AllVase == null) return 0;
		AllVase.RemoveAll(vase => vase == null);
		return AllVase.Count;
	}

	public int GetIZbrainNum()
	{
		if (IZbrains == null) return 0;
		IZbrains.RemoveAll(brain => brain == null);
		return IZbrains.Count;
	}

	public void InitIZBrains(List<IZombieBrain> brains)
	{
		IZbrains = brains ?? new List<IZombieBrain>();
		IZbrains.RemoveAll(brain => brain == null);
		IZBrainNum = IZbrains.Count;
		if (FlagMeter.Instance != null)
			FlagMeter.Instance.IZUpdate(0, IZBrainNum);
	}

	public void IZBrainDead(IZombieBrain brain)
	{
		if (brain != null && IZbrains != null && IZbrains.Remove(brain))
		{
			if (FlagMeter.Instance != null)
				FlagMeter.Instance.IZUpdate(IZBrainNum - IZbrains.Count, IZBrainNum);
			if (IZbrains.Count == 0 && LVManager.Instance != null)
				LVManager.Instance.SettleLv(brain.transform.position);
		}
	}

	public Vase CreateVase(Grid grid, VaseType type)
	{
		if (grid == null || GameManager.Instance == null ||
		    GameManager.Instance.GameConf == null || GameManager.Instance.GameConf.Vase == null ||
		    PoolManager.Instance == null)
			return null;

		GameObject vaseObject = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.Vase, transform);
		Vase component = vaseObject != null ? vaseObject.GetComponent<Vase>() : null;
		if (component == null)
		{
			if (vaseObject != null) Object.Destroy(vaseObject);
			Debug.LogError("[LvItemManager] Vase prefab is missing the Vase component.");
			return null;
		}

		component.CreateInit(grid, type, seedBankVaseContext);
		component.transform.SetParent(transform);
		if (AllVase == null) AllVase = new List<Vase>();
		AllVase.Add(component);
		if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
		{
			component.OnlineId = OnlineNetworkServer.Instance.ItemId;
			VaseSpawn vaseSpawn = new VaseSpawn
			{
				OnlineId = component.OnlineId,
				vaseType = type,
				GridPos = grid.Position
			};
			OnlineNetworkServer.Instance.SpawnVase(vaseSpawn);
		}
		return component;
	}

	public void ClientCreateVase(VaseSpawn vaseSpawn)
	{
		if (vaseSpawn == null || MapManager.Instance == null) return;
		Grid grid = MapManager.Instance.GetGridByWorldPos(vaseSpawn.GridPos);
		Vase vase = CreateVase(grid, vaseSpawn.vaseType);
		if (vase != null) vase.OnlineId = vaseSpawn.OnlineId;
	}

	public void SynVase(SynItem syn)
	{
		if (syn == null || AllVase == null) return;
		for (int i = 0; i < AllVase.Count; i++)
		{
			if (AllVase[i] != null && AllVase[i].OnlineId == syn.OnlineId)
			{
				AllVase[i].OnlineSyn(syn);
				break;
			}
		}
	}

	public void DestoryVase(Vase vase)
	{
		if (vase == null) return;
		bool removed = AllVase != null && AllVase.Remove(vase);
		if (removed && AllVase.Count == 0 &&
		    ZombieManager.Instance != null && ZombieManager.Instance.GetZombieNum() == 0 &&
		    LV.Instance != null && LV.Instance.CurrLVType == LVType.VaseBreaker &&
		    LVManager.Instance != null)
		{
			LVManager.Instance.SettleLv(vase.transform.position);
		}
		Object.Destroy(vase.gameObject);
	}

	public void SpawnMelt(int line, Vector3 pos)
	{
		if (GameManager.Instance != null && GameManager.Instance.GameConf != null &&
		    PoolManager.Instance != null && GameManager.Instance.GameConf.Melt != null &&
		    !GameManager.Instance.isClient)
		{
			int type = Random.Range(1, 3);
			Vector3 vector = pos + new Vector3(Random.Range(-0.5f, 0.5f), 0f, GetMeltZ());
			GameObject meltObject = PoolManager.Instance.GetRuntimeObj(GameManager.Instance.GameConf.Melt);
			Melt melt = meltObject != null ? meltObject.GetComponent<Melt>() : null;
			if (melt != null)
				melt.CreateInit(type, line, vector);
			else
			{
				if (meltObject != null) Object.Destroy(meltObject);
				return;
			}
			if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				MeltSpawn meltSpawn = new MeltSpawn
				{
					Type = type,
					line = line,
					Pos = vector
				};
				OnlineNetworkServer.Instance.SpawnMelt(meltSpawn);
			}
		}
	}

	public void SpawnMelt(MeltSpawn spawn)
	{
		if (spawn == null || GameManager.Instance == null || GameManager.Instance.GameConf == null ||
		    GameManager.Instance.GameConf.Melt == null || PoolManager.Instance == null) return;
		GameObject meltObject = PoolManager.Instance.GetRuntimeObj(GameManager.Instance.GameConf.Melt);
		Melt melt = meltObject != null ? meltObject.GetComponent<Melt>() : null;
		if (melt != null) melt.CreateInit(spawn.Type, spawn.line, new Vector3(spawn.Pos.x, spawn.Pos.y, GetMeltZ()));
		else if (meltObject != null) Object.Destroy(meltObject);
	}

	public void SpawnFallHail(Grid grid, float scale)
	{
		if (grid != null && GameManager.Instance != null && GameManager.Instance.GameConf != null &&
		    PoolManager.Instance != null && GameManager.Instance.GameConf.FallHail != null &&
		    !GameManager.Instance.isClient)
		{
			int type = Random.Range(0, 3);
			MapBase map = MapManager.Instance != null ? MapManager.Instance.GetNearestMap(grid.Position) : null;
			if (map == null) return;
			GameObject hailObject = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.FallHail, map.transform);
			FallHail hail = hailObject != null ? hailObject.GetComponent<FallHail>() : null;
			if (hail != null)
				hail.CreateInit(grid, scale, type);
			else
			{
				if (hailObject != null) Object.Destroy(hailObject);
				return;
			}
			if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				FallHailSpawn fallHailSpawn = new FallHailSpawn
				{
					type = type,
					scale = scale,
					pos = grid.Position
				};
				OnlineNetworkServer.Instance.SpawnFallHail(fallHailSpawn);
			}
		}
	}

	public void SpawnFallHail(FallHailSpawn spawn)
	{
		if (spawn == null || MapManager.Instance == null || GameManager.Instance == null ||
		    GameManager.Instance.GameConf == null || GameManager.Instance.GameConf.FallHail == null ||
		    PoolManager.Instance == null) return;
		Grid gridByWorldPos = MapManager.Instance.GetGridByWorldPos(spawn.pos);
		if (gridByWorldPos != null)
		{
			MapBase map = MapManager.Instance.GetNearestMap(spawn.pos);
			GameObject hailObject = map != null
				? PoolManager.Instance.GetObj(GameManager.Instance.GameConf.FallHail, map.transform)
				: null;
			FallHail hail = hailObject != null ? hailObject.GetComponent<FallHail>() : null;
			if (hail != null) hail.CreateInit(gridByWorldPos, spawn.scale, spawn.type);
			else if (hailObject != null) Object.Destroy(hailObject);
		}
	}

	public void DropCoin(Vector2 pos, bool AlwaysDrop = false, bool notDiamond = false)
	{
		if (GameManager.Instance == null || GameManager.Instance.GameConf == null)
			return;
		if (LV.Instance != null && LV.Instance.CurrLVType == LVType.PvP)
		{
			return;
		}
		int minInclusive = 1;
		if (AlwaysDrop)
		{
			minInclusive = 167;
		}
		int num = Random.Range(minInclusive, 200);
		if (num > 198)
		{
			if (!notDiamond)
			{
				InstantiateItem(GameManager.Instance.GameConf.Diamond, pos);
			}
			else
			{
				InstantiateItem(GameManager.Instance.GameConf.Silvercoin, pos);
			}
		}
		else if (num > 186)
		{
			InstantiateItem(GameManager.Instance.GameConf.Goldcoin, pos);
		}
		else if (num > 166)
		{
			InstantiateItem(GameManager.Instance.GameConf.Silvercoin, pos);
		}
	}

	public void SummonDiamond(Vector2 pos)
	{
		if (GameManager.Instance != null && GameManager.Instance.GameConf != null)
			InstantiateItem(GameManager.Instance.GameConf.Diamond, pos);
	}

	public void SummonSilverCoin(Vector2 pos)
	{
		if (GameManager.Instance != null && GameManager.Instance.GameConf != null)
			InstantiateItem(GameManager.Instance.GameConf.Silvercoin, pos);
	}

	public void SummonGoldCoin(Vector2 pos)
	{
		if (GameManager.Instance != null && GameManager.Instance.GameConf != null)
			InstantiateItem(GameManager.Instance.GameConf.Goldcoin, pos);
	}

	private void InstantiateItem(GameObject prefab, Vector2 pos)
	{
		if (prefab == null || PoolManager.Instance == null) return;
		GameObject itemObject = PoolManager.Instance.GetRuntimeObj(prefab);
		Allcoin component = itemObject != null ? itemObject.GetComponent<Allcoin>() : null;
		if (component == null)
		{
			if (itemObject != null) Object.Destroy(itemObject);
			Debug.LogError("[LvItemManager] Coin prefab is missing the Allcoin component.");
			return;
		}
		component.InitForItem(pos);
	}
}
