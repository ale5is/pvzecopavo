using System.Collections.Generic;
using System.Linq;
using SaveClass;
using UnityEngine;
using UnityEngine.UI;

public partial class CreatePanel
{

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
}
