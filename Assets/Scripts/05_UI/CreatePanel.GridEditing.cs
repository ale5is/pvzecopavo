using System.Collections.Generic;
using System.Linq;
using SaveClass;
using UnityEngine;
using UnityEngine.UI;

public partial class CreatePanel
{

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
}
