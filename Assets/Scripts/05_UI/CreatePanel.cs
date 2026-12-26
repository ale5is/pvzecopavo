using System.Collections.Generic;
using System.Linq;
using SaveClass;
using UnityEngine;
using UnityEngine.UI;

public class CreatePanel : MonoBehaviour
{
	public static CreatePanel Instance;

	[System.NonSerialized] private ISeedBankCommandContext seedBankCommandContext;

	private ICreatePanelView view;

	private ICreatePanelView View => view != null ? view : ResolveView();

	public Transform OpenBtn => View?.OpenBtn;
	public Transform BtnPage => View?.BtnPage;
	public Transform NormalPage => View?.NormalPage;
	public Transform TimePage => View?.TimePage;
	public Transform MapPage => View?.MapPage;
	public Transform EntityPage => View?.EntityPage;
	public Transform CustomBtnPage => View?.CustomBtnPage;
	public Transform InfoPage => View?.InfoPage;
	public Transform TilePage => View?.TilePage;
	public Transform DecorationPage => View?.DecorationPage;

	private bool isOpen;

	public List<Image> NormalPageBoxList => View?.NormalPageBoxList;

	private WeatherType SelectedWeather;

	public Image StopTimeBox => View?.StopTimeBox;
	public Slider WeatherSlider => View?.WeatherSlider;
	public Slider WindSlider => View?.WindSlider;
	public Text WeatherScaleText => View?.WeatherScaleText;
	public Text WindScaleText => View?.WindScaleText;
	public List<Image> WeatherBoxList => View?.WeatherBoxList;
	public Text SelectedGridText => View?.SelectedGridText;
	public Text SelectedPlantText => View?.SelectedPlantText;
	public Text SelectedZombieText => View?.SelectedZombieText;

	private PlantType SelectedPlantType = PlantType.PeaShooter;

	private PlantType SelectedZombiePlantType;

	private ZombieType SelectedZombieType = ZombieType.NormalZombie;

	private GridSelector LastSelector;

	private List<GridSelector> gridSelectors = new List<GridSelector>();

	public Text EntityNameText => View?.EntityNameText;
	public Text EntityHpText => View?.EntityHpText;
	public InputField EntityHpInput => View?.EntityHpInput;
	public Text EntitySpeedText => View?.EntitySpeedText;
	public Slider SpeedSlider => View?.SpeedSlider;
	public Text EntityAttackText => View?.EntityAttackText;
	public Slider AttackSlider => View?.AttackSlider;

	private bool isPlantPage;

	private bool isZombiePage;

	private PlantBase SelectedPlant;

	private ZombieBase SelectedZombie;

	public InputField MapNameInput => View?.MapNameInput;
	public InputField MapBriefInput => View?.MapBriefInput;
	public Text SelectedGridText2 => View?.SelectedGridText2;
	public Text HouseTypeText => View?.HouseTypeText;
	public Text FenceTypeText => View?.FenceTypeText;
	public Text FenceBackTypeText => View?.FenceBackTypeText;

	public bool IsCustomMode { get; private set; }

	private void Awake()
	{
		Instance = this;
		BindSeedBankCommandContext(SeedBankCommandContextRegistry.Current);
		ResolveView();
	}

	private ICreatePanelView ResolveView()
	{
		ICreatePanelView[] providers = GetComponents<MonoBehaviour>()
			.OfType<ICreatePanelView>().ToArray();
		if (providers.Length == 1)
			view = providers[0];
		else
			Debug.LogError("[CreatePanel] Expected exactly one same-object view provider.", this);
		return view;
	}

	private void OnDestroy()
	{
		seedBankCommandContext = null;
		if (ReferenceEquals(Instance, this))
			Instance = null;
	}

	public void BindSeedBankCommandContext(ISeedBankCommandContext context)
	{
		seedBankCommandContext = context;
	}

	public void UnbindSeedBankCommandContext(ISeedBankCommandContext context)
	{
		if (ReferenceEquals(seedBankCommandContext, context))
			seedBankCommandContext = null;
	}

	private void PruneGridSelections()
	{
		for (int i = gridSelectors.Count - 1; i >= 0; i--)
		{
			if (gridSelectors[i] == null || gridSelectors[i].grid == null)
				gridSelectors.RemoveAt(i);
		}
	}

	private void SetNormalCheckbox(int index, bool enabled)
	{
		if (NormalSprite.Instance == null ||
			NormalPageBoxList == null ||
			index < 0 ||
			index >= NormalPageBoxList.Count ||
			NormalPageBoxList[index] == null)
		{
			return;
		}

		NormalPageBoxList[index].sprite = enabled
			? NormalSprite.Instance.CheckBoxYes2
			: NormalSprite.Instance.CheckBox2;
	}

	private void SendEditorCommandIfServer()
	{
		if (GameManager.Instance != null &&
			GameManager.Instance.isServer &&
			OnlineNetworkServer.Instance != null)
		{
			OnlineNetworkServer.Instance.SendCommandBag();
		}
	}

	private bool TryGetCustomMapEditor(out CustomMapSave save, out MapBase map)
	{
		save = null;
		map = null;
		if (CustomScence.Instance == null ||
			CustomScence.Instance.mapPanel == null ||
			MapManager.Instance == null ||
			MapManager.Instance.mapList == null ||
			MapManager.Instance.mapList.Count == 0 ||
			MapManager.Instance.mapList[0] == null)
			return false;

		save = CustomScence.Instance.mapPanel.CurrMapSave;
		map = MapManager.Instance.mapList[0];
		return save != null;
	}



	private bool hasInitializedSelectionNames;

	private void Start()
	{
		isOpen = false;
		IsCustomMode = false;
		base.transform.localScale = Vector3.zero;
		InitializeSelectionNamesWhenReady();
	}

	private void InitializeSelectionNamesWhenReady()
	{
		if (hasInitializedSelectionNames || PlantManager.Instance == null || ZombieManager.Instance == null)
			return;

		if (SelectedPlantText != null)
			SelectedPlantText.text = PlantManager.Instance.GetPlantName(SelectedPlantType);
		if (SelectedZombieText != null)
			SelectedZombieText.text = ZombieManager.Instance.GetZombieName(SelectedZombieType);
		hasInitializedSelectionNames = true;
	}

	private void Update()
	{
		InitializeSelectionNamesWhenReady();

		if (!InputCompat.GetMouseButtonDown(0) ||
			MapManager.Instance == null ||
			Camera.main == null)
		{
			return;
		}
		Grid gridPointByMouse = MapManager.Instance.GetGridPointByMouse();
		if (gridPointByMouse != null)
		{
			Vector2 vector = Camera.main.ScreenToWorldPoint(InputCompat.mousePosition);
			if (isPlantPage && Vector2.Distance(vector, gridPointByMouse.Position) < 1.5f)
			{
				SelectPlant(gridPointByMouse);
			}
			if (isZombiePage)
			{
				SelectZombie(gridPointByMouse, vector);
			}
		}
	}

	public void EnableCreateUpdate()
	{
		if (IsCustomMode)
		{
			return;
		}
		if (PlayerManager.Instance != null && PlayerManager.Instance.EnableCreate)
		{
			if (OpenBtn != null) OpenBtn.transform.localScale = Vector3.one;
			return;
		}
		if (isOpen)
		{
			Openthis();
		}
		if (OpenBtn != null)
			OpenBtn.transform.localScale = Vector3.zero;
	}

	public void Openthis()
	{
		isOpen = !isOpen;
		if (IsCustomMode)
		{
			if (CustomBtnPage != null) CustomBtnPage.localScale = Vector3.one;
			if (BtnPage != null) BtnPage.localScale = Vector3.zero;
		}
		else
		{
			if (BtnPage != null) BtnPage.localScale = Vector3.one;
			if (CustomBtnPage != null) CustomBtnPage.localScale = Vector3.zero;
		}
		if (isOpen)
		{
			base.transform.localScale = Vector3.one;
			RefreshWeatherBox(SelectedWeather);
			RefreshDayCycle();
			RefreshNormalPage();
		}
		else
		{
			if (IsCustomMode)
				OpenCustomInfoPage();
			else
				OpenNormalPage();
			base.transform.localScale = Vector3.zero;
		}
	}

	public void OpenCustomMode()
	{
		if (CustomScence.Instance == null ||
			CustomScence.Instance.mapPanel == null ||
			CustomScence.Instance.mapPanel.CurrMapSave == null)
		{
			Debug.LogError("[CreatePanel] Cannot open custom mode without an active custom map.");
			return;
		}

		CustomMapSave currMapSave = CustomScence.Instance.mapPanel.CurrMapSave;
		IsCustomMode = true;
		if (MapNameInput != null) MapNameInput.text = currMapSave.MapName;
		if (MapBriefInput != null) MapBriefInput.text = currMapSave.MapBrief;
		if (HouseTypeText != null) HouseTypeText.text = (currMapSave.HouseType + 1).ToString();
		if (FenceTypeText != null) FenceTypeText.text = (currMapSave.FenceType + 1).ToString();
		if (FenceBackTypeText != null) FenceBackTypeText.text = (currMapSave.FenceBackType + 1).ToString();
		if (OpenBtn != null) OpenBtn.transform.localScale = Vector3.one;
		OpenCustomInfoPage();
	}

	public void CloseAll()
	{
		LastSelector = null;

		if (MapManager.Instance != null && MapManager.Instance.mapList != null)
		{
			for (int i = 0; i < MapManager.Instance.mapList.Count; i++)
			{
				if (MapManager.Instance.mapList[i] != null)
					MapManager.Instance.mapList[i].HideGridSelector();
			}
		}

		isPlantPage = false;
		isZombiePage = false;
		if (NormalPage != null) NormalPage.localScale = Vector3.zero;
		if (TimePage != null) TimePage.localScale = Vector3.zero;
		if (MapPage != null) MapPage.localScale = Vector3.zero;
		if (EntityPage != null) EntityPage.localScale = Vector3.zero;
		if (InfoPage != null) InfoPage.localScale = Vector3.zero;
		if (TilePage != null) TilePage.localScale = Vector3.zero;
		if (DecorationPage != null) DecorationPage.localScale = Vector3.zero;
		SelectedPlant = null;
		SelectedZombie = null;
	}

	public void BattleUIOpen()
	{
		if (PlayerManager.Instance != null &&
			GameManager.Instance != null &&
			PlayerManager.Instance.EnableCreate &&
			!GameManager.Instance.isClient &&
			OpenBtn != null)
		{
			OpenBtn.transform.localScale = Vector3.one;
		}
	}

	public void LvRest()
	{
		IsCustomMode = false;
		if (isOpen)
		{
			Openthis();
		}
		if (OpenBtn != null)
			OpenBtn.transform.localScale = Vector3.zero;
		gridSelectors.Clear();
		LastSelector = null;
	}

	public void OpenNormalPage()
	{
		if (NormalPage == null)
			return;
		CloseAll();
		NormalPage.localScale = Vector3.one;
	}

	public void OpenTimePage()
	{
		if (TimePage == null)
			return;
		CloseAll();
		TimePage.localScale = Vector3.one;
	}

	public void OpenMapPage()
	{
		if (MapPage == null || MapManager.Instance == null || MapManager.Instance.mapList == null)
			return;

		CloseAll();
		MapPage.localScale = Vector3.one;
		for (int i = 0; i < MapManager.Instance.mapList.Count; i++)
		{
			if (MapManager.Instance.mapList[i] != null)
				MapManager.Instance.mapList[i].DisplayGridSelector();
		}
	}

	public void OpenPlantPage()
	{
		if (EntityPage == null)
			return;
		CloseAll();
		isPlantPage = true;
		if (EntityNameText != null) EntityNameText.text = "未选中植物";
		if (EntityHpText != null) EntityHpText.text = "???";
		EntityPage.localScale = Vector3.one;
	}

	public void OpenZombiePage()
	{
		if (EntityPage == null)
			return;
		CloseAll();
		isZombiePage = true;
		if (EntityNameText != null) EntityNameText.text = "未选中僵尸";
		if (EntityHpText != null) EntityHpText.text = "???";
		EntityPage.localScale = Vector3.one;
	}

	public void OpenCustomInfoPage()
	{
		if (InfoPage == null)
			return;
		CloseAll();
		InfoPage.localScale = Vector3.one;
	}

	public void OpenCustomTilePage()
	{
		if (TilePage == null || MapManager.Instance == null || MapManager.Instance.mapList == null)
			return;

		CloseAll();
		TilePage.localScale = Vector3.one;
		for (int i = 0; i < MapManager.Instance.mapList.Count; i++)
		{
			if (MapManager.Instance.mapList[i] != null)
				MapManager.Instance.mapList[i].DisplayGridSelector();
		}
	}

	public void OpenCustomDecorationPage()
	{
		if (DecorationPage == null)
			return;
		CloseAll();
		DecorationPage.localScale = Vector3.one;
	}

	public void RefreshNormalPage()
	{
		if (NormalSprite.Instance == null ||
			NormalPageBoxList == null ||
			NormalPageBoxList.Count < 8 ||
			PlayerManager.Instance == null ||
			seedBankCommandContext == null ||
			PlantManager.Instance == null ||
			ZombieManager.Instance == null ||
			LVManager.Instance == null ||
			LvItemManager.Instance == null)
		{
			Debug.LogWarning("[CreatePanel] Normal control page is missing required managers or checkbox images.");
			return;
		}

		for (int i = 0; i < 8; i++)
		{
			if (NormalPageBoxList[i] == null)
				return;
		}

		if (PlayerManager.Instance.SunInfinite)
		{
			NormalPageBoxList[0].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[0].sprite = NormalSprite.Instance.CheckBox2;
		}
		if (seedBankCommandContext.IsNoCooldown)
		{
			NormalPageBoxList[1].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[1].sprite = NormalSprite.Instance.CheckBox2;
		}
		if (PlantManager.Instance.PlantDontSleep)
		{
			NormalPageBoxList[2].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[2].sprite = NormalSprite.Instance.CheckBox2;
		}
		if (PlantManager.Instance.PlantInvincible)
		{
			NormalPageBoxList[3].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[3].sprite = NormalSprite.Instance.CheckBox2;
		}
		if (ZombieManager.Instance.ZombieInvincible)
		{
			NormalPageBoxList[4].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[4].sprite = NormalSprite.Instance.CheckBox2;
		}
		if (LVManager.Instance.StopSpawn)
		{
			NormalPageBoxList[5].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[5].sprite = NormalSprite.Instance.CheckBox2;
		}
		if (ZombieManager.Instance.ZombieDontMove)
		{
			NormalPageBoxList[6].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[6].sprite = NormalSprite.Instance.CheckBox2;
		}
		if (LvItemManager.Instance.VaseAlwaysLight)
		{
			NormalPageBoxList[7].sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			NormalPageBoxList[7].sprite = NormalSprite.Instance.CheckBox2;
		}
	}

	public void SunInfiniteBtnEvent()
	{
		BtnSound();
		if (PlayerManager.Instance == null) return;
				PlayerManager.Instance.SunInfinite = !PlayerManager.Instance.SunInfinite;
				SendEditorCommandIfServer();
				SetNormalCheckbox(0, PlayerManager.Instance.SunInfinite);
	}

	public void CDInfiniteBtnEvent()
	{
		BtnSound();
		if (seedBankCommandContext == null)
			return;

		seedBankCommandContext.IsNoCooldown = !seedBankCommandContext.IsNoCooldown;
		SendEditorCommandIfServer();
		SetNormalCheckbox(1, seedBankCommandContext.IsNoCooldown);
	}

	public void PlantDontSleepBtnEvent()
	{
		BtnSound();
		if (PlantManager.Instance == null) return;
				PlantManager.Instance.PlantDontSleep = !PlantManager.Instance.PlantDontSleep;
				SetNormalCheckbox(2, PlantManager.Instance.PlantDontSleep);
	}

	public void PlantInvincibleBtnEvent()
	{
		BtnSound();
		if (PlantManager.Instance == null) return;
				PlantManager.Instance.PlantInvincible = !PlantManager.Instance.PlantInvincible;
				SendEditorCommandIfServer();
				SetNormalCheckbox(3, PlantManager.Instance.PlantInvincible);
	}

	public void ZombieInvincibleBtnEvent()
	{
		BtnSound();
		if (ZombieManager.Instance == null) return;
				ZombieManager.Instance.ZombieInvincible = !ZombieManager.Instance.ZombieInvincible;
				SendEditorCommandIfServer();
				SetNormalCheckbox(4, ZombieManager.Instance.ZombieInvincible);
	}

	public void StopSpawnBtnEvent()
	{
		BtnSound();
		if (LVManager.Instance == null) return;
				LVManager.Instance.StopSpawn = !LVManager.Instance.StopSpawn;
				SetNormalCheckbox(5, LVManager.Instance.StopSpawn);
	}

	public void ZombieMoveBtnEvent()
	{
		BtnSound();
		if (ZombieManager.Instance == null) return;
				ZombieManager.Instance.ZombieDontMove = !ZombieManager.Instance.ZombieDontMove;
				SendEditorCommandIfServer();
				SetNormalCheckbox(6, ZombieManager.Instance.ZombieDontMove);
	}

	public void VaseXRayBtnEvent()
	{
		BtnSound();
		if (LvItemManager.Instance == null) return;
				LvItemManager.Instance.VaseAlwaysLight = !LvItemManager.Instance.VaseAlwaysLight;
				SendEditorCommandIfServer();
				SetNormalCheckbox(7, LvItemManager.Instance.VaseAlwaysLight);
	}

	public void TimeSetDay()
	{
		BtnSound();
		if (SkyManager.Instance != null) SkyManager.Instance.DirectSetTime(360);
	}

	public void TimeSetNoon()
	{
		BtnSound();
		if (SkyManager.Instance != null) SkyManager.Instance.DirectSetTime(720);
	}

	public void TimeSetNight()
	{
		BtnSound();
		if (SkyManager.Instance != null) SkyManager.Instance.DirectSetTime(1080);
	}

	public void TimeSetMidnight()
	{
		BtnSound();
		if (SkyManager.Instance != null) SkyManager.Instance.DirectSetTime(0);
	}

	public void ChangeStopTime()
	{
		BtnSound();
		if (SkyManager.Instance == null)
			return;

		SkyManager.Instance.DayLightCycle = !SkyManager.Instance.DayLightCycle;
		SendEditorCommandIfServer();

		if (StopTimeBox != null && NormalSprite.Instance != null)
		{
			StopTimeBox.sprite = SkyManager.Instance.DayLightCycle
				? NormalSprite.Instance.CheckBoxYes2
				: NormalSprite.Instance.CheckBox2;
		}
	}

	public void RefreshDayCycle()
	{
		if (SkyManager.Instance == null || StopTimeBox == null || NormalSprite.Instance == null)
			return;

		if (SkyManager.Instance.DayLightCycle)
		{
			StopTimeBox.sprite = NormalSprite.Instance.CheckBoxYes2;
		}
		else
		{
			StopTimeBox.sprite = NormalSprite.Instance.CheckBox2;
		}
	}

	public void NopeBoxEvent()
	{
		BtnSound();
		RefreshWeatherBox(WeatherType.Clear);
	}

	public void RainBoxEvent()
	{
		BtnSound();
		RefreshWeatherBox(WeatherType.Rain);
	}

	public void SnowBoxEvent()
	{
		BtnSound();
		RefreshWeatherBox(WeatherType.Snow);
	}

	public void HailBoxEvent()
	{
		BtnSound();
		RefreshWeatherBox(WeatherType.Hail);
	}

	public void ThunderBoxEvent()
	{
		BtnSound();
		RefreshWeatherBox(WeatherType.Thunder);
	}

	public void WeatherScaleChange()
	{
		if (WeatherSlider == null || WeatherScaleText == null)
			return;
		if (WeatherSlider.value == 0f)
		{
			WeatherScaleText.text = "小";
		}
		else if (WeatherSlider.value == 1f)
		{
			WeatherScaleText.text = "中";
		}
		else if (WeatherSlider.value == 2f)
		{
			WeatherScaleText.text = "大";
		}
	}

	public void ConfirmWeather()
	{
		BtnSound();
		if (WeatherSlider == null || SkyManager.Instance == null)
			return;

		int scale = 0;
		if (WeatherSlider.value == 0f)
		{
			scale = 4;
		}
		else if (WeatherSlider.value == 1f)
		{
			scale = 7;
		}
		else if (WeatherSlider.value == 2f)
		{
			scale = 10;
		}
		switch (SelectedWeather)
		{
		case WeatherType.Clear:
			SkyManager.Instance.ClearAllWeather(isDirect: false);
			break;
		case WeatherType.Rain:
			SkyManager.Instance.SetRainScale(scale, isDirect: false);
			break;
		case WeatherType.Thunder:
			SkyManager.Instance.SetRainScale(10, isDirect: false);
			SkyManager.Instance.IsThunder = true;
			break;
		case WeatherType.Snow:
			SkyManager.Instance.SetSnowScale(scale, isDirect: false);
			break;
		case WeatherType.Hail:
			SkyManager.Instance.SetHailScale(scale, isDirect: false);
			break;
		case WeatherType.Wind:
			break;
		}
	}

	public void WindScaleChange()
	{
		if (WindSlider == null || SkyManager.Instance == null)
			return;
		if (WindScaleText != null)
			WindScaleText.text = WindSlider.value.ToString();
		SkyManager.Instance.SetWindScale((int)WindSlider.value);
	}

	private void RefreshWeatherBox(WeatherType type)
	{
		SelectedWeather = type;
		if (NormalSprite.Instance == null || WeatherBoxList == null || WeatherBoxList.Count < 5)
			return;
		for (int i = 0; i < WeatherBoxList.Count; i++)
		{
			if (WeatherBoxList[i] != null)
				WeatherBoxList[i].sprite = NormalSprite.Instance.CheckBox2;
		}
		switch (SelectedWeather)
		{
		case WeatherType.Clear:
			if (WeatherBoxList[0] != null) WeatherBoxList[0].sprite = NormalSprite.Instance.CheckBoxYes2;
			break;
		case WeatherType.Rain:
			if (WeatherBoxList[1] != null) WeatherBoxList[1].sprite = NormalSprite.Instance.CheckBoxYes2;
			break;
		case WeatherType.Thunder:
			if (WeatherBoxList[4] != null) WeatherBoxList[4].sprite = NormalSprite.Instance.CheckBoxYes2;
			break;
		case WeatherType.Snow:
			if (WeatherBoxList[2] != null) WeatherBoxList[2].sprite = NormalSprite.Instance.CheckBoxYes2;
			break;
		case WeatherType.Hail:
			if (WeatherBoxList[3] != null) WeatherBoxList[3].sprite = NormalSprite.Instance.CheckBoxYes2;
			break;
		case WeatherType.Wind:
			break;
		}
	}

	public void AddGridSelection(GridSelector selector)
	{
		if (selector == null || selector.grid == null)
			return;

		if (!gridSelectors.Contains(selector))
		{
			gridSelectors.Add(selector);
			if (SelectedGridText != null)
				SelectedGridText.text = "已选中" + gridSelectors.Count + "个格子";
			if (SelectedGridText2 != null)
				SelectedGridText2.text = "已选中" + gridSelectors.Count + "个格子";
		}
	}

	public void RemoveGridSelection(GridSelector selector)
	{
		if (gridSelectors.Remove(selector))
		{
			if (SelectedGridText != null)
				SelectedGridText.text = "已选中" + gridSelectors.Count + "个格子";
			if (SelectedGridText2 != null)
				SelectedGridText2.text = "已选中" + gridSelectors.Count + "个格子";
		}
	}

	public void SelectorMouseDown(GridSelector selector)
	{
		LastSelector = selector != null && selector.grid != null
			? selector
			: null;
	}

	public void CancelSelectorDrag()
	{
		LastSelector = null;
	}

	public void SelectorMouseUp()
	{
		GridSelector originSelector = LastSelector;
		LastSelector = null;

		if (originSelector == null ||
			originSelector.grid == null ||
			MapManager.Instance == null)
		{
			return;
		}

		// Releasing a drag outside the map produces no target grid.
		// Treat that as a cancelled selection instead of dereferencing null.
		Grid targetGrid = MapManager.Instance.GetGridPointByMouse();
		if (targetGrid == null)
			return;

		Vector2Int point = originSelector.grid.Point;
		Vector2Int point2 = targetGrid.Point;
		MapBase originMap = MapManager.Instance.GetCurrMap(originSelector.grid.Position);
		MapBase targetMap = MapManager.Instance.GetCurrMap(targetGrid.Position);

		if (originMap == null || targetMap == null || originMap != targetMap)
			return;

		int minX = Mathf.Min(point.x, point2.x);
		int maxX = Mathf.Max(point.x, point2.x);
		int minY = Mathf.Min(point.y, point2.y);
		int maxY = Mathf.Max(point.y, point2.y);

		List<GridSelector> selectors = originMap.GetGridSelector();
		if (selectors == null)
			return;

		bool selecting = gridSelectors.Contains(originSelector);
		for (int i = 0; i < selectors.Count; i++)
		{
			GridSelector selector = selectors[i];
			if (selector == null || selector.grid == null)
				continue;

			Vector2Int gridPoint = selector.grid.Point;
			if (gridPoint.x < minX || gridPoint.x > maxX ||
				gridPoint.y < minY || gridPoint.y > maxY)
			{
				continue;
			}

			if (selecting)
				selector.SelectThis();
			else
				selector.CancelSelect();
		}
	}

	public void SelectCard(PlantType plantType, ZombieType zombieType)
	{
		if (plantType != PlantType.Nope && PlantManager.Instance != null)
		{
			if (PlantManager.Instance.IsZombiePlant(plantType))
			{
				SelectedZombiePlantType = plantType;
				SelectedZombieType = ZombieType.Nope;
				if (SelectedZombieText != null)
					SelectedZombieText.text = PlantManager.Instance.GetPlantName(plantType);
			}
			else
			{
				SelectedPlantType = plantType;
				if (SelectedPlantText != null)
					SelectedPlantText.text = PlantManager.Instance.GetPlantName(plantType);
			}
		}
		if (zombieType != ZombieType.Nope && ZombieManager.Instance != null)
		{
			SelectedZombieType = zombieType;
			if (SelectedZombieText != null)
				SelectedZombieText.text = ZombieManager.Instance.GetZombieName(zombieType);
		}
	}

	public void LeftLadderBtnEvent()
	{
		PruneGridSelections();
		for (int i = 0; i < gridSelectors.Count; i++)
		{
			Grid grid = gridSelectors[i].grid;
			grid.SetLadder(isLeft: true, !grid.HaveLeftLadder);
		}
	}

	public void RightLadderBtnEvent()
	{
		PruneGridSelections();
		for (int i = 0; i < gridSelectors.Count; i++)
		{
			Grid grid = gridSelectors[i].grid;
			grid.SetLadder(isLeft: false, !grid.HaveRightLadder);
		}
	}

	public void TombBtnEvent()
	{
		PruneGridSelections();
		for (int i = 0; i < gridSelectors.Count; i++)
		{
			Grid grid = gridSelectors[i].grid;
			grid.HaveGraveStone = !grid.HaveGraveStone;
		}
	}

	public void CraterBtnEvent()
	{
		PruneGridSelections();
		for (int i = 0; i < gridSelectors.Count; i++)
		{
			Grid grid = gridSelectors[i].grid;
			grid.HaveCrater = !grid.HaveCrater;
		}
	}

	public void ClearPlantBtnEvent()
	{
		PruneGridSelections();
		for (int i = 0; i < gridSelectors.Count; i++)
		{
			Grid grid = gridSelectors[i].grid;
			if (grid.CurrPlantBase != null)
			{
				if (grid.CurrPlantBase.ProtectPlant != null)
				{
					grid.CurrPlantBase.ProtectPlant.Dead();
				}
				grid.CurrPlantBase.Dead();
			}
		}
	}

	public void ClearGridBtnEvent()
	{
		BtnSound();
		PruneGridSelections();
		List<GridSelector> list = new List<GridSelector>(gridSelectors);
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] != null)
				list[i].CancelSelect();
		}
	}

	public void ChoosePlantBtnEvent()
	{
		if (SeedChooser.Instance != null)
			SeedChooser.Instance.OpenForCreate();
	}

	public void PlacePlantBtnEvent()
	{
		PlacePlant(SelectedPlantType);
	}

	private void PlacePlant(PlantType type)
	{
		if (PlantManager.Instance == null || seedBankCommandContext == null)
			return;

		for (int i = 0; i < gridSelectors.Count; i++)
		{
			GridSelector selector = gridSelectors[i];
			Grid grid = selector != null ? selector.grid : null;
			if (grid == null)
			{
				continue;
			}
			PlantBase newPlant = PlantManager.Instance.GetNewPlant(type);
			if (newPlant != null)
			{
				bool placed =
					seedBankCommandContext.CheckPlant(newPlant, grid, -2, null) &&
					seedBankCommandContext.PlantConfirm(newPlant, grid, -2, 3, null);

				if (!placed && newPlant != null)
					Object.Destroy(newPlant.gameObject);
			}
		}
	}

	public void ChooseZombieBtnEvent()
	{
		if (ZombieChooser.Instance != null)
			ZombieChooser.Instance.OpenForCreate();
	}

	public void PlaceZombieBtnEvent()
	{
		if (SelectedZombieType != ZombieType.Nope)
		{
			if (ZombieManager.Instance == null)
				return;

			for (int i = 0; i < gridSelectors.Count; i++)
			{
				GridSelector selector = gridSelectors[i];
				Grid grid = selector != null ? selector.grid : null;
				if (grid != null)
				{
					ZombieManager.Instance.UpdateZombie(SelectedZombieType, grid.Position);
				}
			}
		}
		else if (SelectedZombiePlantType != PlantType.Nope)
		{
			PlacePlant(SelectedZombiePlantType);
		}
	}

	public void SelectPlant(Grid grid)
	{
		if (grid == null || PlantManager.Instance == null)
			return;

		PlantBase plantBase = null;
		if (grid.CurrPlantBase != null)
		{
			if (SelectedPlant == null || SelectedPlant.currGrid != grid)
			{
				plantBase = grid.CurrPlantBase;
			}
			else if (SelectedPlant == grid.CurrPlantBase)
			{
				if (grid.CurrPlantBase.CarryPlant != null)
				{
					plantBase = grid.CurrPlantBase.CarryPlant;
				}
				else if (grid.CurrPlantBase.ProtectPlant != null)
				{
					plantBase = grid.CurrPlantBase.ProtectPlant;
				}
			}
			else if (SelectedPlant == grid.CurrPlantBase.CarryPlant)
			{
				plantBase = ((!(grid.CurrPlantBase.ProtectPlant != null)) ? grid.CurrPlantBase : grid.CurrPlantBase.ProtectPlant);
			}
			else if (SelectedPlant == grid.CurrPlantBase.ProtectPlant)
			{
				plantBase = grid.CurrPlantBase;
			}
		}
		if (plantBase != null)
		{
			SelectedPlant = plantBase;
			if (EntityNameText != null)
				EntityNameText.text = PlantManager.Instance.GetPlantName(SelectedPlant.GetPlantType());
			if (EntityHpText != null)
				EntityHpText.text = SelectedPlant.Hp.ToString();
		}
	}

	public void SelectZombie(Grid grid, Vector2 ClickedPos)
	{
		if (grid == null || ZombieManager.Instance == null)
			return;

		ZombieBase zombieBase = null;
		ZombieBase zombieByLineMinDisNoDir = ZombieManager.Instance.GetZombieByLineMinDisNoDir(grid.Point.y, ClickedPos, getHyp: false);
		ZombieBase zombieByLineMinDisNoDir2 = ZombieManager.Instance.GetZombieByLineMinDisNoDir(grid.Point.y, ClickedPos, getHyp: true);
		if (zombieByLineMinDisNoDir != null)
		{
			zombieBase = ((!(zombieByLineMinDisNoDir2 != null)) ? zombieByLineMinDisNoDir : ((!(Mathf.Abs(zombieByLineMinDisNoDir.transform.position.x - ClickedPos.x) < Mathf.Abs(zombieByLineMinDisNoDir2.transform.position.x - ClickedPos.x))) ? zombieByLineMinDisNoDir2 : zombieByLineMinDisNoDir));
		}
		else if (zombieByLineMinDisNoDir2 != null)
		{
			zombieBase = zombieByLineMinDisNoDir2;
		}
		if (zombieBase != null && Vector2.Distance(zombieBase.transform.position, ClickedPos) < 1.5f)
		{
			SelectedZombie = zombieBase;
			if (EntityNameText != null)
				EntityNameText.text = ZombieManager.Instance.GetZombieName(SelectedZombie.zombieType);
			if (EntityHpText != null)
				EntityHpText.text = SelectedZombie.Hp.ToString();
		}
	}

	public void ChangeHp(PlantBase plant, ZombieBase zombie)
	{
		if (EntityHpText == null)
			return;

		int num = -10000;
		if (plant != null && plant == SelectedPlant)
		{
			num = (int)SelectedPlant.Hp;
		}
		else if (zombie != null && zombie == SelectedZombie)
		{
			num = SelectedZombie.Hp;
		}
		if (num > -10000)
		{
			if (num < 0)
			{
				num = 0;
			}
			EntityHpText.text = num.ToString();
		}
	}

	public void PlantDeadEvent(PlantBase plant)
	{
		if (plant == SelectedPlant)
		{
			if (EntityNameText != null) EntityNameText.text = "未选中植物";
			if (EntityHpText != null) EntityHpText.text = "???";
			SelectedPlant = null;
		}
	}

	public void ZombieDeadEvent(ZombieBase zombie)
	{
		if (zombie == SelectedZombie)
		{
			if (EntityNameText != null) EntityNameText.text = "未选中僵尸";
			if (EntityHpText != null) EntityHpText.text = "???";
			SelectedZombie = null;
		}
	}

	public void ChangeHpBtnEvent()
	{
		if (EntityHpInput != null && int.TryParse(EntityHpInput.text, out var result))
		{
			if (SelectedPlant != null)
			{
				SelectedPlant.CustomHp(result);
			}
			if (SelectedZombie != null)
			{
				SelectedZombie.CustomHp(result);
			}
		}
	}

	public void HypnoBtnEvent()
	{
		if (SelectedPlant != null)
		{
			SelectedPlant.Hypno();
		}
		if (SelectedZombie != null)
		{
			SelectedZombie.Hypno();
		}
	}

	public void DizzyBtnEvent()
	{
		if (SelectedPlant != null)
		{
			SelectedPlant.Dizzy(4);
		}
		if (SelectedZombie != null)
		{
			SelectedZombie.Dizzy(4);
		}
	}

	public void IceBtnEvent()
	{
		if (SelectedPlant != null)
		{
			SelectedPlant.Ice();
		}
		if (SelectedZombie != null)
		{
			SelectedZombie.Ice();
		}
	}

	public void ButterBtnEvent()
	{
		if (SelectedPlant != null)
		{
			SelectedPlant.Butter();
		}
		if (SelectedZombie != null)
		{
			SelectedZombie.Butter();
		}
	}

	public void SpeedSliderEvent()
	{
		if (SpeedSlider == null)
			return;

		int num = (int)SpeedSlider.value;
		float speed = 1f;
		switch (num)
		{
		case 0:
			speed = 0.2f;
			break;
		case 1:
			speed = 0.5f;
			break;
		case 3:
			speed = 1.5f;
			break;
		case 4:
			speed = 2f;
			break;
		case 5:
			speed = 5f;
			break;
		case 6:
			speed = 10f;
			break;
		}
		if (EntitySpeedText != null)
			EntitySpeedText.text = speed + "x";
		if (SelectedPlant != null)
		{
			SelectedPlant.CustomSpeed(speed);
		}
		if (SelectedZombie != null)
		{
			SelectedZombie.CustomSpeed(speed);
		}
	}

	public void AttackSliderEvent()
	{
		if (AttackSlider == null)
			return;

		int num = (int)AttackSlider.value;
		float value = 1f;
		switch (num)
		{
		case 0:
			value = 0f;
			break;
		case 1:
			value = 0.2f;
			break;
		case 2:
			value = 0.5f;
			break;
		case 4:
			value = 2f;
			break;
		case 5:
			value = 5f;
			break;
		case 6:
			value = 10f;
			break;
		case 7:
			value = 20f;
			break;
		case 8:
			value = 50f;
			break;
		}
		if (EntityAttackText != null)
			EntityAttackText.text = value + "x";
		if (SelectedPlant != null)
		{
			SelectedPlant.CustomAttack(value);
		}
		if (SelectedZombie != null)
		{
			SelectedZombie.CustomAttack(value);
		}
	}

	public void CustomSaveClose()
	{
		if (CustomScence.Instance == null ||
			CustomScence.Instance.mapPanel == null ||
			CustomScence.Instance.mapPanel.CurrMapSave == null)
		{
			Debug.LogError("[CreatePanel] Cannot save custom map because its editor state is missing.");
			return;
		}

		BtnSound();
		CustomMapSave currMapSave = CustomScence.Instance.mapPanel.CurrMapSave;
		currMapSave.MapName = MapNameInput != null ? MapNameInput.text : currMapSave.MapName;
		currMapSave.MapBrief = MapBriefInput != null ? MapBriefInput.text : currMapSave.MapBrief;
		if (currMapSave.tileTypes != null)
			currMapSave.tileTypes.Clear();

		if (!CustomScence.Instance.mapPanel.SaveCurrMap())
		{
			Debug.LogError("[CreatePanel] Custom map save failed; keeping the editor open so the user can retry.");
			return;
		}

		if (LVManager.Instance != null)
			LVManager.Instance.QuitBattleGame(StartScenceAnim: false);
		CustomScence.Instance.OpenInit();
		if (CameraControl.Instance != null)
			CameraControl.Instance.SetPosition(new Vector2(-25f, -80f));
	}

	public void SetNopeGrid()
	{
		BtnSound();
		for (int i = 0; i < gridSelectors.Count; i++)
		{
			GridSelector selector = gridSelectors[i];
			Grid grid = selector != null ? selector.grid : null;
			if (grid != null && grid.customTile != null)
				grid.customTile.SetType(TileType.Nope, grid);
		}
	}

	public void SetGrassGrid()
	{
		BtnSound();
		for (int i = 0; i < gridSelectors.Count; i++)
		{
			GridSelector selector = gridSelectors[i];
			Grid grid = selector != null ? selector.grid : null;
			if (grid != null && grid.customTile != null)
				grid.customTile.SetType(TileType.Grass, grid);
		}
	}

	public void SetWaterGrid()
	{
		BtnSound();
		for (int i = 0; i < gridSelectors.Count; i++)
		{
			GridSelector selector = gridSelectors[i];
			Grid grid = selector != null ? selector.grid : null;
			if (grid != null && grid.customTile != null)
				grid.customTile.SetType(TileType.Water, grid);
		}
	}

	public void SetStoneGrid()
	{
		BtnSound();
		for (int i = 0; i < gridSelectors.Count; i++)
		{
			GridSelector selector = gridSelectors[i];
			Grid grid = selector != null ? selector.grid : null;
			if (grid != null && grid.customTile != null)
				grid.customTile.SetType(TileType.Stone, grid);
		}
	}

	public void ChangeHouseTypeBtn()
	{
		BtnSound();
		if (!TryGetCustomMapEditor(out CustomMapSave save, out MapBase map)) return;
		save.HouseType = map.ChangeDecoration(0);
		if (HouseTypeText != null) HouseTypeText.text = (save.HouseType + 1).ToString();
	}

	public void ChangeFenceTypeBtn()
	{
		BtnSound();
		if (!TryGetCustomMapEditor(out CustomMapSave save, out MapBase map)) return;
		save.FenceType = map.ChangeDecoration(1);
		if (FenceTypeText != null) FenceTypeText.text = (save.FenceType + 1).ToString();
	}

	public void ChangeFenceBackTypeBtn()
	{
		BtnSound();
		if (!TryGetCustomMapEditor(out CustomMapSave save, out MapBase map)) return;
		save.FenceBackType = map.ChangeDecoration(2);
		if (FenceBackTypeText != null) FenceBackTypeText.text = (save.FenceBackType + 1).ToString();
	}

	private void BtnSound()
	{
		if (AudioManager.Instance == null ||
			GameManager.Instance == null ||
			GameManager.Instance.AudioConf == null)
		{
			return;
		}

		AudioClip clip = Random.Range(0, 2) == 1
			? GameManager.Instance.AudioConf.Tap
			: GameManager.Instance.AudioConf.Tap2;

		if (clip != null)
			AudioManager.Instance.PlayEFAudio(
				clip,
				base.transform.position,
				isAll: true
			);
	}
}
