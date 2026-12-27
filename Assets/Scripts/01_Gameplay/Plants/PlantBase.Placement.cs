using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

public abstract partial class PlantBase
{
    protected void InitForAll()
	{
		needFlatDead = true;
		isFlash = false;
		base.transform.localScale = new Vector3(1f, 1f, 1f);
		if (animator == null)
		{
			animator = base.transform.Find("Animation").GetComponent<Animator>();
			animatorSorting = animator.GetComponent<SortingGroup>();
			SpriteRenderer[] componentsInChildren = animator.transform.GetComponentsInChildren<SpriteRenderer>();
			renderers.AddRange(componentsInChildren);
			Icetrap = base.transform.Find("icetrap").GetComponent<SpriteRenderer>();
			Shadow = base.transform.Find("Shadow").GetComponent<SpriteRenderer>();
		}
		Icetrap.sortingOrder = animatorSorting.sortingOrder + 1;
		Icetrap.enabled = false;
		isIcetrap = false;
		if (HaveShadow)
		{
			if (Shadow != null)
		{
			Shadow.enabled = false;
		}
		}
		ZZZ = base.transform.Find("ZZZ");
		if (ZZZ != null)
		{
			ZZZ.gameObject.SetActive(value: false);
		}
		isSleeping = false;
		// Carry/protect links belong to one placed life and must never survive
		// when this pooled plant instance is initialized again.
		CarryPlant = null;
		ProtectPlant = null;
		if (EyeREnderer != null)
		{
			EyeREnderer.material.SetTexture("_EyeTex", null);
		}
		customAttack = 1f;
		customSpeed = 1f;
		SpeedRate = 1f;
		BaseAnimSpeed = 1f;
		isFacingLeft = false;
		Vector3 currentScale = base.transform.localScale;
		base.transform.localScale = new Vector3(Mathf.Abs(currentScale.x), currentScale.y, currentScale.z);
		isHypno = false;
		needHypnoPurple = false;
		// Dead plants stop their status coroutines before returning to the pool.
		// Clear the matching flags and visuals as part of the next full reset.
		isButter = false;
		if (butter != null)
		{
			butter.enabled = false;
		}
		butterCoroutine = null;
		isDizzy = false;
		dizzyTime = 0;
		dizzyCoroutine = null;
		if (DizzyObject != null)
		{
			DizzyObject.SetActive(false);
		}
		FrozenLevel = 0;
		if (LV.Instance != null && LV.Instance.CurrLVType == LVType.IZombie)
		{
			SetPaper();
		}
		else if (PaperSwfClips.Count > 0)
		{
			List<Animator> list = new List<Animator>(PaperSwfClips);
			PaperSwfClips.Clear();
			foreach (Animator item in list)
			{
				if (item != null)
				{
					Object.Destroy(item.gameObject);
				}
			}
		}
		if (LV.Instance != null && LV.Instance.LvSpStates != null && LV.Instance.LvSpStates.Contains(LVSpState.PlantReverse))
		{
			GoBack();
		}
		SetAllBrightness(1f);
		OnInitForAll();
	}

    public void InitForAlmanac(Vector2 pos)
	{
		InitForAll();
		if (HaveShadow)
		{
			if (Shadow != null)
			{
				Shadow.enabled = true;
			}
		}
		base.transform.position = pos;
		currGrid = null;
		SetColor(Color.white);
		OnInitForAlmanac();
	}

    public void InitForCreate(bool inGrid, Grid grid, bool isBlcWhi)
	{
		InitForAll();
		if (grid != null)
		{
			if (grid.CurrPlantBase != null)
			{
				base.transform.position = grid.Position + offSet + grid.CurrPlantBase.CarryOffset;
			}
			else
			{
				base.transform.position = grid.Position + offSet;
			}
		}
		SetAnimSpeed(0f);
		if (inGrid)
		{
			SetAlpha(0.7f);
			animatorSorting.sortingOrder = 2011;
		}
		else
		{
			SetAlpha(1f);
			animatorSorting.sortingOrder = 2013;
		}
		OpenBlackAndWhite(isBlcWhi);
		OnInitForCreate();
	}

    public bool InitForPlace(Grid grid, int orderNum, bool PlaceEff)
	{
			if (!TryResolveMapForGrid(grid, out MapBase targetMap))
			{
				Debug.LogError("[PlantBase] Refusing to initialize a plant on a grid that does not belong to the resolved map.", this);
				return false;
			}

		InitForAll();
		Hp = MaxHp;
		SetAlpha(1f);
		ResetColor();
		CDTimeScale = SpeedRate;
			if (!PlaceOn(grid, targetMap, orderNum, PlaceEff))
				return false;
		if (GameManager.Instance != null && GameManager.Instance.isClient)
		{
			OnInitForCreate();
		}
		OnInitForPlace();
		if (LV.Instance != null && SkyManager.Instance != null && LV.Instance.CurrLVType != LVType.IZombie && LV.Instance.CurrLVType != LVType.VaseBreaker)
		{
			if (isShroom)
			{
				if (SkyManager.Instance.GetIsDay())
				{
					GoSleep();
				}
				else if (isSleeping)
				{
					GoAwake();
				}
			}
			else if (!SkyManager.Instance.GetIsDay() && Random.Range(0, 8) > 6 && LV.Instance.LvSpStates != null && !LV.Instance.LvSpStates.Contains(LVSpState.RainPlant))
			{
				GoSleep();
			}
			else if (isSleeping)
			{
				GoAwake();
			}
			if (!isSleeping && LV.Instance.LvSpStates != null && LV.Instance.LvSpStates.Contains(LVSpState.SleepDay))
			{
				GoSleep();
			}
		}
		isStopAnim = false;
		ResetAnimationSpeed(s: true);
		if ((EyeREnderer != null || haveSpEye) && PaperSwfClips.Count == 0)
		{
			StartCoroutine(CloseEyes());
		}
		WeatherChangeEvent();
			return true;
	}

    private bool PlaceOn(Grid grid, MapBase targetMap, int orderNum, bool PlaceEff)
	{
			if (grid == null || targetMap == null || targetMap.GridList == null || !targetMap.GridList.Contains(grid))
			{
				Debug.LogError("[PlantBase] PlaceOn rejected a grid outside the target map.", this);
				return false;
			}

		currGrid = grid;
			CurrMap = targetMap;
			CurrMap.EntityTempt += Temperature;
		if (grid.CurrPlantBase != null)
		{
			base.transform.position = grid.Position + offSet + grid.CurrPlantBase.CarryOffset;
		}
		else
		{
			base.transform.position = grid.Position + offSet;
		}
		if (CanCarryOtherPlant)
		{
			animatorSorting.sortingOrder = currGrid.Point.y * 200 + FixedInfo.BasePlant;
		}
		else
		{
			animatorSorting.sortingOrder = currGrid.Point.y * 200 + orderNum;
		}
		ProtectPlant = null;
		if (PlaceEff && AudioManager.Instance != null && GameManager.Instance != null && GameManager.Instance.AudioConf != null)
		{
			if (grid.isWaterGrid && !grid.IsIce)
			{
				AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.PlantWater, base.transform.position);
			}
			else if (Random.Range(1, 3) == 1)
			{
				AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.Plant1, base.transform.position);
			}
			else
			{
				AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.Plant2, base.transform.position);
			}
		}
		if (HaveShadow && Shadow != null)
		{
			Shadow.enabled = true;
			Shadow.sortingOrder = animatorSorting.sortingOrder / 200 * 200 + FixedInfo.Shadow;
			Shadow.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
			if (Shadow.sortingOrder > animatorSorting.sortingOrder)
			{
				Shadow.sortingOrder = animatorSorting.sortingOrder - 1;
			}
			if (PlaceEff)
			{
				GameObject particlePrefab = GameManager.Instance != null && GameManager.Instance.GameConf != null
					? (grid.isNoIceWater ? GameManager.Instance.GameConf.SmallWaterParticle : GameManager.Instance.GameConf.SmallDirtParticle)
					: null;
				GameObject particle = GetPooledPlantEffect(particlePrefab, grid.isNoIceWater ? "plant water-entry particle" : "plant dirt-entry particle");
				if (particle != null)
					particle.transform.position = grid.Position + new Vector2(0f, -0.3f);
			}
		}
		else
		{
			if (Shadow != null)
		{
			Shadow.enabled = false;
		}
		}
		Icetrap.sortingOrder = animatorSorting.sortingOrder + 1;
			return true;
	}

    public void SetPlantType(PlantType plantType)
	{
		this.plantType = plantType;
	}

    public virtual void SpCheckInitPlace()
	{
	}

    private static bool TryResolveMapForGrid(Grid grid, out MapBase map)
		{
			map = null;
			if (grid == null || MapManager.Instance == null)
				return false;

			map = MapManager.Instance.GetCurrMap(grid.Position);
			return map != null && map.GridList != null && map.GridList.Contains(grid);
		}

    public void UpdateForCreate(Grid grid)
	{
		if (grid.CurrPlantBase != null)
		{
			base.transform.position = grid.Position + offSet + grid.CurrPlantBase.CarryOffset;
		}
		else
		{
			base.transform.position = grid.Position + offSet;
		}
	}
}
