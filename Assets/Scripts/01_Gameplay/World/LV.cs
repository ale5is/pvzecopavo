using System.Collections.Generic;
using SaveClass;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;

public partial class LV : MonoBehaviour
{
	public static LV Instance;

	public bool IsEasy;

	private bool OnlyInfo;

	public LvSave CurrLvInfo;

	public int CurrLvId;

	public int StartTime;

	public int LvNormalSunNum;

	public string LvName;

	public LVType CurrLVType;

	public int LvTemperature;

	public bool WeightLimit;

	public int NextWaveLossTime;

	public Vector2 SetupTime = new Vector2(10f, 12f);

	public List<FutureWeather> LoadWeathers = new List<FutureWeather>();

	public BootySprite BootySprite;

	public PlantType BootyPlant;

	public UnityAction BootyEvent;

	public UnityAction FirstBootyEvent;

	private BgmType dayBgm;

	private BgmType nightBgm;

	public List<MapType> LoadMapTypes;

	public UnityAction MapOverAction;

	public int ProphaseLimitWave = 3;

	public List<ZombieType> ProphaseLimitZombie = new List<ZombieType>();

	public List<SubLv> SubLvs = new List<SubLv>();

	public bool EnableShovel;

	public bool EnablePlantGlove;

	public bool EnableZombieGlove;

	public float BungiSpRate;

	public List<LVSpState> LvSpStates = new List<LVSpState>();

	public int CardNum;

	public bool StartCardCd;

	public bool BanMultyCardAdd;

	public int BeltTimeAdd;

	public BankType CurrBankType;

	public SeedBankType CurrSeedBankType;

	public List<CardType> GeneralCardPool = new List<CardType>();

	public List<CardType> FixedCard = new List<CardType>();

	public List<int> BigWaveNum = new List<int>();

	public List<List<int>> Weights = new List<List<int>>();

	public List<List<ZombieType>> ZombieTypes = new List<List<ZombieType>>();

	public List<ZombieType> GraveZombie = new List<ZombieType>();

	public int WaterZombieNum;

	public List<ZombieType> WaterZombie = new List<ZombieType>();

	public List<ZombieType> BigWaveFixedZombie = new List<ZombieType>();

	public UnityAction StartAction;

	public UnityAction BigWaveAction;

	public Dictionary<int, UnityAction> TimeAction = new Dictionary<int, UnityAction>();

	public List<List<List<PlantType>>> StartPlants = new List<List<List<PlantType>>>();

	public int PlantVaseNum;

	public int ZombieVaseNum;

	public List<List<List<VaseType>>> VaseBreakerVase = new List<List<List<VaseType>>>();

	public BgmType DayBgm
	{
		get
		{
			if (dayBgm != BgmType.Nope)
			{
				return dayBgm;
			}
			return BgmType.GrassWalk;
		}
	}

	public BgmType NightBgm
	{
		get
		{
			if (nightBgm != BgmType.Nope)
			{
				return nightBgm;
			}
			return BgmType.MoonGrains;
		}
	}

	public void ReadSubLv(SubLv lv)
	{
		if (lv == null)
		{
			Debug.LogError("[LV] Cannot read a null sub-level definition.");
			return;
		}

		BungiSpRate = lv.BungiSpRate;
		LvSpStates = lv.LvSpStates ?? new List<LVSpState>();
		CardNum = lv.CardNum;
		StartCardCd = lv.StartCardCd;
		BanMultyCardAdd = lv.BanMultyCardAdd;
		BeltTimeAdd = lv.BeltTimeAdd;
		CurrBankType = lv.CurrBankType;
		CurrSeedBankType = lv.CurrSeedBankType;
		GeneralCardPool = lv.GeneralCardPool ?? new List<CardType>();
		FixedCard = lv.FixedCard ?? new List<CardType>();
		BigWaveNum = lv.BigWaveNum ?? new List<int>();
		Weights = lv.Weights ?? new List<List<int>>();
		ZombieTypes = lv.ZombieTypes ?? new List<List<ZombieType>>();
		GraveZombie = lv.GraveZombie ?? new List<ZombieType>();
		WaterZombieNum = lv.WaterZombieNum;
		WaterZombie = lv.WaterZombie ?? new List<ZombieType>();
		BigWaveFixedZombie = lv.BigWaveFixedZombie ?? new List<ZombieType>();
		StartAction = lv.StartAction;
		BigWaveAction = lv.BigWaveAction;
		TimeAction = lv.TimeAction ?? new Dictionary<int, UnityAction>();
		StartPlants = lv.StartPlants ?? new List<List<List<PlantType>>>();
		PlantVaseNum = lv.PlantVaseNum;
		ZombieVaseNum = lv.ZombieVaseNum;
		VaseBreakerVase = lv.VaseBreakerVase ?? new List<List<List<VaseType>>>();
	}

	private void ShowAwardText(string title, string name, string description)
	{
		AwardPresentationState.SetText(title, name, description);
	}

	private void GiveTrophy()
	{
		BootySprite = BootySprite.Trophy;
		ShowAwardText("你获得了一个奖杯!", "奖杯", "继续解锁更多奖杯吧！");
		FirstBootyEvent = () =>
		{
			if (PlayerManager.Instance != null)
				PlayerManager.Instance.Money += 1000;
		};
	}

	private void GiveMoneyBag(int amount)
	{
		BootySprite = BootySprite.MoneyBag;
		ShowAwardText("你获得了一些钱!", "金币袋", "袋中的钱币已存入你的手中");
		FirstBootyEvent = () =>
		{
			if (PlayerManager.Instance != null)
				PlayerManager.Instance.Money += amount;
		};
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

	public void LoadLV(int LVId, bool isEasy, bool onlyInfo, bool isRun)
	{
		if (LVManager.Instance != null)
			LVManager.Instance.CancelAwardPresentation();
		FrontendCatalogSceneBootstrap.UnloadOptionalScene(
			FrontendCatalogSceneBootstrap.AwardSceneName
		);

		if (LVManager.Instance != null && LVManager.Instance.InGame)
		{
			Debug.Log("错误加载地图" + onlyInfo);
			return;
		}
		CurrLvId = LVId;
		OnlyInfo = onlyInfo;
		IsEasy = isEasy;
		if (CurrLvId > 10000 && GameManager.Instance != null)
		{
			CurrLvInfo = GameManager.Instance != null ? GameManager.Instance.GetLvSave(CurrLvId) : null;
		}
		else
		{
			CurrLvInfo = null;
		}
		ResetData();
		if (CurrLvId > 10000 && CurrLvId % 10000 < 1000)
		{
			LvName = "关卡" + CurrLvId / 10000 + "-" + CurrLvId % 10000;
		}
		LoadLocalLevel(LVId);
		if (!onlyInfo & isRun)
		{
			RunLv();
		}
	}

	private void LoadLocalLevel(int LVId)
	{
		// Casos especiales: alternan entre nivel de debug y nivel real
		if (LVId == 1)
		{
			LVPvP();
			return;
		}
		if (LVId == 10001)
		{
			if (PlayerManager.Instance != null && PlayerManager.Instance.IsDebug) { LVTest(); } else { LV10001(); }
			return;
		}
		if (LVId == 10002)
		{
			if (PlayerManager.Instance != null && PlayerManager.Instance.IsDebug) { LVTest2(); } else { LV10002(); }
			return;
		}

		// Compile-time references keep all built-in definitions reachable under IL2CPP.
		try
		{
			if (BuiltInLevelMethodCatalog.TryDispatch(this, LVId))
				return;
		}
		catch (System.Exception exception)
		{
			Debug.LogError(
				"[LV] Failed to initialize catalog level " + LVId + ": " + exception
			);
			ResetData();
			LV10001();
			return;
		}

		// Preserve the legacy fallback for custom/older payloads, but make it visible.
		Debug.LogWarning(
			"[LV] Level ID " + LVId +
			" is not a built-in catalog entry; using the legacy default before applying custom data."
		);
		LV10001();
	}

	private void RunLv()
	{
		if (SkyManager.Instance == null || MapManager.Instance == null)
		{
			Debug.LogError("[LV] Cannot run level because SkyManager or MapManager is missing.");
			return;
		}

		if (LoadMapTypes == null || LoadMapTypes.Count == 0)
		{
			Debug.LogError("[LV] Cannot run level because it has no map types.");
			return;
		}

		if (CurrLVType == LVType.IZombie)
			StartTime = 0;

		SkyManager.Instance.DirectSetTime(StartTime);
		MapManager.Instance.CreateMap(LoadMapTypes);
		if (LoadWeathers != null && LoadWeathers.Count > 0 && LoadWeathers[0] != null && LoadWeathers[0].appearTime <= 0)
		{
			SkyManager.Instance.PlayWeather(LoadWeathers[0]);
			MyTool.MoveFirstToLast(LoadWeathers);
		}
			SkyManager.Instance.UpdateWeatherReport();
		if (MapOverAction != null)
		{
			MapOverAction();
		}
	}

	public void ClientLoadLv(LoadLVBag loadBag)
	{
			string validationError = null;
			bool isValid = GameManager.Instance != null &&
				LoadLVBagValidator.TryValidate(loadBag, out validationError);
			if (!isValid)
		{
				Debug.LogError(
					"[LV] LoadLVBag rejected before resetting level data: " +
					(GameManager.Instance == null
						? "GameManager.Instance is null."
						: validationError));
			return;
		}

		ResetData();
		CurrLvId = loadBag.LvId;
		if (CurrLvId > 10000)
		{
			CurrLvInfo = GameManager.Instance.GetLvSave(CurrLvId);
		}
		else
		{
			CurrLvInfo = null;
		}
		OnlyInfo = false;
		LoadLocalLevel(loadBag.LvId);
		LvName = loadBag.LvName;
		dayBgm = loadBag.dayBgm;
		nightBgm = loadBag.nightBgm;
		CurrBankType = loadBag.BankType;
		CurrSeedBankType = loadBag.SeedBankType;
		LoadMapTypes = loadBag.LoadMapTypes ?? new List<MapType>();
		LvSpStates = loadBag.LvSpStates ?? new List<LVSpState>();
		IsEasy = loadBag.BoolTypes[0];
		EnableShovel = loadBag.BoolTypes[1];
		EnablePlantGlove = loadBag.BoolTypes[2];
		EnableZombieGlove = loadBag.BoolTypes[3];
		ZombieTypes = new List<List<ZombieType>>();
		List<List<ZombieType>> list = new List<List<ZombieType>>();
		int num = 0;
		foreach (int item in loadBag.ZTypesSplit)
		{
			List<ZombieType> range = loadBag.ZombieTypes.GetRange(num, item);
			list.Add(range);
			num += item;
		}
		ZombieTypes = list;
		if (GameManager.Instance.isClient)
		{
			LoadWeathers.Clear();
		}
		RunLv();
	}

	private void ResetData()
	{
		if (LoadMapTypes == null) LoadMapTypes = new List<MapType>();
		if (LvSpStates == null) LvSpStates = new List<LVSpState>();
		if (Weights == null) Weights = new List<List<int>>();
		if (BigWaveNum == null) BigWaveNum = new List<int>();
		if (ZombieTypes == null) ZombieTypes = new List<List<ZombieType>>();
		if (TimeAction == null) TimeAction = new Dictionary<int, UnityAction>();
		if (GeneralCardPool == null) GeneralCardPool = new List<CardType>();
		if (LoadWeathers == null) LoadWeathers = new List<FutureWeather>();
		if (WaterZombie == null) WaterZombie = new List<ZombieType>();
		if (StartPlants == null) StartPlants = new List<List<List<PlantType>>>();
		if (VaseBreakerVase == null) VaseBreakerVase = new List<List<List<VaseType>>>();
		if (FixedCard == null) FixedCard = new List<CardType>();
		LoadMapTypes.Clear();
		LvName = "关卡???";
		BungiSpRate = 0f;
		StartCardCd = true;
		LvTemperature = 0;
		StartTime = 480;
		BeltTimeAdd = 0;
		WeightLimit = true;
		dayBgm = BgmType.Nope;
		nightBgm = BgmType.Nope;
		LvNormalSunNum = 50;
		NextWaveLossTime = 0;
		StartAction = null;
		MapOverAction = null;
		BigWaveAction = null;
		LvSpStates.Clear();
		CurrLVType = LVType.Normal;
		BootyEvent = null;
		BootyPlant = PlantType.Nope;
		BootySprite = BootySprite.MoneyBag;
			ShowAwardText("你获得了一个新的道具!", "???", "???");
		ProphaseLimitWave = 3;
		ProphaseLimitZombie = new List<ZombieType>
		{
			ZombieType.Ghost,
			ZombieType.RoadrollerZombie
		};
		EnableShovel = true;
		EnablePlantGlove = false;
		EnableZombieGlove = false;
		Weights.Clear();
		BigWaveNum.Clear();
		ZombieTypes.Clear();
		TimeAction.Clear();
		LoadWeathers.Clear();
		CardNum = -1;
		BanMultyCardAdd = false;
		CurrBankType = BankType.Normal;
		CurrSeedBankType = SeedBankType.SunBank;
		WaterZombieNum = 0;
		WaterZombie.Clear();
		StartPlants.Clear();
		PlantVaseNum = 0;
		ZombieVaseNum = 0;
		VaseBreakerVase.Clear();
		FixedCard.Clear();
		GeneralCardPool.Clear();
		GraveZombie = new List<ZombieType>
		{
			ZombieType.NormalZombie,
			ZombieType.ConeZombie,
			ZombieType.BucketZombie
		};
		if (IsEasy)
		{
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagZombie,
				ZombieType.NormalZombie,
				ZombieType.NormalZombie,
				ZombieType.NormalZombie,
				ZombieType.NormalZombie
			};
		}
		else
		{
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagBucketZombie,
				ZombieType.NormalZombie,
				ZombieType.NormalZombie,
				ZombieType.NormalZombie,
				ZombieType.BucketZombie
			};
		}
	}

	public Sprite GetLvSprite()
	{
		if (NormalSprite.Instance == null)
			return null;

		bool isDay = SkyManager.Instance == null || SkyManager.Instance.GetIsDay(StartTime);
		switch (CurrLvId / 10000)
		{
		case 1:
			return isDay ? NormalSprite.Instance.YardDay : NormalSprite.Instance.YardNight;
		case 2:
			return isDay ? NormalSprite.Instance.SwampDay : NormalSprite.Instance.SwampNight;
		default:
			return NormalSprite.Instance.YardDay;
		}
	}

	public void SpSeedBankMove()
	{
		LevelSeedBankContextRegistry.Current?.StartMove(CurrSeedBankType);
	}

	private void LVTest()
	{
		CardNum = 15;
		LvNormalSunNum = 5000;
		LvName = "关卡?-?";
		StartTime = 480;
		CurrSeedBankType = SeedBankType.SunAndMoonBank;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Wind, 5, 0),
			new FutureWeather(WeatherType.Wind, 2, 10),
			new FutureWeather(WeatherType.Wind, 4, 40),
			new FutureWeather(WeatherType.Rain, 4, 50)
		};
		if (!OnlyInfo)
		{
			GeneralCardPool = new List<CardType>
			{
				new CardType(ZombieType.ConeZombie)
			};
			WaterZombieNum = 4;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagZombie,
				ZombieType.NormalZombie,
				ZombieType.NormalZombie,
				ZombieType.NormalZombie,
				ZombieType.NormalZombie
			};
			GiveMoneyBag(500);
			LvNormalSunNum = 50;
			Weights = new List<List<int>>
			{
				new List<int> { 1, 1 }
			};
			SetupTime = new Vector2(1000f, 1500f);
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType> { ZombieType.NormalZombie }
			};
			BigWaveNum = new List<int> { 1 };
			TimeAction.Add(485, () =>
			{
			});
			MapOverAction = () =>
			{
			};
			StartAction = () =>
			{
			};
		}
	}

	private void LVTest2()
	{
		if (IsEasy)
		{
			StartTime = 680;
		}
		else
		{
			StartTime = 1080;
		}
		LvName = "关卡?-?";
		CardNum = 15;
		CurrSeedBankType = SeedBankType.SunAndMoonBank;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			nightBgm = BgmType.RigorMormist;
			BootySprite = BootySprite.MoneyBag;
			ShowAwardText("你获得了一些钱!", "金币袋", "袋中的钱币已存入你的手中");
			if (IsEasy)
			{
				LvNormalSunNum = 50;
				SetupTime = new Vector2(0f, 2f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2 },
					new List<int> { 1, 1 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.FootballZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.ConeZombie,
						ZombieType.SnorkleZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorZombie
					}
				};
			}
			BigWaveNum = new List<int> { 1 };
			SubLvs = LevelDefinitionCatalog.GetLvSubs();
		}
	}

	private void LVTest2652()
	{
		if (IsEasy)
		{
			StartTime = 1000;
		}
		else
		{
			StartTime = 1080;
		}
		LvName = "关卡?-?";
		StartCardCd = false;
		WeightLimit = false;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 3, 0),
			new FutureWeather(WeatherType.Rain, 10, 280),
			new FutureWeather(WeatherType.Clear, 0, 710)
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			nightBgm = BgmType.RigorMormist;
			BootySprite = BootySprite.MoneyBag;
			ShowAwardText("你获得了一些钱!", "金币袋", "袋中的钱币已存入你的手中");
			if (IsEasy)
			{
				LvNormalSunNum = 2500;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 10, 12, 20, 26, 38, 30, 40, 54 },
					new List<int> { 2, 3, 8, 8, 10, 8, 10, 16 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.RepeaterZombie,
						ZombieType.RoadrollerZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.Gargantuar,
						ZombieType.GargantuarHelmet,
						ZombieType.BalloonZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.SnowRepeaterZombie,
						ZombieType.ConeZombie,
						ZombieType.Polevaulter,
						ZombieType.SnorkleZombieHelmet,
						ZombieType.PaperZombie,
						ZombieType.SnorkleZombie,
						ZombieType.GargantuarRedeye
					}
				};
			}
			BigWaveNum = new List<int> { 4, 7 };
			StartPlants = new List<List<List<PlantType>>>
			{
				new List<List<PlantType>>
				{
					new List<PlantType>
					{
						PlantType.Repeater,
						PlantType.SunFlower,
						PlantType.Nope,
						PlantType.Nope
					},
					new List<PlantType>
					{
						PlantType.Repeater,
						PlantType.TwinSunflower,
						PlantType.Nope,
						PlantType.Torchwood
					},
					new List<PlantType>
					{
						PlantType.Repeater,
						PlantType.SunFlower,
						PlantType.Nope,
						PlantType.Torchwood
					},
					new List<PlantType>
					{
						PlantType.Repeater,
						PlantType.TwinSunflower,
						PlantType.Nope,
						PlantType.Torchwood
					},
					new List<PlantType>
					{
						PlantType.Repeater,
						PlantType.SunFlower,
						PlantType.Nope,
						PlantType.Nope
					}
				}
			};
		}
	}

	private void LVTest2xdw()
	{
		if (IsEasy)
		{
			StartTime = 600;
		}
		else
		{
			StartTime = 1080;
		}
		LvName = "关卡?-?";
		LoadMapTypes = new List<MapType>
		{
			MapType.BackYard,
			MapType.Roof
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 3, 30),
			new FutureWeather(WeatherType.Rain, 10, 280),
			new FutureWeather(WeatherType.Clear, 0, 710)
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			nightBgm = BgmType.RigorMormist;
			BootySprite = BootySprite.MoneyBag;
			ShowAwardText("你获得了一些钱!", "金币袋", "袋中的钱币已存入你的手中");
			if (IsEasy)
			{
				LvNormalSunNum = 1500;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 3, 6, 8, 8, 12, 22, 20, 36, 44 },
					new List<int> { 3, 6, 6, 12, 18, 20, 16, 24, 42 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.TubeDoorConeZombie,
						ZombieType.TubeBucketZombie,
						ZombieType.DolphinriderZombie,
						ZombieType.SnorkleZombie,
						ZombieType.Gargantuar
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorAndBucket,
						ZombieType.Polevaulter,
						ZombieType.Gargantuar,
						ZombieType.CatapultZombie,
						ZombieType.PaperZombie,
						ZombieType.LadderZombie
					}
				};
			}
			BigWaveNum = new List<int> { 5, 8 };
		}
	}

	private void LVPvP()
	{
		LvName = "玩家对战模式";
		CurrLVType = LVType.PvP;
		PvPSelector selector = PvPSelector.Instance;
		CurrSeedBankType = selector != null ? selector.GetSeedBankType() : SeedBankType.SunBank;
		LoadMapTypes = new List<MapType> { MapType.PvPYard };
		if (!OnlyInfo)
		{
			if (selector == null)
			{
				Debug.LogError("[LV] PvP selector is missing; using safe default time and sun.");
				StartTime = 480;
				LvNormalSunNum = 50;
				return;
			}

			if (!int.TryParse(selector.StartTime, out int startTime))
				startTime = 480;
			if (!int.TryParse(selector.StartSunNum, out int startSunNum))
				startSunNum = 50;

			StartTime = startTime;
			LvNormalSunNum = startSunNum;
		}
	}

}
