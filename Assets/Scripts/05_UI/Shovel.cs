using SocketSave;
using UnityEngine;
using UnityEngine.EventSystems;

public class Shovel : MonoBehaviour, IPointerClickHandler, IEventSystemHandler, IPointerEnterHandler, IPointerExitHandler
{
	public static Shovel Instance;

	private IShovelView view;
	private bool viewResolved;

	private IShovelView View
	{
		get
		{
			if (!viewResolved)
				ResolveView();
			return view;
		}
	}

	private bool isShovel;

	[System.NonSerialized] private ISeedBankCardPlacementCancellationContext seedBankPlacementContext;

	private Grid CurrGrid;

	public bool IsShovel
	{
		get
		{
			return isShovel;
		}
		private set
		{
			if (LV.Instance.CurrLVType != LVType.IZombie && GameManager.Instance.LocalPlayerSave.ShovelUnLock && LVManager.Instance.GameIsStart && !SpectatorList.Instance.LocalIsSpectator)
			{
					seedBankPlacementContext = SeedBankCardPlacementCancellationRegistry.Current;
					if (seedBankPlacementContext == null)
				{
					Debug.LogWarning("Shovel: SeedBank placement cancellation context is unavailable.");
					return;
				}
				seedBankPlacementContext.CancelAllCardPlacement(cancelSelection: true);
				CobCannonTarget.Instance.StopAim();
				isShovel = value;
				if (IsShovel)
				{
					AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.Shovel, base.transform.position, isAll: true);
					View?.SetCursorRotation(Quaternion.Euler(0f, 0f, -10f));
				}
				else
				{
					UpdateOnlinePreview(default, isShow: false);
					View?.ResetCursorPose();
				}
			}
		}
	}

	private void Awake()
	{
		Instance = this;
		if (SeedBankCardPlacementCancellationRegistry.Current != null)
			BindSeedBankContext(SeedBankCardPlacementCancellationRegistry.Current);
	}

	private void OnDestroy()
	{
		if (ReferenceEquals(Instance, this))
			Instance = null;
		seedBankPlacementContext = null;
	}

	private void ResolveView()
	{
		if (viewResolved)
			return;

		viewResolved = true;
		MonoBehaviour[] components = GetComponents<MonoBehaviour>();
		for (int i = 0; i < components.Length; i++)
		{
			IShovelView candidate = components[i] as IShovelView;
			if (candidate == null)
				continue;

			if (view != null)
			{
				view = null;
				Debug.LogError("[Shovel] Expected exactly one same-object shovel view provider.", this);
				return;
			}

			view = candidate;
		}

		if (view == null)
			Debug.LogError("[Shovel] Expected exactly one same-object shovel view provider.", this);
	}

	public void BindSeedBankContext(ISeedBankCardPlacementCancellationContext context)
	{
		seedBankPlacementContext = context;
	}

	public void UnbindSeedBankContext(ISeedBankCardPlacementCancellationContext context)
	{
		if (ReferenceEquals(seedBankPlacementContext, context))
			seedBankPlacementContext = null;
	}

	public void CancelShovel()
	{
		isShovel = false;
		UpdateOnlinePreview(default, isShow: false);
		View?.ResetCursorPose();
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		IsShovel = !IsShovel;
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		View?.SetCursorScale(new Vector2(1.2f, 1.2f));
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		View?.SetCursorScale(new Vector2(1f, 1f));
	}

	private void Update()
	{
		if (Time.timeScale == 0f)
		{
			return;
		}
		if (!UIManager.Instance.IsChatBoxOpen && InputCompat.GetKeyDown(KeyCode.Alpha1))
		{
			IsShovel = !IsShovel;
		}
		if (!IsShovel)
		{
			return;
		}
		View?.SetCursorPosition(InputCompat.mousePosition);
		Grid gridPointByMouse = MapManager.Instance.GetGridPointByMouse();
		if (gridPointByMouse == null)
		{
			return;
		}
		Vector2 vector = Camera.main.ScreenToWorldPoint(InputCompat.mousePosition);
		if (Vector2.Distance(vector, gridPointByMouse.Position) < 1f)
		{
			if (CurrGrid == null)
			{
				CurrGrid = gridPointByMouse;
				UpdateOnlinePreview(gridPointByMouse.Position, isShow: true);
			}
			else if (CurrGrid != gridPointByMouse)
			{
				CurrGrid = gridPointByMouse;
				UpdateOnlinePreview(gridPointByMouse.Position, isShow: true);
			}
		}
		if (InputCompat.GetMouseButtonDown(0))
		{
			if (gridPointByMouse.snow != null && gridPointByMouse.snow.SnowLvl > 0 && gridPointByMouse.IceRoadNum <= 0 && Vector2.Distance(vector, gridPointByMouse.Position) < 1f)
			{
				if (GameManager.Instance.isClient)
				{
					ToolApply toolApply = new ToolApply();
					toolApply.type = ToolType.Shovel;
					toolApply.GridPos = gridPointByMouse.Position;
					toolApply.Sound = 2;
					OnlineNetworkClient.Instance.ApplyTool(toolApply);
				}
				else if (ClearPlant(gridPointByMouse, vector, GameManager.Instance.LocalPlayerSave.playerName))
				{
						UIManager.Instance?.BattlePlayerRosterPresentation?.PlayShovelAnimation(gridPointByMouse.Position, 2, GameManager.Instance.LocalPlayerSave.playerName);
				}
				if (GameManager.Instance.isServer)
				{
					ToolApply toolApply2 = new ToolApply();
					toolApply2.type = ToolType.Shovel;
					toolApply2.GridPos = gridPointByMouse.Position;
					toolApply2.Sound = 2;
					OnlineNetworkServer.Instance.SendShovelAnim(toolApply2);
				}
                StatsRecorder.AddStatsNum(StatsEnum.ShovelOffNum);
				IsShovel = false;
			}
			else if (gridPointByMouse.CurrPlantBase != null && !gridPointByMouse.CurrPlantBase.isHypno && Vector2.Distance(vector, gridPointByMouse.Position) < 1f)
			{
				if (GameManager.Instance.isClient)
				{
					ToolApply toolApply3 = new ToolApply();
					toolApply3.type = ToolType.Shovel;
					toolApply3.GridPos = gridPointByMouse.Position;
					toolApply3.Sound = 1;
					OnlineNetworkClient.Instance.ApplyTool(toolApply3);
				}
				else if (ClearPlant(gridPointByMouse, vector, GameManager.Instance.LocalPlayerSave.playerName))
				{
						UIManager.Instance?.BattlePlayerRosterPresentation?.PlayShovelAnimation(gridPointByMouse.Position, 1, GameManager.Instance.LocalPlayerSave.playerName);
				}
				if (GameManager.Instance.isServer)
				{
					ToolApply toolApply4 = new ToolApply();
					toolApply4.type = ToolType.Shovel;
					toolApply4.GridPos = gridPointByMouse.Position;
					toolApply4.Sound = 1;
					OnlineNetworkServer.Instance.SendShovelAnim(toolApply4);
				}
                StatsRecorder.AddStatsNum(StatsEnum.ShovelOffNum);
				IsShovel = false;
			}
			else if (Vector2.Distance(vector, gridPointByMouse.Position) > 1.6f)
			{
				IsShovel = false;
			}
		}
		if (InputCompat.GetMouseButtonDown(1) && IsShovel)
		{
			IsShovel = false;
			if (Random.Range(1, 3) == 1)
			{
				AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.Tap, base.transform.position, isAll: true);
			}
			else
			{
				AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.Tap2, base.transform.position, isAll: true);
			}
		}
	}

	private void UpdateOnlinePreview(Vector2 pos, bool isShow)
	{
		if (GameManager.Instance.isOnline)
		{
			ShovelPreview shovelPreview = new ShovelPreview();
			shovelPreview.GridPos = pos;
			shovelPreview.isShow = isShow;
			shovelPreview.PlayerName = GameManager.Instance.LocalPlayerSave.playerName;
			if (GameManager.Instance.isClient)
			{
				OnlineNetworkClient.Instance.ApplyShovelPreview(shovelPreview);
			}
			if (GameManager.Instance.isServer)
			{
				OnlineNetworkServer.Instance.ShovelPreview(shovelPreview, null);
			}
		}
	}

	public bool ClearPlant(Grid grid, Vector2 ClickedPos, string applicant)
	{
		if (grid == null)
		{
			return false;
		}
		if (grid.snow != null && grid.snow.SnowLvl > 0)
		{
			grid.snow.DirctClear(2, synClient: false);
			return true;
		}
		if (LV.Instance.CurrLVType == LVType.PvP)
		{
			if (!PvPSelector.Instance.IsSameTeam(applicant))
			{
				grid = MapManager.Instance.GetGridByWorldPos(MyTool.ReverseX(grid.Position));
				ClickedPos = MyTool.ReverseX(ClickedPos);
			}
			if (grid.CurrPlantBase != null && !PvPSelector.Instance.IsSameTeam(grid.CurrPlantBase.PlacePlayer, applicant))
			{
				return false;
			}
		}
		if (grid.CurrPlantBase != null && Vector2.Distance(ClickedPos, grid.CurrPlantBase.transform.position) < 1.5f)
		{
			if (grid.CurrPlantBase.CarryPlant == null)
			{
				if (grid.CurrPlantBase.ProtectPlant != null && grid.CurrPlantBase.CanPlaceOnWater)
				{
					grid.CurrPlantBase.ProtectPlant.Dead(isFlat: false, 0f, synClient: false, deadRattle: false);
					return true;
				}
				if (grid.CurrPlantBase.ProtectPlant != null && grid.CurrPlantBase.CanCarryOtherPlant)
				{
					grid.CurrPlantBase.ProtectPlant.Dead(isFlat: false, 0f, synClient: false, deadRattle: false);
					return true;
				}
				grid.CurrPlantBase.Dead(isFlat: false, 0f, synClient: false, deadRattle: false);
				return true;
			}
			grid.CurrPlantBase.CarryPlant.Dead(isFlat: false, 0f, synClient: false, deadRattle: false);
			return true;
		}
		return false;
	}

	public void LvStart()
	{
		if (GameManager.Instance.LocalPlayerSave.ShovelUnLock && LV.Instance.CurrLVType != LVType.IZombie && LV.Instance.EnableShovel)
		{
			View?.SetToolVisible(true);
		}
		else
		{
			View?.SetToolVisible(false);
		}
	}
}
