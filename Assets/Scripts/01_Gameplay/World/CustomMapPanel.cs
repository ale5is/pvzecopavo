using System.Collections.Generic;
using System.IO;
using System.Linq;
using SaveClass;
using UnityEngine;
using UnityEngine.UI;

public class CustomMapPanel : MonoBehaviour
{
	private ICustomMapPanelView view;

	private ICustomMapPanelView View => view != null ? view : ResolveView();

	private Transform ListContent => View?.ListContent;
	private Text MapNameText => View?.MapNameText;
	private Text ThemeText => View?.ThemeText;
	private Text HorizontalText => View?.HorizontalText;
	private Text VerticalText => View?.VerticalText;
	private Text NotesText => View?.NotesText;
	private GameObject OptionPrefab => View?.OptionPrefab;

	private int HorizontalNum;

	private int VerticalNum;

	public CustomMapSave CurrMapSave;

	private List<CustomSaveOption> mapSaveOptions = new List<CustomSaveOption>();

	private void Awake()
	{
		ResolveView();
	}

	private ICustomMapPanelView ResolveView()
	{
		ICustomMapPanelView[] providers = GetComponents<MonoBehaviour>()
			.OfType<ICustomMapPanelView>().ToArray();
		if (providers.Length == 1)
			view = providers[0];
		else
			Debug.LogError("[CustomMapPanel] Expected exactly one same-object view provider.", this);
		return view;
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
        if (GameManager.Instance == null || ListContent == null || OptionPrefab == null)
        {
            Debug.LogError("[CustomMapPanel] Cannot load custom maps: required UI or save service is missing.");
            return;
        }

        List<CustomMapSave> saves = GameManager.Instance.LoadCustomMapFile();
        if (saves == null) return;
        if (mapSaveOptions == null) mapSaveOptions = new List<CustomSaveOption>();

        for (int i = 0; i < saves.Count; i++)
        {
            if (saves[i] == null) continue;
            GameObject optionObject = Object.Instantiate(OptionPrefab);
            CustomSaveOption option = optionObject != null
                ? optionObject.GetComponent<CustomSaveOption>()
                : null;
            if (option == null)
            {
                if (optionObject != null) Object.Destroy(optionObject);
                Debug.LogError("[CustomMapPanel] Option prefab is missing CustomSaveOption.");
                continue;
            }

            option.CreateInit(saves[i]);
            option.transform.SetParent(ListContent, false);
            mapSaveOptions.Add(option);
        }

        if (mapSaveOptions.Count > 0 && mapSaveOptions[0] != null)
            mapSaveOptions[0].BtnEvent();

        RectTransform contentRect = ListContent.GetComponent<RectTransform>();
        if (contentRect != null)
            contentRect.sizeDelta = new Vector2(0f, 180f * mapSaveOptions.Count);
    }

	private void ClearOption()
    {
        if (mapSaveOptions == null) mapSaveOptions = new List<CustomSaveOption>();
        for (int i = 0; i < mapSaveOptions.Count; i++)
        {
            if (mapSaveOptions[i] != null)
                Object.Destroy(mapSaveOptions[i].gameObject);
        }
        mapSaveOptions.Clear();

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
		{
			Debug.LogError("[CustomMapPanel] Cannot create a custom map without the save service.");
			return;
		}

		GameManager.Instance.CreateNewCustomMap();
		ClearOption();
		LoadOption();
	}

	public void ChangeThemeBtnEvent()
	{
		BtnSound();
	}

	public void HorizontalUpBtnEvent()
	{
		BtnSound();
		HorizontalNum++;
		HorizontalNum = Mathf.Clamp(HorizontalNum, 9, 11);
		HorizontalText.text = HorizontalNum.ToString();
	}

	public void HorizontalDownBtnEvent()
	{
		BtnSound();
		HorizontalNum--;
		HorizontalNum = Mathf.Clamp(HorizontalNum, 9, 11);
		HorizontalText.text = HorizontalNum.ToString();
	}

	public void VerticalUpBtnEvent()
	{
		BtnSound();
		VerticalNum++;
		VerticalNum = Mathf.Clamp(VerticalNum, 5, 7);
		VerticalText.text = VerticalNum.ToString();
	}

	public void VerticalDownBtnEvent()
	{
		BtnSound();
		VerticalNum--;
		VerticalNum = Mathf.Clamp(VerticalNum, 5, 7);
		VerticalText.text = VerticalNum.ToString();
	}

	public void EditBtnEvent()
    {
        BtnSound();
        if (CurrMapSave == null || MapManager.Instance == null ||
            CameraControl.Instance == null || SkyManager.Instance == null ||
            CreatePanel.Instance == null || GameManager.Instance == null ||
            GameManager.Instance.GameConf == null ||
            GameManager.Instance.GameConf.CustomTile == null ||
            GameManager.Instance.GameConf.CustomTile.GetComponent<CustomTile>() == null ||
            VerticalNum <= 0 || HorizontalNum <= 0)
        {
            Debug.LogWarning("[CustomMapPanel] Custom editor prerequisites are incomplete.");
            return;
        }

        // The custom editor uses mapList[0]; clear maps left by a previous
        // preview/editor session before creating the map being edited.
        MapManager.Instance.ResetScence();
        MapManager.Instance.CreateMap(new List<MapType> { MapType.CustomYard });
        if (MapManager.Instance.mapList == null || MapManager.Instance.mapList.Count == 0 ||
            MapManager.Instance.mapList[0] == null)
        {
            Debug.LogError("[CustomMapPanel] Custom yard map could not be created.");
            return;
        }

        MapBase editorMap = MapManager.Instance.mapList[0];
        editorMap.CustomMapEditInit(
            VerticalNum, HorizontalNum, CurrMapSave);

        if (editorMap.GridList == null ||
            editorMap.GridList.Count != VerticalNum * HorizontalNum)
        {
            Debug.LogError("[CustomMapPanel] Custom map grid initialization failed.");
            MapManager.Instance.ResetScence();
            return;
        }

        for (int i = 0; i < editorMap.GridList.Count; i++)
        {
            if (editorMap.GridList[i] == null ||
                editorMap.GridList[i].customTile == null)
            {
                Debug.LogError("[CustomMapPanel] Custom map tile initialization failed.");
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
        CustomMapSave target = CurrMapSave;
        if (target == null || UIManager.Instance == null ||
            UIManager.Instance.ConfirmPanelPresentation == null)
            return;

        UIManager.Instance.ConfirmPanelPresentation.InitEvent(() =>
        {
            if (AudioManager.Instance != null && GameManager.Instance != null &&
                GameManager.Instance.AudioConf != null)
                AudioManager.Instance.PlayEFAudio(
                    GameManager.Instance.AudioConf.ButtonClick,
                    transform.position,
                    isAll: true);
            DeleteConfirm(target);
        }, "确定删除该地图？", target.MapName, "*删除后将不可恢复*");
    }

	public void DeleteConfirm()
    {
        // Keep legacy UnityEvent bindings safe: the public entry point must
        // never delete the current map without showing the confirmation.
        DeleteBtnEvent();
    }

    private void DeleteConfirm(CustomMapSave target)
    {
        if (target == null || GameManager.Instance == null)
            return;

        if (!GameManager.Instance.DeleteCustomMapFile(target, out string reason))
        {
            if (UIManager.Instance != null && UIManager.Instance.ConfirmPanelPresentation != null)
            {
                string message;
                if (reason == "custom-level references could not be verified")
                    message = "No se pudieron comprobar los niveles personalizados. El mapa se conservó para evitar perder contenido.";
                else if (reason == "custom map file could not be deleted from the managed folder")
                    message = "No se pudo eliminar el archivo del mapa de la carpeta de contenido personalizado.";
                else
                    message = "El nivel personalizado '" + reason +
                        "' todavía utiliza este mapa. Cambia ese nivel antes de eliminarlo.";
                UIManager.Instance.ConfirmPanelPresentation.InitEvent(
                    () => { }, "No se puede eliminar este mapa", message, "");
            }
            Debug.LogWarning("[CustomMapPanel] The custom map could not be deleted: " + reason);
            return;
        }

        if (CurrMapSave == target)
            CurrMapSave = null;
        ClearOption();
        LoadOption();
    }

	public bool SaveCurrMap()
    {
        if (CurrMapSave == null || MapManager.Instance == null ||
            MapManager.Instance.mapList == null || MapManager.Instance.mapList.Count == 0 ||
            MapManager.Instance.mapList[0] == null ||
            string.IsNullOrEmpty(CurrMapSave.SavePath))
            return false;

        MapBase map = MapManager.Instance.mapList[0];
        CurrMapSave.HorizontalNum = map.MapGridNum.x;
        CurrMapSave.VerticalNum = map.MapGridNum.y;

        if (CurrMapSave.tileTypes == null)
            CurrMapSave.tileTypes = new List<TileType>();
        else
            CurrMapSave.tileTypes.Clear();

        if (map.GridList != null)
        {
            for (int i = 0; i < map.GridList.Count; i++)
            {
                Grid grid = map.GridList[i];
                CurrMapSave.tileTypes.Add(
                    grid != null && grid.customTile != null
                        ? grid.customTile.GetTileType()
                        : TileType.Grass);
            }
        }

        if (CurrMapSave.mapType == MapType.Nope)
            CurrMapSave.mapType = MapType.CustomYard;

        try
        {
            if (GameManager.Instance == null ||
                !GameManager.Instance.SaveCustomMapFile(CurrMapSave))
            {
                Debug.LogError("[CustomMapPanel] Custom map could not be saved through the managed save service.");
                return false;
            }

            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[CustomMapPanel] Failed to save custom map: " + exception.Message);
            return false;
        }
    }

	public void LoadSaveOption(CustomMapSave save)
    {
        if (save == null) return;

        if (MapNameText != null) MapNameText.text = save.MapName;
        if (NotesText != null) NotesText.text = save.MapBrief;
        VerticalNum = Mathf.Clamp(save.VerticalNum, 5, 7);
        HorizontalNum = Mathf.Clamp(save.HorizontalNum, 9, 11);
        if (VerticalText != null) VerticalText.text = VerticalNum.ToString();
        if (HorizontalText != null) HorizontalText.text = HorizontalNum.ToString();
        CurrMapSave = save;

        if (mapSaveOptions == null) return;
        for (int i = 0; i < mapSaveOptions.Count; i++)
        {
            if (mapSaveOptions[i] != null)
                mapSaveOptions[i].CancelLight();
        }
    }

	private void BtnSound()
    {
        if (Random.Range(0, 2) == 1)
        {
            if (AudioManager.Instance != null && GameManager.Instance != null &&
                GameManager.Instance.AudioConf != null)
                AudioManager.Instance.PlayEFAudio(
                    GameManager.Instance.AudioConf.Tap, transform.position, isAll: true);
        }
        else
        {
            if (AudioManager.Instance != null && GameManager.Instance != null &&
                GameManager.Instance.AudioConf != null)
                AudioManager.Instance.PlayEFAudio(
                    GameManager.Instance.AudioConf.Tap2, transform.position, isAll: true);
        }
    }
}
