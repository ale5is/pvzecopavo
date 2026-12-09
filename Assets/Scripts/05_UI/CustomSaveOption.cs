using SaveClass;
using UnityEngine;
using UnityEngine.UI;

public class CustomSaveOption : MonoBehaviour
{
	public Text NameText;

	public Text BriefText;

	private MapType mapType;

	private CustomMapSave customMapSave;

	private CustomLevelSave customLvSave;

	public void CreateInit(CustomMapSave save)
	{
		if (save == null)
			return;

		mapType = MapType.Nope;
		customMapSave = save;
		customLvSave = null;
		if (NameText != null) NameText.text = save.MapName;
		if (BriefText != null) BriefText.text = save.MapBrief;
	}

	public void CreateInit(CustomLevelSave save)
	{
		if (save == null)
			return;

		mapType = MapType.Nope;
		customLvSave = save;
		customMapSave = null;
		if (NameText != null) NameText.text = save.LvName;
		if (BriefText != null)
		{
			string typeName = LVManager.Instance != null
				? LVManager.Instance.LvTypeName(save.lVType)
				: string.Empty;
			string seriesName = MapManager.Instance != null
				? MapManager.Instance.MapSeriesName(save.series)
				: string.Empty;
			BriefText.text = typeName + " " + seriesName;
		}
	}

	public void CreateInit(MapType type, CustomMapSave save, string brief)
	{
		mapType = type;
		customLvSave = null;
		customMapSave = save;
		if (save == null)
		{
			if (NameText != null)
				NameText.text = MapManager.Instance != null
					? MapManager.Instance.MapTypeName(type)
					: type.ToString();
			if (BriefText != null) BriefText.text = brief;
		}
		else
		{
			if (NameText != null) NameText.text = save.MapName;
			if (BriefText != null) BriefText.text = save.MapBrief;
		}
	}

	public void BtnEvent()
	{
		if (CustomScence.Instance == null)
			return;

		if (customLvSave != null)
		{
			if (CustomScence.Instance.levelPanel != null)
				CustomScence.Instance.levelPanel.LoadSaveOption(customLvSave);
		}
		else if (mapType == MapType.Nope)
		{
			if (customMapSave != null &&
				CustomScence.Instance.mapPanel != null)
			{
				CustomScence.Instance.mapPanel.LoadSaveOption(customMapSave);
			}
		}
		else if (CustomScence.Instance.levelPanel != null)
		{
			if (customMapSave == null)
				CustomScence.Instance.levelPanel.MapSelect(mapType);
			else
				CustomScence.Instance.levelPanel.MapSelect(customMapSave);
		}

		Image image = GetComponent<Image>();
		if (image != null)
			image.color = new Color(0.7f, 0.7f, 0.7f);
	}

	public void CancelLight()
	{
		Image image = GetComponent<Image>();
		if (image != null)
			image.color = Color.white;
	}
}
