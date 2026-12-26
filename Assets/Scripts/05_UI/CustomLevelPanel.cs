using System.Collections.Generic;
using System.IO;
using System.Linq;
using SaveClass;
using UnityEngine;
using UnityEngine.UI;

public class CustomLevelPanel : MonoBehaviour
{
	private ICustomLevelPanelView view;

	private ICustomLevelPanelView View => view != null ? view : ResolveView();

	private Transform ListContent => View?.ListContent;
	private Transform MapList => View?.MapList;
	private Transform MapListContent => View?.MapListContent;
	private Text LvNameText => View?.LvNameText;
	private Text ThemeText => View?.ThemeText;
	private Text MapText1 => View?.MapText1;
	private Text MapText2 => View?.MapText2;
	private Text MapText3 => View?.MapText3;
	private Text LvTypeText => View?.LvTypeText;
	private Text BriefText => View?.BriefText;
	private Image MapPreview => View?.MapPreview;
	private GameObject OptionPrefab => View?.OptionPrefab;

	public CustomLevelSave CurrLvSave;

	private int ClickedMap;

	private LVType currLvType;

	private MapSeries currMapSeries;

	private List<MapType> LvMapTypes = new List<MapType>();

	private List<CustomMapSave> LvCustomMaps = new List<CustomMapSave>();

	private List<CustomSaveOption> lvSaveOptions = new List<CustomSaveOption>();

	private List<CustomSaveOption> mapSaveOptions = new List<CustomSaveOption>();

	private void Awake()
	{
		ResolveView();
	}

	private ICustomLevelPanelView ResolveView()
	{
		ICustomLevelPanelView[] providers = GetComponents<MonoBehaviour>()
			.OfType<ICustomLevelPanelView>().ToArray();
		if (providers.Length == 1)
			view = providers[0];
		else
			Debug.LogError("[CustomLevelPanel] Expected exactly one same-object view provider.", this);
		return view;
	}

	private void Start()
	{
		currMapSeries = MapSeries.Yard;

		if (ThemeText != null && MapManager.Instance != null)
			ThemeText.text = MapManager.Instance.MapSeriesName(currMapSeries);

		if (LvTypeText != null && LVManager.Instance != null)
			LvTypeText.text = LVManager.Instance.LvTypeName(currLvType);

		LoadMapOptionName();
		LoadPreviewImage();
	}

	public void OpenInit()
	{
		base.transform.localScale = Vector3.one;
		ClearOption();
		LoadOption();
	}

	public void CloseBtn()
	{
		BtnSound();
		base.transform.localScale = Vector3.zero;
	}

	private void LoadOption()
	{
		if (GameManager.Instance == null ||
			ListContent == null ||
			OptionPrefab == null)
		{
			Debug.LogError("[CustomLevelPanel] Cannot load custom levels: required UI or save service is missing.");
			return;
		}

		List<CustomLevelSave> list = GameManager.Instance.LoadCustomLevelFile();
		if (list == null)
			return;

		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] == null)
				continue;

			GameObject optionObject = Object.Instantiate(OptionPrefab);
			CustomSaveOption component = optionObject != null
				? optionObject.GetComponent<CustomSaveOption>()
				: null;
			if (component == null)
			{
				if (optionObject != null)
					Object.Destroy(optionObject);
				Debug.LogError("[CustomLevelPanel] Option prefab is missing CustomSaveOption.");
				continue;
			}

			component.CreateInit(list[i]);
			component.transform.SetParent(ListContent, false);
			lvSaveOptions.Add(component);
		}

		if (lvSaveOptions.Count > 0 && lvSaveOptions[0] != null)
			lvSaveOptions[0].BtnEvent();

		RectTransform contentRect = ListContent.GetComponent<RectTransform>();
		if (contentRect != null)
			contentRect.sizeDelta = new Vector2(0f, 180f * lvSaveOptions.Count);
	}

	private void ClearOption()
	{
		for (int i = 0; i < lvSaveOptions.Count; i++)
		{
			if (lvSaveOptions[i] != null)
				Object.Destroy(lvSaveOptions[i].gameObject);
		}
		lvSaveOptions.Clear();

		if (ListContent != null)
		{
			RectTransform contentRect = ListContent.GetComponent<RectTransform>();
			if (contentRect != null)
				contentRect.sizeDelta = new Vector2(0f, 20f);
		}
	}

	public void CreateNewBtnEvent()
	{
		BtnSound();
		if (GameManager.Instance == null)
			return;

		GameManager.Instance.CreateNewCustomLv();
		ClearOption();
		LoadOption();
	}

	public void ChangeThemeBtnEvent()
	{
		BtnSound();
		if (LvMapTypes == null) LvMapTypes = new List<MapType>();
		if (LvCustomMaps == null) LvCustomMaps = new List<CustomMapSave>();
		LvMapTypes.Clear();
		LvCustomMaps.Clear();
		if (currMapSeries == MapSeries.Yard)
		{
			LvMapTypes.Add(MapType.FrontSwamp);
			currMapSeries = MapSeries.Swamp;
		}
		else if (currMapSeries == MapSeries.Swamp)
		{
			currMapSeries = MapSeries.CustomYard;
		}
		else if (currMapSeries == MapSeries.CustomYard)
		{
			LvMapTypes.Add(MapType.FrontYard);
			currMapSeries = MapSeries.Yard;
		}
		LoadPreviewImage();
		if (ThemeText != null && MapManager.Instance != null)
			ThemeText.text = MapManager.Instance.MapSeriesName(currMapSeries);
		LoadMapOptionName();
	}

	public void ChangeLvTypeBtnEvent()
	{
		BtnSound();
		if (currLvType == LVType.Normal)
		{
			currLvType = LVType.IZombie;
		}
		else if (currLvType == LVType.IZombie)
		{
			currLvType = LVType.VaseBreaker;
		}
		else if (currLvType == LVType.VaseBreaker)
		{
			currLvType = LVType.Normal;
		}
		if (LvTypeText != null && LVManager.Instance != null)
			LvTypeText.text = LVManager.Instance.LvTypeName(currLvType);
	}

	public void EditBtnEvent()
	{
		if (MapManager.Instance == null ||
			CameraControl.Instance == null ||
			SkyManager.Instance == null ||
			CreatePanel.Instance == null ||
			CustomScence.Instance == null ||
			CustomScence.Instance.mapPanel == null ||
			GameManager.Instance == null ||
			GameManager.Instance.GameConf == null ||
			GameManager.Instance.GameConf.CustomTile == null ||
			GameManager.Instance.GameConf.CustomTile.GetComponent<CustomTile>() == null)
		{
			Debug.LogError("[CustomLevelPanel] Cannot open the custom editor: required gameplay services or tile prefab are missing.");
			return;
		}

		int selectedSlot = ClickedMap - 1;
		CustomMapSave selectedMap =
			LvCustomMaps != null &&
			selectedSlot >= 0 &&
			selectedSlot < LvCustomMaps.Count
				? LvCustomMaps[selectedSlot]
				: null;

		// Older custom-level saves did not persist the custom-map filename.
		// Recover that legacy reference only when exactly one custom map exists;
		// never silently open another slot's map and risk overwriting it.
		bool hasLegacyMapReferences =
			CurrLvSave != null &&
			(CurrLvSave.customMapFiles == null ||
			 CurrLvSave.customMapFiles.Count == 0);

		if (selectedMap == null &&
			hasLegacyMapReferences &&
			LvCustomMaps != null)
		{
			CustomMapSave onlyAvailableMap = null;
			int availableMapCount = 0;

			for (int i = 0; i < LvCustomMaps.Count; i++)
			{
				if (LvCustomMaps[i] == null)
					continue;

				availableMapCount++;
				onlyAvailableMap = LvCustomMaps[i];
				if (availableMapCount > 1)
					break;
			}

			if (availableMapCount == 1)
				selectedMap = onlyAvailableMap;
		}

		if (selectedMap == null)
		{
			Debug.LogWarning(
				"[CustomLevelPanel] The selected slot has no resolvable custom map. " +
				"Choose the correct map again before opening the editor."
			);
			return;
		}

		int editorVertical = Mathf.Clamp(selectedMap.VerticalNum, 5, 7);
		int editorHorizontal = Mathf.Clamp(selectedMap.HorizontalNum, 9, 11);

		CustomScence.Instance.mapPanel.CurrMapSave = selectedMap;

		// The editor operates on one map at index zero. Clear stale preview maps
		// from a previous editor session before creating the selected custom yard.
		MapManager.Instance.ResetScence();
		MapManager.Instance.CreateMap(new List<MapType> { MapType.CustomYard });
		if (MapManager.Instance.mapList == null ||
			MapManager.Instance.mapList.Count == 0 ||
			MapManager.Instance.mapList[0] == null)
		{
			Debug.LogError("[CustomLevelPanel] Custom yard map could not be created.");
			return;
		}

		MapBase editorMap = MapManager.Instance.mapList[0];
		editorMap.CustomMapEditInit(
			editorVertical,
			editorHorizontal,
			selectedMap
		);

		if (editorMap.GridList == null ||
			editorMap.GridList.Count != editorVertical * editorHorizontal)
		{
			Debug.LogError("[CustomLevelPanel] Custom map grid initialization failed.");
			MapManager.Instance.ResetScence();
			return;
		}

		for (int i = 0; i < editorMap.GridList.Count; i++)
		{
			if (editorMap.GridList[i] == null ||
				editorMap.GridList[i].customTile == null)
			{
				Debug.LogError("[CustomLevelPanel] Custom map tile initialization failed.");
				MapManager.Instance.ResetScence();
				return;
			}
		}

		CloseBtn();
		CameraControl.Instance.SetPosition(new Vector2(-3.5f, 0f));
		SkyManager.Instance.DirectSetTime(480);
		CreatePanel.Instance.OpenCustomMode();
	}

	public void DeleteBtnEvent()
	{
		BtnSound();
		CustomLevelSave target = CurrLvSave;
		if (target == null ||
			UIManager.Instance == null ||
			UIManager.Instance.ConfirmPanelPresentation == null)
		{
			return;
		}

		UIManager.Instance.ConfirmPanelPresentation.InitEvent(() =>
		{
			if (AudioManager.Instance != null &&
				GameManager.Instance != null &&
				GameManager.Instance.AudioConf != null)
			{
				AudioManager.Instance.PlayEFAudio(
					GameManager.Instance.AudioConf.ButtonClick,
					base.transform.position,
					isAll: true
				);
			}

			DeleteConfirm(target);
		}, "确定删除该关卡？", target.LvName, "*删除后将不可恢复*");
	}

	private void DeleteConfirm(CustomLevelSave target)
    {
        if (target == null ||
            GameManager.Instance == null ||
            !GameManager.Instance.DeleteCustomLevelFile(target))
        {
            Debug.LogWarning("[CustomLevelPanel] The custom level could not be deleted from the managed content folder.");
            return;
        }

        if (CurrLvSave == target)
            CurrLvSave = null;
        ClearOption();
        LoadOption();
    }

	public void Map1Btn()
	{
		BtnSound();
		ClickedMap = 1;
		OpenMapList();
	}

	public void Map2Btn()
	{
		BtnSound();
		ClickedMap = 2;
		OpenMapList();
	}

	public void Map3Btn()
	{
		BtnSound();
		ClickedMap = 3;
		OpenMapList();
	}

	private CustomSaveOption AddMapOption(
		MapType type,
		CustomMapSave save,
		string brief)
	{
		if (OptionPrefab == null || MapListContent == null)
			return null;

		GameObject optionObject = Object.Instantiate(OptionPrefab);
		CustomSaveOption option = optionObject != null
			? optionObject.GetComponent<CustomSaveOption>()
			: null;
		if (option == null)
		{
			if (optionObject != null)
				Object.Destroy(optionObject);
			Debug.LogError("[CustomLevelPanel] Map option prefab is missing CustomSaveOption.");
			return null;
		}

		option.CreateInit(type, save, brief);
		option.transform.SetParent(MapListContent, false);
		mapSaveOptions.Add(option);
		return option;
	}

	public void OpenMapList()
	{
		if (MapList == null || MapListContent == null || OptionPrefab == null)
			return;

		MapList.transform.localScale = Vector3.one;
		for (int i = 0; i < mapSaveOptions.Count; i++)
		{
			if (mapSaveOptions[i] != null)
				Object.Destroy(mapSaveOptions[i].gameObject);
		}
		mapSaveOptions.Clear();

		RectTransform contentRect = MapListContent.GetComponent<RectTransform>();
		if (contentRect != null)
			contentRect.sizeDelta = new Vector2(0f, 20f);

		switch (currMapSeries)
		{
			case MapSeries.Yard:
				AddMapOption(MapType.FrontYard, null, "原版前院地图");
				AddMapOption(MapType.BackYard, null, "原版泳池地图");
				AddMapOption(MapType.Roof, null, "原版屋顶地图");
				break;

			case MapSeries.Swamp:
				AddMapOption(MapType.FrontSwamp, null, "沼泽前院地图");
				AddMapOption(MapType.BackSwamp, null, "沼泽后院地图");
				break;

			case MapSeries.CustomYard:
				if (GameManager.Instance == null)
					break;

				List<CustomMapSave> maps = GameManager.Instance.LoadCustomMapFile();
				if (maps == null)
					break;

				for (int i = 0; i < maps.Count; i++)
				{
					if (maps[i] != null && maps[i].mapType == MapType.CustomYard)
						AddMapOption(MapType.CustomYard, maps[i], string.Empty);
				}
				break;
		}

		if (contentRect != null)
			contentRect.sizeDelta = new Vector2(0f, 180f * mapSaveOptions.Count);

		if (mapSaveOptions.Count == 0)
		{
			MapList.transform.localScale = Vector3.zero;
			BtnSound();
		}
	}
	public void MapSelect(MapType type)
	{
		if (ClickedMap < 1 || ClickedMap > 3)
			return;

		if (LvMapTypes == null)
			LvMapTypes = new List<MapType>();
		if (LvCustomMaps == null)
			LvCustomMaps = new List<CustomMapSave>();
		while (LvCustomMaps.Count < LvMapTypes.Count)
			LvCustomMaps.Add(null);

		int slot = ClickedMap - 1;
		// mapTypes is a compact runtime list; do not silently put slot 3 into
		// slot 2 when the user has not selected the preceding map slots.
		if (slot > LvMapTypes.Count)
		{
			Debug.LogWarning("[CustomLevelPanel] Select the previous map slots first.");
			return;
		}

		if (LvMapTypes.Contains(type) &&
			(slot >= LvMapTypes.Count || LvMapTypes[slot] != type))
		{
			return;
		}

		if (slot == LvMapTypes.Count)
		{
			LvMapTypes.Add(type);
			LvCustomMaps.Add(null);
		}
		else
		{
			LvMapTypes[slot] = type;
			while (LvCustomMaps.Count <= slot)
				LvCustomMaps.Add(null);
			LvCustomMaps[slot] = null;
		}

		LoadMapOptionName();
		if (MapList != null)
			MapList.transform.localScale = Vector3.zero;
	}

	public void MapSelect(CustomMapSave save)
	{
		if (save == null || ClickedMap < 1 || ClickedMap > 3)
			return;

		if (LvMapTypes == null)
			LvMapTypes = new List<MapType>();
		if (LvCustomMaps == null)
			LvCustomMaps = new List<CustomMapSave>();

		int slot = ClickedMap - 1;
		if (slot > LvMapTypes.Count)
		{
			Debug.LogWarning("[CustomLevelPanel] Select the previous map slots first.");
			return;
		}

		if (LvCustomMaps.Contains(save) &&
			(slot >= LvCustomMaps.Count || LvCustomMaps[slot] != save))
		{
			return;
		}

		if (slot == LvMapTypes.Count)
		{
			LvMapTypes.Add(save.mapType);
			LvCustomMaps.Add(save);
		}
		else
		{
			LvMapTypes[slot] = save.mapType;
			while (LvCustomMaps.Count <= slot)
				LvCustomMaps.Add(null);
			LvCustomMaps[slot] = save;
		}

		LoadMapOptionName();
		if (MapList != null)
			MapList.transform.localScale = Vector3.zero;
	}

	public void LoadMapOptionName()
	{
		if (MapText1 != null) MapText1.text = "无地图";
		if (MapText2 != null) MapText2.text = "无地图";
		if (MapText3 != null) MapText3.text = "无地图";

		if (LvMapTypes == null || MapManager.Instance == null)
			return;
		for (int i = 0; i < LvMapTypes.Count && i != 3; i++)
		{
			string text = "无地图";
			if (LvMapTypes[i] == MapType.CustomYard)
			{
				if (LvCustomMaps != null &&
					LvCustomMaps.Count > i &&
					LvCustomMaps[i] != null)
				{
					text = LvCustomMaps[i].MapName;
				}
			}
			else
			{
				text = MapManager.Instance.MapTypeName(LvMapTypes[i]);
			}
			switch (i)
			{
			case 0:
				if (MapText1 != null) MapText1.text = text;
				break;
			case 1:
				if (MapText2 != null) MapText2.text = text;
				break;
			case 2:
				if (MapText3 != null) MapText3.text = text;
				break;
			}
		}
	}

	public void LoadPreviewImage()
	{
		if (MapPreview == null || NormalSprite.Instance == null)
			return;

		Sprite sprite = NormalSprite.Instance.CustomYard;
		switch (currMapSeries)
		{
		case MapSeries.Yard:
			sprite = NormalSprite.Instance.YardDay;
			break;
		case MapSeries.Swamp:
			sprite = NormalSprite.Instance.SwampDay;
			break;
		case MapSeries.CustomYard:
			sprite = NormalSprite.Instance.CustomYard;
			break;
		}
		MapPreview.sprite = sprite;
	}

	public void ClearSelectedMap()
	{
		BtnSound();
		LvMapTypes.Clear();
		LvCustomMaps.Clear();
		LoadMapOptionName();
	}

	public void SaveCurrMap()
	{
		if (CurrLvSave == null || GameManager.Instance == null)
		{
			Debug.LogWarning("[CustomLevelPanel] Cannot save because no custom level is selected.");
			return;
		}

		CurrLvSave.LvName = LvNameText != null
			? LvNameText.text
			: CurrLvSave.LvName;
		CurrLvSave.LvBrief = BriefText != null
			? BriefText.text
			: CurrLvSave.LvBrief;
		CurrLvSave.lVType = currLvType;
		CurrLvSave.series = currMapSeries;
		CurrLvSave.mapTypes = LvMapTypes != null
			? new List<MapType>(LvMapTypes)
			: new List<MapType>();

		List<string> previousCustomMapFiles =
			CurrLvSave.customMapFiles != null
				? new List<string>(CurrLvSave.customMapFiles)
				: new List<string>();

		CurrLvSave.customMapFiles = new List<string>();
		for (int i = 0; i < CurrLvSave.mapTypes.Count; i++)
		{
			string fileName = string.Empty;
			if (CurrLvSave.mapTypes[i] == MapType.CustomYard)
			{
				if (LvCustomMaps != null &&
					LvCustomMaps.Count > i &&
					LvCustomMaps[i] != null &&
					!string.IsNullOrEmpty(LvCustomMaps[i].SavePath))
				{
					fileName = Path.GetFileName(LvCustomMaps[i].SavePath);
				}
				else if (i < previousCustomMapFiles.Count)
				{
					// Keep an unresolved reference intact. A temporarily unavailable or
					// unreadable custom map must not be detached by saving the level.
					fileName = previousCustomMapFiles[i];
				}
			}

			CurrLvSave.customMapFiles.Add(fileName);
		}

		if (!GameManager.Instance.SaveCustomLevelFile(CurrLvSave))
		{
			Debug.LogError("[CustomLevelPanel] Custom level could not be saved through the managed save service.");
		}
	}

	public void LoadSaveOption(CustomLevelSave save)
	{
		if (save == null)
			return;

		if (LvNameText != null) LvNameText.text = save.LvName;
		if (BriefText != null) BriefText.text = save.LvBrief;
		currLvType = save.lVType;
		currMapSeries = save.series;
		CurrLvSave = save;
		LvMapTypes = save.mapTypes != null
			? new List<MapType>(save.mapTypes)
			: new List<MapType>();
		LvCustomMaps = new List<CustomMapSave>();

		List<CustomMapSave> availableCustomMaps = null;
		if (LvMapTypes.Contains(MapType.CustomYard) &&
			GameManager.Instance != null)
		{
			availableCustomMaps = GameManager.Instance.LoadCustomMapFile(false);
		}

		for (int i = 0; i < LvMapTypes.Count; i++)
		{
			CustomMapSave selectedMap = null;
			if (LvMapTypes[i] == MapType.CustomYard &&
				availableCustomMaps != null &&
				save.customMapFiles != null &&
				i < save.customMapFiles.Count &&
				!string.IsNullOrEmpty(save.customMapFiles[i]))
			{
				for (int j = 0; j < availableCustomMaps.Count; j++)
				{
					CustomMapSave candidate = availableCustomMaps[j];
					if (candidate != null &&
						string.Equals(
							Path.GetFileName(candidate.SavePath),
							save.customMapFiles[i],
							System.StringComparison.OrdinalIgnoreCase))
					{
						selectedMap = candidate;
						break;
					}
				}
			}

			LvCustomMaps.Add(selectedMap);
		}

		if (ThemeText != null && MapManager.Instance != null)
			ThemeText.text = MapManager.Instance.MapSeriesName(currMapSeries);
		if (LvTypeText != null && LVManager.Instance != null)
			LvTypeText.text = LVManager.Instance.LvTypeName(currLvType);
		LoadMapOptionName();
		LoadPreviewImage();
		for (int i = 0; i < lvSaveOptions.Count; i++)
		{
			if (lvSaveOptions[i] != null)
				lvSaveOptions[i].CancelLight();
		}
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
