using SocketSave;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Glove : MonoBehaviour, IPointerClickHandler, IEventSystemHandler, IPointerEnterHandler, IPointerExitHandler
{
	public static Glove Instance;

	[System.NonSerialized] private IGloveSeedBankContext seedBankContext;
	private IGloveView view;
	private bool viewResolved;

	private IGloveView View
	{
		get
		{
			if (!viewResolved)
				ResolveView();
			return view;
		}
	}

	private Transform GloveImage => View != null ? View.GloveImage : null;

	public Transform Indicator;

	public Sprite AllGlove1
	{
		get => View != null ? View.AllGlove1 : null;
		set { if (View != null) View.AllGlove1 = value; }
	}

	public Sprite AllGlove2
	{
		get => View != null ? View.AllGlove2 : null;
		set { if (View != null) View.AllGlove2 = value; }
	}

	public Sprite PlantGlove1
	{
		get => View != null ? View.PlantGlove1 : null;
		set { if (View != null) View.PlantGlove1 = value; }
	}

	public Sprite PlantGlove2
	{
		get => View != null ? View.PlantGlove2 : null;
		set { if (View != null) View.PlantGlove2 = value; }
	}

	public Sprite ZombieGlove1
	{
		get => View != null ? View.ZombieGlove1 : null;
		set { if (View != null) View.ZombieGlove1 = value; }
	}

	public Sprite ZombieGlove2
	{
		get => View != null ? View.ZombieGlove2 : null;
		set { if (View != null) View.ZombieGlove2 = value; }
	}

	private void ResolveView()
	{
		if (viewResolved)
			return;

		viewResolved = true;
		MonoBehaviour[] components = GetComponents<MonoBehaviour>();
		for (int i = 0; i < components.Length; i++)
		{
			IGloveView candidate = components[i] as IGloveView;
			if (candidate == null)
				continue;

			if (view != null)
			{
				view = null;
				Debug.LogError("[Glove] Expected exactly one same-object view provider.", this);
				return;
			}

			view = candidate;
		}

		if (view == null)
			Debug.LogError("[Glove] Expected exactly one same-object view provider.", this);
	}

	private bool isGlove;

	private Grid CurrGrid;

	private PlantBase currPlant;

	private ZombieBase currZombie;

	private bool isPlantGrove
	{
		get
		{
			if (!PlayerManager.Instance.EnableCreate)
			{
				return LV.Instance.EnablePlantGlove;
			}
			return true;
		}
	}

	private bool isZombieGrove
	{
		get
		{
			if (!PlayerManager.Instance.EnableCreate)
			{
				return LV.Instance.EnableZombieGlove;
			}
			return true;
		}
	}

	public bool IsGlove
	{
		get
		{
			return isGlove;
		}
		private set
		{
			if (LV.Instance.CurrLVType == LVType.IZombie || !GameManager.Instance.LocalPlayerSave.ShovelUnLock || !LVManager.Instance.GameIsStart || SpectatorList.Instance.LocalIsSpectator)
			{
				return;
			}
			seedBankContext?.CancelAllCardPlacement(cancelSelection: true);
			CobCannonTarget.Instance.StopAim();
			isGlove = value;
			if (IsGlove)
			{
				AudioManager.Instance.PlayEFAudio(GameManager.Instance.AudioConf.Tap, base.transform.position, isAll: true);
				return;
			}
			currPlant = null;
			currZombie = null;
			if (isPlantGrove && isZombieGrove)
			{
					GloveImage.GetComponent<Image>().sprite = AllGlove1;
			}
			else if (isPlantGrove)
			{
					GloveImage.GetComponent<Image>().sprite = PlantGlove1;
			}
			else if (isZombieGrove)
			{
					GloveImage.GetComponent<Image>().sprite = ZombieGlove1;
			}
			UpdateOnlinePreview(default, isShow: false);
				GloveImage.localPosition = Vector3.zero;
		}
	}

	private void Awake()
	{
		Instance = this;
		if (GloveSeedBankContextRegistry.Current != null)
			BindSeedBankContext(GloveSeedBankContextRegistry.Current);
	}

	private void OnDestroy()
	{
		if (ReferenceEquals(Instance, this))
			Instance = null;
	}

	public void BindSeedBankContext(IGloveSeedBankContext context)
	{
		seedBankContext = context;
	}

	public void UnbindSeedBankContext(IGloveSeedBankContext context)
	{
		if (ReferenceEquals(seedBankContext, context))
			seedBankContext = null;
	}

	public void CancelShovel()
	{
		isGlove = false;
		UpdateOnlinePreview(default, isShow: false);
		GloveImage.localRotation = Quaternion.Euler(0f, 0f, 0f);
		GloveImage.localPosition = Vector3.zero;
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		if (!IsGlove)
		{
			IsGlove = true;
		}
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		GloveImage.localScale = new Vector2(1.2f, 1.2f);
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		GloveImage.localScale = new Vector2(1f, 1f);
	}

	private void Update()
	{
		if (Time.timeScale == 0f)
		{
			return;
		}
		if (!UIManager.Instance.IsChatBoxOpen && InputCompat.GetKeyDown(KeyCode.Alpha4))
		{
			IsGlove = !IsGlove;
		}
		if (!IsGlove)
		{
			return;
		}
			GloveImage.position = InputCompat.mousePosition;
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
			if (currPlant != null)
			{
				if (seedBankContext != null &&
					seedBankContext.CheckPlant(currPlant, gridPointByMouse, -2, currPlant.PlacePlayer))
				{
					if (GameManager.Instance.isClient)
					{
						ToolApply toolApply = new ToolApply();
						toolApply.type = ToolType.Glove;
						toolApply.GridPos = gridPointByMouse.Position;
						toolApply.OnlineId = currPlant.OnlineId;
						OnlineNetworkClient.Instance.ApplyTool(toolApply);
					}
					else
					{
						currPlant.MoveToGrid(gridPointByMouse);
					}
				}
				IsGlove = false;
			}
			else if (currZombie != null)
			{
				if (GameManager.Instance.isClient)
				{
					ToolApply toolApply2 = new ToolApply();
					toolApply2.type = ToolType.Glove;
					toolApply2.GridPos = vector;
					toolApply2.OnlineId = currZombie.OnlineId;
					OnlineNetworkClient.Instance.ApplyTool(toolApply2);
				}
				else
				{
					currZombie.TeleportTo(new Vector2(vector.x, gridPointByMouse.Position.y));
				}
				IsGlove = false;
			}
			else if (Vector2.Distance(vector, gridPointByMouse.Position) < 1.6f)
			{
				if (GetTarget(gridPointByMouse, vector, GameManager.Instance.LocalPlayerSave.playerName))
				{
					if (isPlantGrove && isZombieGrove)
					{
							GloveImage.GetComponent<Image>().sprite = AllGlove2;
					}
					else if (isPlantGrove)
					{
							GloveImage.GetComponent<Image>().sprite = PlantGlove2;
					}
					else if (isZombieGrove)
					{
							GloveImage.GetComponent<Image>().sprite = ZombieGlove2;
					}
				}
			}
			else
			{
				IsGlove = false;
			}
		}
		if (InputCompat.GetMouseButtonDown(1) && IsGlove)
		{
			IsGlove = false;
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

	public bool GetTarget(Grid grid, Vector2 ClickedPos, string applicant)
	{
		if (grid == null)
		{
			return false;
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
		PlantBase plantBase = null;
		if (isPlantGrove && grid.CurrPlantBase != null && Vector2.Distance(ClickedPos, grid.CurrPlantBase.transform.position) < 1.5f)
		{
			plantBase = ((!(grid.CurrPlantBase.CarryPlant == null)) ? grid.CurrPlantBase.CarryPlant : ((grid.CurrPlantBase.ProtectPlant != null && grid.CurrPlantBase.CanPlaceOnWater) ? grid.CurrPlantBase.ProtectPlant : ((!(grid.CurrPlantBase.ProtectPlant != null) || !grid.CurrPlantBase.CanCarryOtherPlant) ? grid.CurrPlantBase : grid.CurrPlantBase.ProtectPlant)));
		}
		ZombieBase zombieBase = null;
		if (isZombieGrove)
		{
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
		}
		if (zombieBase != null && Vector2.Distance(zombieBase.transform.position, ClickedPos) > 1.6f)
		{
			zombieBase = null;
		}
		if (zombieBase != null)
		{
			if (plantBase != null)
			{
				if (Mathf.Abs(zombieBase.transform.position.x - ClickedPos.x) < Mathf.Abs(plantBase.transform.position.x - ClickedPos.x))
				{
					currZombie = zombieBase;
				}
				else
				{
					currPlant = plantBase;
				}
			}
			else
			{
				currZombie = zombieBase;
			}
		}
		else if (plantBase != null)
		{
			currPlant = plantBase;
		}
		if (currPlant != null || currZombie != null)
		{
			return true;
		}
		return false;
	}

	public void SynClient(
        int id,
        Vector2 pos,
        string requesterName)
	{
		if (id <= 0 ||
			MapManager.Instance == null ||
			PlayerManager.Instance == null ||
			LV.Instance == null)
		{
			return;
		}

		Grid gridByWorldPos =
			MapManager.Instance.GetGridByWorldPos(pos);

		// A malformed or out-of-map destination must never reach TeleportTo.
		if (gridByWorldPos == null)
		{
			return;
		}

		PlantBase plantBase =
			PlantManager.Instance != null
				? PlantManager.Instance.OnlineGetPlant(id)
				: null;

		if (plantBase != null)
		{
			if (LV.Instance.CurrLVType == LVType.PvP &&
				(PvPSelector.Instance == null ||
				 string.IsNullOrEmpty(requesterName) ||
				 string.IsNullOrEmpty(plantBase.PlacePlayer) ||
				 !PvPSelector.Instance.IsSameTeam(
					 plantBase.PlacePlayer,
					 requesterName)))
			{
				return;
			}

			if (!isPlantGrove ||
				seedBankContext == null ||
				!seedBankContext.CheckPlant(
					plantBase,
					gridByWorldPos,
					-2,
					plantBase.PlacePlayer))
			{
				return;
			}

			// Re-run the normal glove placement legality check on the host.
			// A modified client must not move a plant onto an illegal or
			// occupied cell by skipping its local CheckPlant call.
			plantBase.MoveToGrid(gridByWorldPos);
			return;
		}

		if (!isZombieGrove ||
			ZombieManager.Instance == null)
		{
			return;
		}

		ZombieBase zombieBase =
			ZombieManager.Instance.OnlineGetZombie(id);

		if (zombieBase != null)
		{
			if (zombieBase.GetDead())
				return;

			if (LV.Instance.CurrLVType == LVType.PvP &&
				(PvPSelector.Instance == null ||
				 string.IsNullOrEmpty(requesterName) ||
				 string.IsNullOrEmpty(zombieBase.PlacePlayer) ||
				 !PvPSelector.Instance.IsSameTeam(
					 zombieBase.PlacePlayer,
					 requesterName)))
			{
				return;
			}

			if (seedBankContext == null ||
				!seedBankContext.CheckZombie(
					zombieBase.zombieType,
					gridByWorldPos,
					-2,
					zombieBase.PlacePlayer))
			{
				return;
			}

			// Validate destination lane/team on the host; the legacy request
			// contains only an entity ID and a destination point.
			zombieBase.TeleportTo(
				new Vector2(
					pos.x,
					gridByWorldPos.Position.y));
		}
	}

	public void LvStart()
	{
		if (isPlantGrove || isZombieGrove)
		{
			base.transform.localScale = Vector3.one;
			if (isPlantGrove && isZombieGrove)
			{
					GloveImage.GetComponent<Image>().sprite = AllGlove1;
			}
			else if (isPlantGrove)
			{
					GloveImage.GetComponent<Image>().sprite = PlantGlove1;
			}
			else if (isZombieGrove)
			{
					GloveImage.GetComponent<Image>().sprite = ZombieGlove1;
			}
		}
		else
		{
			base.transform.localScale = Vector3.zero;
		}
	}
}
