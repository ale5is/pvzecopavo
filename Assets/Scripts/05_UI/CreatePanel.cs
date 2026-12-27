using System.Collections.Generic;
using System.Linq;
using SaveClass;
using UnityEngine;
using UnityEngine.UI;

public partial class CreatePanel : MonoBehaviour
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
}
