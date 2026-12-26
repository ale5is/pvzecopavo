using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

public class PlantManager : MonoBehaviour, IPlantWeatherEffects
{
	public static PlantManager Instance;

	[Header("Runtime hierarchy")]
	[Tooltip("Shared parent for plants, zombies, suns and transient gameplay objects created during a level.")]
	[SerializeField] private Transform runtimeObjectsRoot;
	public Transform RuntimeObjectsRoot => runtimeObjectsRoot != null ? runtimeObjectsRoot : transform;

	[NonSerialized] private ISeedBankPlantTransformationContext seedBankPlantTransformationContext;
	[NonSerialized] private ISeedBankCooldownContext seedBankCooldownContext;

	public ISeedBankPlantTransformationContext SeedBankPlantTransformationContext =>
		seedBankPlantTransformationContext;

	public ISeedBankCooldownContext SeedBankCooldownContext =>
		seedBankCooldownContext;

	public List<PlantBase> plants = new List<PlantBase>();

	public bool PlantInvincible;

	public bool PlantDontSleep;

	private List<PlantType> AllType = new List<PlantType>();

	[SerializeField] private List<WallNut> RollNuts = new List<WallNut>();
	[NonSerialized] private ReadOnlyCollection<WallNut> rollingNutsView;
	public IReadOnlyList<WallNut> RollingNuts
	{
		get
		{
			EnsureRollingNutStorage();
			return rollingNutsView ??= RollNuts.AsReadOnly();
		}
	}

	private void EnsureRollingNutStorage()
	{
		if (RollNuts == null)
		{
			RollNuts = new List<WallNut>();
			rollingNutsView = null;
		}
	}

	public void RegisterRollingNut(WallNut wallNut)
	{
		EnsureRollingNutStorage();
		RollNuts.Add(wallNut);
	}

	public void UnregisterRollingNut(WallNut wallNut)
	{
		EnsureRollingNutStorage();
		RollNuts.Remove(wallNut);
	}

	private void Awake()
	{
		Instance = this;
		BindExistingSeedBankContexts();
		InitializePlantTypes();
	}

	private void OnDestroy()
	{
		PlantWeatherEffectsRegistry.Unregister(this);
		UnbindSeedBankPlantTransformationContext(seedBankPlantTransformationContext);
		UnbindSeedBankCooldownContext(seedBankCooldownContext);
		if (Instance == this)
			Instance = null;
	}

	private void OnEnable()
	{
		PlantWeatherEffectsRegistry.Register(this);
	}

	private void OnDisable()
	{
		PlantWeatherEffectsRegistry.Unregister(this);
	}

	private void BindExistingSeedBankContexts()
	{
		IPlantManagerSeedBankContext context = PlantManagerSeedBankContextRegistry.Current;
		if (context != null)
		{
			BindSeedBankPlantTransformationContext(context);
			BindSeedBankCooldownContext(context);
		}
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

	public void BindSeedBankCooldownContext(ISeedBankCooldownContext context)
	{
		seedBankCooldownContext = context;
	}

	public void UnbindSeedBankCooldownContext(ISeedBankCooldownContext context)
	{
		if (ReferenceEquals(seedBankCooldownContext, context))
			seedBankCooldownContext = null;
	}

	private void InitializePlantTypes()
	{
		if (AllType == null)
			AllType = new List<PlantType>();
		else
			AllType.Clear();

		AllType.AddRange(PlantCatalog.CreateRandomPool());
	}

	public void LvReset()
	{
		EnsureRollingNutStorage();
		RollNuts.Clear();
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
		return PlantCatalog.IsZombiePlant(type);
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

		GameObject plantObject = PoolManager.Instance.GetRuntimeObj(prefab);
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
		component.transform.SetParent(RuntimeObjectsRoot);
		component.SetPlantType(type);
		return component;
	}

	private GameObject GetPlantByType(PlantType type)
	{
		if (GameManager.Instance == null || GameManager.Instance.GameConf == null)
			return null;
		return PlantCatalog.GetPrefab(GameManager.Instance.GameConf, type);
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
		return PlantCatalog.GetName(plantType);
	}
}
