using System.Collections.Generic;
using System.Linq;
using SaveClass;
using UnityEngine;
using UnityEngine.UI;

public partial class CreatePanel
{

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
