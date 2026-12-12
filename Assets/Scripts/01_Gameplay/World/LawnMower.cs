using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;
using UnityEngine.Rendering;

public class LawnMower : MonoBehaviour
{
	public int OnlineID;

	public Animator animator;

	public SpriteRenderer Shadow;

	public bool IsRun;

	private bool IsFacingLeft;

	private bool going;

	private bool inWater;

	private float NormalHigh;

	private Grid currGrid;

	private Grid nextGrid;

	private Vector2 MoveTarget;

	protected EFAudio eFAudio;

	protected virtual bool CanInWater { get; }

	public Grid CurrGrid
	{
		get
		{
			return currGrid;
		}
		set
		{
			if (value != currGrid && value != null)
			{
				currGrid = value;
				nextGrid = MapManager.Instance != null
					? MapManager.Instance.GetNextGrid(currGrid, isRight: true)
					: null;
				ResetMoveTarget();
			}
		}
	}

	public bool InWater
	{
		get
		{
			return inWater;
		}
		protected set
		{
			inWater = value;
			InWaterChangeEvent();
		}
	}

	protected void ResetMoveTarget()
	{
		if (currGrid == null)
			return;

		if (nextGrid == null)
		{
			if (IsFacingLeft)
			{
				MoveTarget = new Vector2(-50f, currGrid.Position.y);
			}
			else
			{
				MoveTarget = new Vector2(50f, currGrid.Position.y);
			}
		}
		else if (currGrid.isSlope)
		{
			if (nextGrid.isSlope)
			{
				MoveTarget = new Vector2((currGrid.Position.x + nextGrid.Position.x) / 2f, (currGrid.Position.y + nextGrid.Position.y) / 2f);
			}
			else
			{
				MoveTarget = new Vector2((currGrid.Position.x + nextGrid.Position.x) / 2f, nextGrid.Position.y);
			}
		}
		else if (nextGrid.isSlope)
		{
			MoveTarget = new Vector2((currGrid.Position.x + nextGrid.Position.x) / 2f, currGrid.Position.y);
		}
		else
		{
			MoveTarget = new Vector2((currGrid.Position.x + nextGrid.Position.x) / 2f, nextGrid.Position.y);
		}
		if (IsFacingLeft)
		{
			MoveTarget -= new Vector2(0.1f, 0f);
		}
		else
		{
			MoveTarget += new Vector2(0.1f, 0f);
		}
	}

	private void Update()
	{
		UpdateEvent();
		if (CurrGrid == null ||
			ZombieManager.Instance == null ||
			MapManager.Instance == null)
		{
			return;
		}

		List<ZombieBase> zombiesByLine = ZombieManager.Instance.GetZombiesByLine(
			CurrGrid.Point.y,
			base.transform.position,
			0.2f,
			needCapsule: false
		);
		if (zombiesByLine == null)
			return;
		if (IsRun)
		{
			for (int i = 0; i < zombiesByLine.Count; i++)
			{
				if (zombiesByLine[i] != null && !zombiesByLine[i].isHypno)
				{
					zombiesByLine[i].CleanerDead();
					KillZombieEvent();
				}
			}
		}
		else
		{
			for (int j = 0; j < zombiesByLine.Count; j++)
			{
				if (zombiesByLine[j] != null && !zombiesByLine[j].isHypno)
				{
					Launch(synClient: false);
					break;
				}
			}
		}
		if (!IsRun)
		{
			return;
		}
		float y = 0f;
		if (InWater)
		{
			y = -0.4f;
		}
		int currentLine = CurrGrid.Point.y;
		Grid updatedGrid = MapManager.Instance.GetGridByWorldPos(
			base.transform.position,
			currentLine
		);
		if (updatedGrid == null)
			return;

		CurrGrid = updatedGrid;
		base.transform.position = Vector2.MoveTowards(base.transform.position, MoveTarget + new Vector2(0f, y), Time.deltaTime * 5f);
		if (base.transform.position.x > 8f)
		{
			DestroyMower();
		}
		if (CurrGrid.isWaterGrid && !CurrGrid.IsIce && Mathf.Abs(base.transform.position.x - currGrid.Position.x) < 0.4f && !InWater && !going)
		{
			StartCoroutine(MoveInWater());
		}
		if (Mathf.Abs(CurrGrid.Position.x - base.transform.position.x) > 0.65f && (nextGrid == null || !nextGrid.isWaterGrid || nextGrid.IsIce) && InWater && !going)
		{
			if (IsFacingLeft && CurrGrid.Position.x - base.transform.position.x > 0.65f)
			{
				StartCoroutine(MoveOutWater());
			}
			else if (!IsFacingLeft && base.transform.position.x - CurrGrid.Position.x > 0.65f)
			{
				StartCoroutine(MoveOutWater());
			}
		}
	}

	public void Init(Grid grid, Vector2 pos)
	{
		if (grid == null)
		{
			Debug.LogWarning("[LawnMower] Cannot initialize a mower without a grid.");
			return;
		}

		IsRun = false;
		CurrGrid = grid;
		IsFacingLeft = false;
		base.transform.position = pos;
		NormalHigh = pos.y;

		if (animator != null)
		{
			animator.speed = 0f;
			SortingGroup sortingGroup = animator.GetComponent<SortingGroup>();
			if (sortingGroup != null)
				sortingGroup.sortingOrder = grid.Point.y * 200 + 193;
		}
		else
		{
			Debug.LogWarning("[LawnMower] Missing Animator component.");
		}
	}

	public void Launch(bool synClient)
	{
		if (GameManager.Instance == null)
			return;

		if (!GameManager.Instance.isClient || synClient)
		{
			if (StatsManager.Instance != null)
				StatsManager.Instance.AddStatsNum(StatsEnum.MowerStartNum);

			IsRun = true;
			if (animator != null)
				animator.speed = 1f;
			LaunchEvent();

			if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
			{
				SynMap synMap = new SynMap();
				synMap.SynCode[0] = 1;
				synMap.SynCode[1] = OnlineID;
				synMap.mapPos = base.transform.position;
				OnlineNetworkServer.Instance.SendMapSyn(synMap);
			}
		}
	}

	private void OnTriggerEnter2D(Collider2D collision)
	{
		if (!IsRun && collision.tag == "Zombie")
		{
			ZombieBase component = collision.GetComponent<ZombieBase>();
			if (component != null && CurrGrid != null &&
				component.CurrLine == CurrGrid.Point.y &&
				!component.isHypno && !component.GetDead() &&
				!(component is BungiZombie))
			{
				Launch(synClient: false);
			}
		}
	}

	private IEnumerator MoveInWater()
	{
		going = true;
		if (Shadow != null) Shadow.enabled = false;
		while (CurrGrid != null &&
			base.transform.position.y > NormalHigh - 0.4f)
		{
			yield return new WaitForFixedUpdate();
			if (CurrGrid == null)
			{
				going = false;
				yield break;
			}

			base.transform.Translate(new Vector2(0f, -1f) * Time.deltaTime * 5f);
		}

		if (CurrGrid == null)
		{
			going = false;
			yield break;
		}

		if (CurrGrid != null &&
			GameManager.Instance != null &&
			GameManager.Instance.GameConf != null &&
			GameManager.Instance.GameConf.Splash != null &&
			PoolManager.Instance != null)
		{
			GameObject splashObject = PoolManager.Instance.GetObj(GameManager.Instance.GameConf.Splash);
			Splash splash = splashObject != null ? splashObject.GetComponent<Splash>() : null;
			if (splash != null)
				splash.CreateInit(CurrGrid.Position, CurrGrid.Point.y);
			else if (splashObject != null)
				Object.Destroy(splashObject);
		}

		if (AudioManager.Instance != null &&
			GameManager.Instance != null &&
			GameManager.Instance.AudioConf != null)
		{
			AudioClip clip = Random.Range(1, 3) == 1
				? GameManager.Instance.AudioConf.DropWater
				: GameManager.Instance.AudioConf.ZombieEnteringWater;
			if (clip != null)
				AudioManager.Instance.PlayEFAudio(clip, base.transform.position);
		}

		if (!CanInWater)
		{
			DestroyMower();
			yield break;
		}

		InWater = true;
		going = false;
	}

	private IEnumerator MoveOutWater()
	{
		if (CurrGrid == null)
			yield break;

		going = true;
		while (CurrGrid != null && base.transform.position.y < CurrGrid.Position.y)
		{
			yield return new WaitForFixedUpdate();
			if (CurrGrid == null)
			{
				going = false;
				yield break;
			}

			base.transform.Translate(new Vector2(0f, 1f) * Time.deltaTime * 5f);
		}
		if (CurrGrid == null)
		{
			going = false;
			yield break;
		}

		if (Shadow != null) Shadow.enabled = true;
		InWater = false;
		going = false;
	}

	public void DestroyMower()
	{
		if (eFAudio != null)
		{
			eFAudio.Close();
			eFAudio = null;
		}
		Object.Destroy(base.gameObject);
	}

	protected virtual void UpdateEvent()
	{
	}

	protected virtual void InWaterChangeEvent()
	{
	}

	protected virtual void KillZombieEvent()
	{
	}

	protected virtual void LaunchEvent()
	{
		if (AudioManager.Instance != null &&
			GameManager.Instance != null &&
			GameManager.Instance.AudioConf != null &&
			GameManager.Instance.AudioConf.Lawnmower != null)
		{
			eFAudio = AudioManager.Instance.PlayEFAudio(
				GameManager.Instance.AudioConf.Lawnmower,
				base.transform.position
			);
		}
	}
}
