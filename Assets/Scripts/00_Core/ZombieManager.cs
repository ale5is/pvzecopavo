using System;
using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;

public partial class ZombieManager : MonoBehaviour
{
	public static ZombieManager Instance;

	[Header("Runtime hierarchy")]
	[Tooltip("Shared parent for spawned zombies and transient gameplay objects.")]
	[SerializeField] private Transform runtimeObjectsRoot;
	public Transform RuntimeObjectsRoot => runtimeObjectsRoot != null ? runtimeObjectsRoot : transform;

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

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	private void Start()
	{
		Yell();
		RottenZombieType = ZombieCatalog.CreateRottenPool();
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
		return ZombieCatalog.IsGargantuar(type);
	}

	public ZombieType RottenGetZombieType()
	{
		if (RottenZombieType == null || RottenZombieType.Count == 0)
			return ZombieType.NormalZombie;
		return RottenZombieType[UnityEngine.Random.Range(0, RottenZombieType.Count)];
	}

















































public int GetZombieWeight(ZombieType type)
	{
		return ZombieCatalog.GetWeight(type);
	}



	private void AddZombie(ZombieBase zombie)
	{
			if (ZombieRegistryService.Register(zombies, zombie) && LVManager.Instance != null)
				LVManager.Instance.ZombieNumChange(zombies.Count);
	}

	public void RemoveZombie(ZombieBase zombie)
	{
			ZombieRegistryService.RemovalResult result =
				ZombieRegistryService.Remove(zombies, hypnoZombies, zombie);
			if (result == ZombieRegistryService.RemovalResult.RemovedActive)
		{
			CheckAllZombieDeadForLV(zombie);
			if (LVManager.Instance != null)
				LVManager.Instance.ZombieNumChange(zombies.Count);
		}
	}

	public void ZombieHypno(ZombieBase zombie)
	{
			ZombieRegistryService.HypnoResult result =
				ZombieRegistryService.ToggleHypno(zombies, hypnoZombies, zombie);
			if (result == ZombieRegistryService.HypnoResult.MovedToHypno)
			CheckAllZombieDeadForLV(zombie);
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















	public string GetZombieName(ZombieType zombieType)
	{
		return ZombieCatalog.GetName(zombieType);
	}
}
