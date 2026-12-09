using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public class Grid
{
	public TeamType CurrGridType;

	public Vector2Int Point;

	public Vector2 Position;

	public int HotNum;

	private int lightNum;

	public int CoverNum;

	private bool haveGraveStone;

	private GraveStone GraveStone;

	private bool haveCrater;

	private GameObject Crater;

	private bool haveRightLadder;

	private GameObject RightLadder;

	private bool haveLeftLadder;

	private GameObject LeftLadder;

	private int iceRoadNum;

	public bool isEmpty;

	public bool isWaterGrid;

	private bool isIce;

	public bool isHardGrid;

	public bool isSlope;

	public bool isShadow;

	public bool isOccupied;

	public bool needChangeLine;

	public bool isHavePuddle;

	public bool isZombieSigned;

	public Snow snow;

	public bool CanPlaceZombie = true;

	public List<Vase> Vases = new List<Vase>();

	public Cage Cage;

	public CustomTile customTile;

	private PlantBase currPlantBase;

	private PlantBase currFloatPlant;

	public bool isNoIceWater
	{
		get
		{
			if (isWaterGrid)
			{
				return !IsIce;
			}
			return false;
		}
	}

	public int SnowLvl
	{
		get
		{
			if (!(snow == null))
			{
				return snow.SnowLvl;
			}
			return 0;
		}
	}

	public PlantBase CurrPlantBase
	{
		get
		{
			return currPlantBase;
		}
		set
		{
			currPlantBase = value;
		}
	}

	public PlantBase CurrFloatPlant
	{
		get
		{
			return currFloatPlant;
		}
		set
		{
			currFloatPlant = value;
		}
	}

	public int IceRoadNum
	{
		get
		{
			return iceRoadNum;
		}
		set
		{
			iceRoadNum = value;
			if (iceRoadNum < 0)
			{
				iceRoadNum = 0;
			}
			if (iceRoadNum > 0 && CurrPlantBase != null)
			{
				CurrPlantBase.Hurt(99999f, Vector2.zero, null, isFlat: true);
			}
		}
	}

	public bool HaveGraveStone
	{
		get
		{
			return haveGraveStone;
		}
		set
		{
			if (!haveGraveStone & value)
			{
				GraveStone = MapManager.Instance != null ? MapManager.Instance.GraveStoneUp(this) : null;
				if (GraveStone == null)
				{
					Debug.LogError("[Grid] Grave stone could not be created; the grid state will remain unchanged.");
					value = false;
				}
				else if (CurrPlantBase != null)
				{
					if (CurrPlantBase.ProtectPlant != null)
					{
						CurrPlantBase.ProtectPlant.Dead();
					}
					CurrPlantBase.Dead();
				}
			}
			if (GameManager.Instance != null && GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				GraveStoneSpawn graveStoneSpawn = new GraveStoneSpawn();
				graveStoneSpawn.MapPos = Position;
				graveStoneSpawn.isHave = value;
				graveStoneSpawn.Type = GraveStone != null ? GraveStone.TypeId : 0;
				OnlineNetworkServer.Instance.SpawnGraveStone(graveStoneSpawn);
			}
			if (haveGraveStone && !value)
			{
				if (GraveStone != null)
				{
					Object.Destroy(GraveStone.gameObject);
				}
				GraveStone = null;
			}
			haveGraveStone = value;
		}
	}

	public bool HaveCrater
	{
		get
		{
			return haveCrater;
		}
		set
		{
			if (!haveCrater & value)
			{
				Crater = MapManager.Instance != null ? MapManager.Instance.CreateCrater(this) : null;
				if (Crater == null)
				{
					Debug.LogError("[Grid] Crater could not be created; the grid state will remain unchanged.");
					value = false;
				}
				else if (CurrPlantBase != null)
				{
					CurrPlantBase.Dead();
				}
			}
			if (haveCrater && !value)
			{
				if (Crater != null)
				{
					Object.Destroy(Crater);
				}
				Crater = null;
			}
			haveCrater = value;
		}
	}

	public bool HaveRightLadder
	{
		get
		{
			return haveRightLadder;
		}
		set
		{
			if (!haveRightLadder & value)
			{
				GameObject prefab = GameManager.Instance != null && GameManager.Instance.GameConf != null ? GameManager.Instance.GameConf.Ladder : null;
				GameObject ladderObject = prefab != null ? Object.Instantiate(prefab) : null;
				Ladder component = ladderObject != null ? ladderObject.GetComponent<Ladder>() : null;
				if (component != null)
				{
					component.CreateInit(this, isLeft: false);
					RightLadder = component.gameObject;
				}
				else
				{
					if (ladderObject != null) Object.Destroy(ladderObject);
					Debug.LogError("[Grid] Right ladder prefab is missing or has no Ladder component.");
					value = false;
				}
			}
			if (haveRightLadder && !value)
			{
				if (RightLadder != null) Object.Destroy(RightLadder);
				RightLadder = null;
			}
			if (haveRightLadder != value && GameManager.Instance != null && GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				SynGrid synGrid = new SynGrid();
				synGrid.GridPos = Position;
				synGrid.SynCode[0] = 2;
				synGrid.SynCode[1] = 2;
				synGrid.isHave = value;
				OnlineNetworkServer.Instance.SendGridState(synGrid);
			}
			haveRightLadder = value;
		}
	}

	public bool HaveLeftLadder
	{
		get
		{
			return haveLeftLadder;
		}
		private set
		{
			if (!haveLeftLadder & value)
			{
				GameObject prefab = GameManager.Instance != null && GameManager.Instance.GameConf != null ? GameManager.Instance.GameConf.Ladder : null;
				GameObject ladderObject = prefab != null ? Object.Instantiate(prefab) : null;
				Ladder component = ladderObject != null ? ladderObject.GetComponent<Ladder>() : null;
				if (component != null)
				{
					component.CreateInit(this, isLeft: true);
					LeftLadder = component.gameObject;
				}
				else
				{
					if (ladderObject != null) Object.Destroy(ladderObject);
					Debug.LogError("[Grid] Left ladder prefab is missing or has no Ladder component.");
					value = false;
				}
			}
			if (haveLeftLadder && !value)
			{
				if (LeftLadder != null) Object.Destroy(LeftLadder);
				LeftLadder = null;
			}
			if (haveLeftLadder != value && GameManager.Instance != null && GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				SynGrid synGrid = new SynGrid();
				synGrid.GridPos = Position;
				synGrid.SynCode[0] = 2;
				synGrid.SynCode[1] = 1;
				synGrid.isHave = value;
				OnlineNetworkServer.Instance.SendGridState(synGrid);
			}
			haveLeftLadder = value;
		}
	}

	public int LightNum
	{
		get
		{
			return lightNum;
		}
		set
		{
			lightNum = value;
			if (Vases == null) return;
			for (int i = 0; i < Vases.Count; i++)
			{
				if (Vases[i] != null) Vases[i].CheckLight();
			}
		}
	}

	public bool IsIce
	{
		get
		{
			return isIce;
		}
		set
		{
			bool wasIce = isIce;
			isIce = value;
			if (wasIce && !value &&
				CurrPlantBase != null &&
				!CurrPlantBase.CanPlaceOnWater)
			{
				if (CurrPlantBase.CarryPlant != null)
				{
					CurrPlantBase.CarryPlant.Dead(isFlat: false, 0f, synClient: false, deadRattle: false);
				}
				if (CurrPlantBase.ProtectPlant != null)
				{
					CurrPlantBase.ProtectPlant.Dead(isFlat: false, 0f, synClient: false, deadRattle: false);
				}
				CurrPlantBase.Dead(isFlat: false, 0f, synClient: false, deadRattle: false);
				if (GameManager.Instance != null && GameManager.Instance.GameConf != null &&
				    GameManager.Instance.GameConf.Splash != null && PoolManager.Instance != null)
				{
					GameObject splashObject = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.Splash);
					Splash splash = splashObject != null ? splashObject.GetComponent<Splash>() : null;
					if (splash != null)
						splash.CreateInit(Position, Point.y);
					else if (splashObject != null)
						Object.Destroy(splashObject);
				}
				if (AudioManager.Instance != null && GameManager.Instance != null &&
				    GameManager.Instance.AudioConf != null)
				{
					AudioClip waterClip = Random.Range(1, 3) == 1
						? GameManager.Instance.AudioConf.DropWater
						: GameManager.Instance.AudioConf.ZombieEnteringWater;
					if (waterClip != null)
						AudioManager.Instance.PlayEFAudio(waterClip, Position);
				}
			}
		}
	}

	public Grid(Vector2Int point, Vector2 position)
	{
		Point = point;
		Position = position;
	}

	public void CheckLadder()
	{
		if (GameManager.Instance != null && !GameManager.Instance.isClient && (HaveLeftLadder || HaveRightLadder))
		{
			bool flag = true;
			if (CurrPlantBase != null && (CurrPlantBase.MaxHp >= 1000f || (CurrPlantBase.ProtectPlant != null && CurrPlantBase.ProtectPlant.MaxHp >= 1000f) || (CurrPlantBase.CarryPlant != null && CurrPlantBase.CarryPlant.MaxHp >= 1000f)))
			{
				flag = false;
			}
			if (flag)
			{
				ClearLadder();
			}
		}
	}

	public void ClearLadder()
	{
		if (GameManager.Instance != null && !GameManager.Instance.isClient)
		{
			HaveLeftLadder = false;
			HaveRightLadder = false;
		}
	}

	public void SetLadder(bool isLeft, bool isHave, bool synClient = false)
	{
		if (synClient || (GameManager.Instance != null && !GameManager.Instance.isClient))
		{
			if (isLeft)
			{
				HaveLeftLadder = isHave;
			}
			else
			{
				HaveRightLadder = isHave;
			}
		}
	}

	public void ClientSynGrave(int type, bool isHave)
	{
		if (!HaveGraveStone & isHave)
		{
			HaveGraveStone = true;
			if (GraveStone != null)
			{
				GraveStone.ClientSynType(type);
			}
		}
		else if (!isHave)
		{
			HaveGraveStone = false;
		}
	}

	public void ClientSynState(SynGrid syn)
	{
		if (syn == null || syn.SynCode == null || syn.SynCode.Length < 2)
			return;

		if (syn.SynCode[0] == 1)
		{
			if (snow != null)
			{
				snow.DirctClear(syn.SynCode[1], synClient: true);
			}
		}
		else
		{
			if (syn.SynCode[0] != 2)
			{
				return;
			}
			if (LV.Instance != null && LV.Instance.CurrLVType == LVType.PvP &&
			    PvPSelector.Instance != null && GameManager.Instance != null &&
			    !PvPSelector.Instance.IsSameTeam(GameManager.Instance.HostName))
			{
				if (syn.SynCode[1] == 1)
				{
					SetLadder(isLeft: false, syn.isHave, synClient: true);
				}
				else if (syn.SynCode[1] == 2)
				{
					SetLadder(isLeft: true, syn.isHave, synClient: true);
				}
			}
			else if (syn.SynCode[1] == 1)
			{
				SetLadder(isLeft: true, syn.isHave, synClient: true);
			}
			else if (syn.SynCode[1] == 2)
			{
				SetLadder(isLeft: false, syn.isHave, synClient: true);
			}
		}
	}

	public void DesToryGrid()
	{
		if (HaveCrater && Crater != null)
		{
			Crater component = Crater.GetComponent<Crater>();
			if (component != null)
			{
				component.DestoryThis();
			}
			else
			{
				Object.Destroy(Crater);
			}
		}
		if (HaveGraveStone && GraveStone != null)
		{
			GraveStone.DestoryThis();
		}
		if (HaveRightLadder)
		{
			Object.Destroy(RightLadder);
		}
		if (HaveLeftLadder)
		{
			Object.Destroy(LeftLadder);
		}
		if (CurrFloatPlant != null)
		{
			CurrFloatPlant.Dead(isFlat: false, 0f, synClient: true, deadRattle: false);
		}
		if (CurrPlantBase != null)
		{
			if (CurrPlantBase.ProtectPlant != null)
			{
				CurrPlantBase.ProtectPlant.Dead(isFlat: false, 0f, synClient: true, deadRattle: false);
			}
			CurrPlantBase.Dead(isFlat: false, 0f, synClient: true, deadRattle: false);
		}
	}
}
