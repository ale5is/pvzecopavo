using System;
using System.Collections.Generic;
using UnityEngine;

public class PlantManager : MonoBehaviour
{
	public static PlantManager Instance;

	[NonSerialized] private ISeedBankPlantTransformationContext seedBankPlantTransformationContext;

	public ISeedBankPlantTransformationContext SeedBankPlantTransformationContext =>
		seedBankPlantTransformationContext;

	public List<PlantBase> plants = new List<PlantBase>();

	public bool PlantInvincible;

	public bool PlantDontSleep;

	private List<PlantType> AllType = new List<PlantType>();

	public List<WallNut> RollNuts = new List<WallNut>();

	private List<PlantType> ZombiePlantType = new List<PlantType> { PlantType.MoonTombStone };

	private void Awake()
	{
		Instance = this;
		BindExistingSeedBankPlantTransformationContext();
		InitializePlantTypes();
	}

	private void BindExistingSeedBankPlantTransformationContext()
	{
		if (SeedBank.Instance != null)
			BindSeedBankPlantTransformationContext(SeedBank.Instance);
	}

	public void BindSeedBankPlantTransformationContext(ISeedBankPlantTransformationContext context)
	{
		seedBankPlantTransformationContext = context;
	}

	public void UnbindSeedBankPlantTransformationContext(ISeedBankPlantTransformationContext context)
	{
		if (ReferenceEquals(seedBankPlantTransformationContext, context))
			seedBankPlantTransformationContext = null;
	}

	private void InitializePlantTypes()
	{
		if (AllType == null)
			AllType = new List<PlantType>();
		else
			AllType.Clear();

		foreach (PlantType value in Enum.GetValues(typeof(PlantType)))
			AllType.Add(value);

		AllType.Remove(PlantType.Nope);
		AllType.Remove(PlantType.Hepatica);
		if (ZombiePlantType != null)
		{
			for (int i = 0; i < ZombiePlantType.Count; i++)
				AllType.Remove(ZombiePlantType[i]);
		}
	}

	public void LvReset()
	{
		if (RollNuts != null) RollNuts.Clear();
		if (plants == null) plants = new List<PlantBase>();
		List<PlantBase> list = new List<PlantBase>(plants);
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] != null)
				UnityEngine.Object.Destroy(list[i].gameObject);
		}
		plants.Clear();
	}

	public void PlantDeadRemove(PlantBase plant)
	{
		if (plant == null) return;
		plants.Remove(plant);
		GameObject prefab = GetPlantByType(plant.GetPlantType());
		if (PoolManager.Instance != null && prefab != null)
			PoolManager.Instance.PushObj(prefab, plant.gameObject);
		else
			UnityEngine.Object.Destroy(plant.gameObject);
	}

	public void ResetAllSpeedRate()
	{
		for (int i = 0; i < plants.Count; i++)
		{
			if (plants[i] != null) plants[i].ResetSpeedRate();
		}
	}

	public void AllCheckWeather()
	{
		for (int i = 0; i < plants.Count; i++)
		{
			if (plants[i] != null) plants[i].WeatherChangeEvent();
		}
	}

	public void GameOverPause()
	{
		for (int i = 0; i < plants.Count; i++)
		{
			if (plants[i] != null) plants[i].GameOverFakeDeath();
		}
	}

	public PlantType GetRandomType()
	{
		if (AllType == null || AllType.Count == 0)
			InitializePlantTypes();
		if (AllType == null || AllType.Count == 0)
			return PlantType.Nope;
		return AllType[UnityEngine.Random.Range(0, AllType.Count)];
	}

	public void KillAllPlant()
	{
		List<PlantBase> list = new List<PlantBase>(plants);
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] != null)
				list[i].Dead(isFlat: false, 0f, synClient: false, deadRattle: false);
		}
		plants.Clear();
	}

	public int ClearMapPlant(MapBase map)
	{
		int num = 0;
		List<PlantBase> list = new List<PlantBase>(plants);
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] != null && MapManager.Instance != null && MapManager.Instance.GetCurrMap(list[i].transform.position) == map)
			{
				num++;
				list[i].Dead(isFlat: false, 0f, synClient: true, deadRattle: false);
			}
		}
		return num;
	}

	public PlantBase OnlineGetPlant(int onlineId)
	{
		if (plants == null) return null;
		for (int i = 0; i < plants.Count; i++)
		{
			if (plants[i] != null && plants[i].OnlineId == onlineId)
			{
				return plants[i];
			}
		}
		return null;
	}

	public bool IsZombiePlant(PlantType type)
	{
		return ZombiePlantType.Contains(type);
	}

	public PlantBase GetNewPlant(PlantType type)
	{
		if (type == PlantType.Nope || GameManager.Instance == null ||
		    GameManager.Instance.GameConf == null || PoolManager.Instance == null)
			return null;

		GameObject prefab = GetPlantByType(type);
		if (prefab == null)
		{
			Debug.LogError("[PlantManager] No prefab configured for plant type: " + type);
			return null;
		}

		GameObject plantObject = PoolManager.Instance.GetObj(prefab);
		if (plantObject == null)
			return null;

		PlantBase component = plantObject.GetComponent<PlantBase>();
		if (component == null)
		{
			Debug.LogError("[PlantManager] Plant prefab has no PlantBase component: " + prefab.name);
			UnityEngine.Object.Destroy(plantObject);
			return null;
		}

		if (type == PlantType.ExplodeNut || type == PlantType.HugeNut || type == PlantType.WallNut)
		{
			WallNut wallNut = component.GetComponent<WallNut>();
			if (wallNut == null)
			{
				Debug.LogError("[PlantManager] WallNut prefab is missing WallNut component: " + prefab.name);
				UnityEngine.Object.Destroy(plantObject);
				return null;
			}
			wallNut.SetType(type);
		}
		if (type == PlantType.Repeater || type == PlantType.RepeaterReverse)
		{
			Repeater repeater = component.GetComponent<Repeater>();
			if (repeater == null)
			{
				Debug.LogError("[PlantManager] Repeater prefab is missing Repeater component: " + prefab.name);
				UnityEngine.Object.Destroy(plantObject);
				return null;
			}
			repeater.SetType(type);
		}

		component.PlacePlayer = null;
		component.transform.SetParent(transform);
		component.SetPlantType(type);
		return component;
	}

	private GameObject GetPlantByType(PlantType type)
	{
		if (GameManager.Instance == null || GameManager.Instance.GameConf == null)
			return null;

		return type switch
		{
			PlantType.SunFlower => GameManager.Instance.GameConf.SunFlower, 
			PlantType.PeaShooter => GameManager.Instance.GameConf.PeaShooter, 
			PlantType.Cherry => GameManager.Instance.GameConf.Cherry, 
			PlantType.WallNut => GameManager.Instance.GameConf.WallNut, 
			PlantType.Tallnut => GameManager.Instance.GameConf.Tallnut, 
			PlantType.Lilypad => GameManager.Instance.GameConf.Lilypad, 
			PlantType.Spike => GameManager.Instance.GameConf.Spike, 
			PlantType.Repeater => GameManager.Instance.GameConf.Repeater, 
			PlantType.Torchwood => GameManager.Instance.GameConf.Torchwood, 
			PlantType.Jalapeno => GameManager.Instance.GameConf.Jalapeno, 
			PlantType.Chomper => GameManager.Instance.GameConf.Chomper, 
			PlantType.SnowPea => GameManager.Instance.GameConf.SnowpeaShooter, 
			PlantType.PotatoMine => GameManager.Instance.GameConf.PotatoMine, 
			PlantType.Squash => GameManager.Instance.GameConf.Squash, 
			PlantType.Tanglekelp => GameManager.Instance.GameConf.Tanglekelp, 
			PlantType.ThreePeater => GameManager.Instance.GameConf.ThreePeater, 
			PlantType.PuffShroom => GameManager.Instance.GameConf.PuffShroom, 
			PlantType.SunShroom => GameManager.Instance.GameConf.SunShroom, 
			PlantType.FumeShroom => GameManager.Instance.GameConf.FumeShroom, 
			PlantType.Gravebuster => GameManager.Instance.GameConf.Gravebuster, 
			PlantType.HypnoShroom => GameManager.Instance.GameConf.HypnoShroom, 
			PlantType.ScaredyShroom => GameManager.Instance.GameConf.ScaredyShroom, 
			PlantType.IceShroom => GameManager.Instance.GameConf.IceShroom, 
			PlantType.DoomShroom => GameManager.Instance.GameConf.DoomShroom, 
			PlantType.Blover => GameManager.Instance.GameConf.Blover, 
			PlantType.SeaShroom => GameManager.Instance.GameConf.SeaShroom, 
			PlantType.Pot => GameManager.Instance.GameConf.Pot, 
			PlantType.Plantern => GameManager.Instance.GameConf.Plantern, 
			PlantType.GatlingPea => GameManager.Instance.GameConf.GatlingPea, 
			PlantType.TwinSunflower => GameManager.Instance.GameConf.TwinSunflower, 
			PlantType.SpikeRock => GameManager.Instance.GameConf.SpikeRock, 
			PlantType.Marigold => GameManager.Instance.GameConf.Marigold, 
			PlantType.SplitPea => GameManager.Instance.GameConf.SplitPea, 
			PlantType.Cabbagepult => GameManager.Instance.GameConf.Cabbagepult, 
			PlantType.Cornpult => GameManager.Instance.GameConf.Cornpult, 
			PlantType.Melonpult => GameManager.Instance.GameConf.Melonpult, 
			PlantType.Wintermelonpult => GameManager.Instance.GameConf.Wintermelonpult, 
			PlantType.GloomShroom => GameManager.Instance.GameConf.GloomShroom, 
			PlantType.Magnetshroom => GameManager.Instance.GameConf.Magnetshroom, 
			PlantType.GoldMagnet => GameManager.Instance.GameConf.GoldMagnet, 
			PlantType.Coffeebean => GameManager.Instance.GameConf.Coffeebean, 
			PlantType.Pumpkin => GameManager.Instance.GameConf.Pumpkin, 
			PlantType.Cactus => GameManager.Instance.GameConf.Cactus, 
			PlantType.Starfruit => GameManager.Instance.GameConf.Starfruit, 
			PlantType.Umbrellaleaf => GameManager.Instance.GameConf.Umbrellaleaf, 
			PlantType.Garlic => GameManager.Instance.GameConf.Garlic, 
			PlantType.Cattail => GameManager.Instance.GameConf.Cattail, 
			PlantType.CobCannon => GameManager.Instance.GameConf.CobCannon, 
			PlantType.Mint => GameManager.Instance.GameConf.Mint, 
			PlantType.Heronsbill => GameManager.Instance.GameConf.Heronsbill, 
			PlantType.SnowRepeater => GameManager.Instance.GameConf.SnowRepeater, 
			PlantType.Hepatica => GameManager.Instance.GameConf.Hepatica, 
			PlantType.Imitater => GameManager.Instance.GameConf.Imitater, 
			PlantType.Clematis => GameManager.Instance.GameConf.Clematis, 
			PlantType.Glowstarfruit => GameManager.Instance.GameConf.Glowstarfruit, 
			PlantType.RottenImitater => GameManager.Instance.GameConf.RottenImitater, 
			PlantType.ExplodeNut => GameManager.Instance.GameConf.WallNut, 
			PlantType.HugeNut => GameManager.Instance.GameConf.WallNut, 
			PlantType.RepeaterReverse => GameManager.Instance.GameConf.Repeater, 
			PlantType.MeltTorch => GameManager.Instance.GameConf.MeltTorch, 
			PlantType.JellyShroom => GameManager.Instance.GameConf.JellyShroom, 
			PlantType.MoonTombStone => GameManager.Instance.GameConf.MoonTombStone, 
			_ => null, 
		};
	}

	public void LoadLvStartPlant()
	{
		if (GameManager.Instance == null || GameManager.Instance.isClient ||
		    LV.Instance == null || LV.Instance.StartPlants == null ||
		    LV.Instance.StartPlants.Count == 0 || MapManager.Instance == null ||
		    MapManager.Instance.mapList == null || seedBankPlantTransformationContext == null)
			return;

		for (int i = 0; i < MapManager.Instance.mapList.Count; i++)
		{
			MapBase map = MapManager.Instance.mapList[i];
			if (map == null) continue;
			if (LV.Instance.StartPlants.Count <= i)
			{
				break;
			}
			if (LV.Instance.StartPlants[i] == null) continue;
			List<List<PlantType>> list = new List<List<PlantType>>(LV.Instance.StartPlants[i]);
			if (LV.Instance.CurrLVType == LVType.IZombie)
			{
				list.Shuffle();
			}
			for (int j = 0; j < list.Count; j++)
			{
				if (list[j] == null) continue;
				for (int k = 0; k < list[j].Count; k++)
				{
					Grid thisGrid = MapManager.Instance.GetThisGrid(map, k, j);
					if (thisGrid == null)
					{
						continue;
					}
					PlantBase newPlant = GetNewPlant(list[j][k]);
					if (newPlant != null)
					{
					if (seedBankPlantTransformationContext.CheckPlant(newPlant, thisGrid, -2, null))
					{
						if (!seedBankPlantTransformationContext.PlantConfirm(newPlant, thisGrid, -2, 3, null) && newPlant != null)
							UnityEngine.Object.Destroy(newPlant.gameObject);
					}
					else
					{
							UnityEngine.Object.Destroy(newPlant.gameObject);
					}
					}
				}
			}
		}
	}

	public string GetPlantName(PlantType plantType)
	{
		string result = "???";
		switch (plantType)
		{
		case PlantType.SunFlower:
			result = "å‘æ—¥è‘µ";
			break;
		case PlantType.PeaShooter:
			result = "è±Œè±†å°„æ‰‹";
			break;
		case PlantType.WallNut:
			result = "åšæžœå¢™";
			break;
		case PlantType.Cherry:
			result = "æ¨±æ¡ƒç‚¸å¼¹";
			break;
		case PlantType.Tallnut:
			result = "é«˜åšæžœ";
			break;
		case PlantType.Lilypad:
			result = "ç¡èŽ²";
			break;
		case PlantType.Spike:
			result = "åœ°åˆº";
			break;
		case PlantType.Repeater:
			result = "åŒå‘å°„æ‰‹";
			break;
		case PlantType.Torchwood:
			result = "ç«ç‚¬æ ‘æ¡©";
			break;
		case PlantType.Jalapeno:
			result = "ç«çˆ†è¾£æ¤’";
			break;
		case PlantType.SnowPea:
			result = "å¯’å†°å°„æ‰‹";
			break;
		case PlantType.PotatoMine:
			result = "åœŸè±†é›·";
			break;
		case PlantType.Squash:
			result = "çªç“œ";
			break;
		case PlantType.Chomper:
			result = "å¤§å˜´èŠ±";
			break;
		case PlantType.Tanglekelp:
			result = "ç¼ ç»•æµ·è‰";
			break;
		case PlantType.ThreePeater:
			result = "ä¸‰çº¿å°„æ‰‹";
			break;
		case PlantType.PuffShroom:
			result = "å°å–·è‡";
			break;
		case PlantType.SunShroom:
			result = "é˜³å…‰è‡";
			break;
		case PlantType.FumeShroom:
			result = "å¤§å–·è‡";
			break;
		case PlantType.Gravebuster:
			result = "å¢“ç¢‘åžå™¬è€…";
			break;
		case PlantType.HypnoShroom:
			result = "é­…æƒ‘è‡";
			break;
		case PlantType.ScaredyShroom:
			result = "èƒ†å°è‡";
			break;
		case PlantType.IceShroom:
			result = "å¯’å†°è‡";
			break;
		case PlantType.DoomShroom:
			result = "æ¯ç­è‡";
			break;
		case PlantType.Blover:
			result = "ä¸‰å¶è‰";
			break;
		case PlantType.SeaShroom:
			result = "æµ·å…µè‡";
			break;
		case PlantType.Pot:
			result = "èŠ±ç›†";
			break;
		case PlantType.Plantern:
			result = "è·¯ç¯èŠ±";
			break;
		case PlantType.GatlingPea:
			result = "æœºæžªå°„æ‰‹";
			break;
		case PlantType.TwinSunflower:
			result = "åŒå­å‘æ—¥è‘µ";
			break;
		case PlantType.SpikeRock:
			result = "åœ°åˆºçŽ‹";
			break;
		case PlantType.Marigold:
			result = "é‡‘ç›èŠ±";
			break;
		case PlantType.SplitPea:
			result = "è£‚èšå°„æ‰‹";
			break;
		case PlantType.Cabbagepult:
			result = "å·å¿ƒèœæŠ•æ‰‹";
			break;
		case PlantType.Cornpult:
			result = "çŽ‰ç±³æŠ•æ‰‹";
			break;
		case PlantType.Melonpult:
			result = "è¥¿ç“œæŠ•æ‰‹";
			break;
		case PlantType.Wintermelonpult:
			result = "å†°ç“œæŠ•æ‰‹";
			break;
		case PlantType.GloomShroom:
			result = "å¿§éƒè‡";
			break;
		case PlantType.Magnetshroom:
			result = "ç£åŠ›è‡";
			break;
		case PlantType.GoldMagnet:
			result = "å¸é‡‘ç£";
			break;
		case PlantType.Coffeebean:
			result = "å’–å•¡è±†";
			break;
		case PlantType.Pumpkin:
			result = "å—ç“œå¤´";
			break;
		case PlantType.Cactus:
			result = "ä»™äººæŽŒ";
			break;
		case PlantType.Starfruit:
			result = "æ¨æ¡ƒ";
			break;
		case PlantType.Umbrellaleaf:
			result = "å¶å­ä¿æŠ¤ä¼ž";
			break;
		case PlantType.Garlic:
			result = "å¤§è’œ";
			break;
		case PlantType.Cattail:
			result = "çŒ«å°¾è‰";
			break;
		case PlantType.CobCannon:
			result = "çŽ‰ç±³åŠ å†œç‚®";
			break;
		case PlantType.Mint:
			result = "è–„è·";
			break;
		case PlantType.Heronsbill:
			result = "å¤ªé˜³èŠ±";
			break;
		case PlantType.SnowRepeater:
			result = "æžå†»å°„æ‰‹";
			break;
		case PlantType.Hepatica:
			result = "é›ªå‰²è‰";
			break;
		case PlantType.Imitater:
			result = "æ¨¡ä»¿è€…";
			break;
		case PlantType.MoonTombStone:
			result = "æœˆå…‰å¢“ç¢‘";
			break;
		case PlantType.Clematis:
			result = "é“çº¿èŽ²";
			break;
		case PlantType.Glowstarfruit:
			result = "è§å…‰æ¨æ¡ƒ";
			break;
		case PlantType.RottenImitater:
			result = "è…çƒ‚æ¨¡ä»¿è€…";
			break;
		case PlantType.ExplodeNut:
			result = "çˆ†ç‚¸åšæžœ";
			break;
		case PlantType.HugeNut:
			result = "å·¨åž‹åšæžœ";
			break;
		case PlantType.RepeaterReverse:
			result = "åå‘åŒå‘å°„æ‰‹";
			break;
		case PlantType.MeltTorch:
			result = "ç†”èžæ ‘æ¡©";
			break;
		case PlantType.JellyShroom:
			result = "å†»å†»è‡";
			break;
		}
		return result;
	}
}
