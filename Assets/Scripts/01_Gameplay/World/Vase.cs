using System.Collections;
using SocketSave;
using UnityEngine;
using UnityEngine.Rendering;

public class Vase : MonoBehaviour
{
	public int OnlineId;

	private Grid CurrGrid;

	public Sprite HalfVase;

	public Sprite NormalVase;

	public Sprite NormalVaseInner;

	public Sprite PlantVase;

	public Sprite PlantVaseInner;

	public Sprite ZombieVase;

	public Sprite ZombieVaseInner;

	public SpriteRenderer REnderer;

	public SpriteRenderer REnderer2;

	public SpriteMask VaseMask;

	public SpriteMask WaterMask;

	public SpriteMask WaterMask2;

	public GameObject WhiteWater;

	public SpriteRenderer CardREnderer;

	private ZombieBase zombie;

	private PlantType plantType;

	private ZombieType zombieType;

	private bool isClicked;

	private Coroutine coroutine;

	private bool breaking;

	private bool isLighted;

	[System.NonSerialized] private ISeedBankVaseContext seedBankContext;

	private void OnMouseEnter()
	{
		if (!MyTool.IsPointerOverGameObject())
		{
			if (REnderer != null && REnderer.material != null)
				REnderer.material.SetFloat("_Brightness", 1.3f);
			if (REnderer2 != null && REnderer2.material != null)
				REnderer2.material.SetFloat("_Brightness", 1.3f);
		}
	}

	private void OnMouseExit()
	{
		if (REnderer != null && REnderer.material != null)
			REnderer.material.SetFloat("_Brightness", 1f);
		if (REnderer2 != null && REnderer2.material != null)
			REnderer2.material.SetFloat("_Brightness", 1f);
	}

	private void OnMouseOver()
	{
		if (MyTool.IsPointerOverGameObject() || isClicked ||
			!InputCompat.GetMouseButtonDown(0) || GameManager.Instance == null)
		{
			return;
		}

		if (GameManager.Instance.isClient && OnlineNetworkClient.Instance == null)
			return;

		isClicked = true;
		if (Shovel.Instance != null)
			Shovel.Instance.CancelShovel();
        StatsRecorder.AddStatsNum(StatsEnum.VaseBreakNum);

		if (GameManager.Instance.isClient)
		{
			SynItem synItem = new SynItem();
			synItem.OnlineId = OnlineId;
			synItem.Type = SynItemType.Vase;
			synItem.SynCode[0] = 1;
			OnlineNetworkClient.Instance.SendSynBag(synItem);
		}
		else
		{
			BreakVase();
		}
	}

	private void BreakVase()
	{
		isClicked = true;
		if (GameManager.Instance != null &&
			GameManager.Instance.isServer &&
			OnlineNetworkServer.Instance != null &&
			!breaking)
		{
			SynItem synItem = new SynItem();
			synItem.OnlineId = OnlineId;
			synItem.Type = SynItemType.Vase;
			synItem.SynCode[0] = 1;
			OnlineNetworkServer.Instance.SendSynBag(synItem);
		}
		if (!breaking)
		{
			StartCoroutine(Break());
		}
	}

	public void SetVaseType(int type)
	{
		switch (type)
		{
		case 1:
			REnderer.sprite = PlantVase;
			REnderer2.sprite = PlantVaseInner;
			break;
		case 2:
			REnderer.sprite = ZombieVase;
			REnderer2.sprite = ZombieVaseInner;
			break;
		default:
			REnderer.sprite = NormalVase;
			REnderer2.sprite = NormalVaseInner;
			break;
		}
		if (GameManager.Instance != null &&
			GameManager.Instance.isServer &&
			OnlineNetworkServer.Instance != null)
		{
			SynItem synItem = new SynItem();
			synItem.OnlineId = OnlineId;
			synItem.Type = SynItemType.Vase;
			synItem.SynCode[0] = 2;
			synItem.SynCode[1] = type;
			OnlineNetworkServer.Instance.SendSynBag(synItem);
		}
	}

		public void CreateInit(Grid grid, VaseType type, ISeedBankVaseContext context)
		{
		BindSeedBankContext(context);
		SortingGroup sortingGroup = GetComponent<SortingGroup>();
		if (grid == null || sortingGroup == null ||
			REnderer == null || REnderer2 == null ||
			VaseMask == null || WaterMask == null ||
			WaterMask2 == null || WhiteWater == null ||
			CardREnderer == null)
		{
			Debug.LogWarning("[Vase] Cannot initialize vase: required grid or prefab components are missing.");
			Object.Destroy(base.gameObject);
			return;
		}

		isClicked = false;
		breaking = false;
		CurrGrid = grid;
		if (CurrGrid.Vases == null)
			CurrGrid.Vases = new System.Collections.Generic.List<Vase>();
		CurrGrid.Vases.Add(this);
		base.transform.position = grid.Position + new Vector2(0f, 0.175f);
		sortingGroup.sortingOrder = grid.Point.y * 200 + FixedInfo.Vase;
		VaseMask.sprite = NormalVase;
		WaterMask.enabled = CurrGrid.isNoIceWater;
		WaterMask2.enabled = CurrGrid.isNoIceWater;
		WhiteWater.SetActive(CurrGrid.isNoIceWater);
		if (CurrGrid.isNoIceWater)
		{
			VaseMask.sprite = HalfVase;
			base.transform.position += new Vector3(0f, -0.4f);
		}
		if (type.plantType != PlantType.Nope)
		{
			plantType = type.plantType;
			CardREnderer.enabled = true;
				UIPlantCardNC card = seedBankContext != null
					? seedBankContext.GetPlantCardInfo(type.plantType)
					: null;
			CardREnderer.sprite = card != null ? card.OwnerSprite : null;
		}
		else if (type.zombieType != ZombieType.Nope)
		{
			zombie = ZombieManager.Instance != null
				? ZombieManager.Instance.GetNewZombie(type.zombieType)
				: null;
			if (zombie != null)
			{
				zombie.transform.SetParent(base.transform);
				zombie.CreateInit(inGrid: false, null, isRat: false);
				zombie.SetInsideVisible();
				zombie.SetSortingOrder(CardREnderer.sortingOrder);
				zombie.transform.position = base.transform.position + zombie.VaseOffset;
				zombie.transform.localScale = zombie.VaseScale;
				zombieType = type.zombieType;
			}
			CardREnderer.enabled = false;
		}
	}

	public void BindSeedBankContext(ISeedBankVaseContext context)
	{
		seedBankContext = context;
	}

	public void UnbindSeedBankContext(ISeedBankVaseContext context)
	{
		if (ReferenceEquals(seedBankContext, context))
			seedBankContext = null;
	}

	private IEnumerator Break()
	{
		breaking = true;
		if (BattlePlayerList.Instance != null &&
			GameManager.Instance != null &&
			GameManager.Instance.LocalPlayerSave != null)
		{
			BattlePlayerList.Instance.PlayHammerAnimation(
				base.transform.position,
				1,
				GameManager.Instance.LocalPlayerSave.playerName
			);
		}
		yield return new WaitForSeconds(0.3f);
		BreakEvent(synClient: true);
	}

	public void BreakEvent(bool synClient = false)
	{
		if (GameManager.Instance == null ||
			(GameManager.Instance.isClient && !synClient))
		{
			return;
		}

		if (AudioManager.Instance != null &&
			GameManager.Instance.AudioConf != null &&
			GameManager.Instance.AudioConf.vase_breaking != null)
		{
			AudioManager.Instance.PlayEFAudio(
				GameManager.Instance.AudioConf.vase_breaking,
				transform.position
			);
		}

		if (PoolManager.Instance != null &&
			GameManager.Instance.GameConf != null &&
			GameManager.Instance.GameConf.VaseParticle != null)
		{
			MapBase particleMap = CurrGrid != null && MapManager.Instance != null
				? MapManager.Instance.GetNearestMap(CurrGrid.Position)
				: null;
			GameObject particle = particleMap != null
				? PoolManager.Instance.GetObj(GameManager.Instance.GameConf.VaseParticle, particleMap.transform)
				: PoolManager.Instance.GetRuntimeObj(GameManager.Instance.GameConf.VaseParticle);
			if (particle != null)
				particle.transform.position = transform.position + new Vector3(0f, 0.3f);
		}

		if (!GameManager.Instance.isClient)
		{
			if (plantType != PlantType.Nope && seedBankContext != null)
			{
				seedBankContext.SpawnDropCard(
					plantType,
					ZombieType.Nope,
					transform.position
				);
			}
			else if (zombieType != ZombieType.Nope &&
				ZombieManager.Instance != null && CurrGrid != null)
			{
				ZombieBase component = ZombieManager.Instance.GetNewZombie(zombieType);
				if (component != null)
				{
					ZombieManager.Instance.UpdateZombie(
						zombieType,
						component,
						CurrGrid.Position,
						CurrGrid.Point.y
					);
					if (CurrGrid.isNoIceWater)
						component.DirctInWater();
				}
			}

			if (GameManager.Instance.isServer &&
				!breaking &&
				OnlineNetworkServer.Instance != null)
			{
				SynItem synItem = new SynItem();
				synItem.OnlineId = OnlineId;
				synItem.Type = SynItemType.Vase;
				synItem.SynCode[0] = 3;
				OnlineNetworkServer.Instance.SendSynBag(synItem);
			}
		}

		if (CurrGrid != null && CurrGrid.Vases != null)
			CurrGrid.Vases.Remove(this);
		if (LvItemManager.Instance != null)
			LvItemManager.Instance.DestoryVase(this);
	}

	public void CheckLight()
	{
		if (CurrGrid == null || LvItemManager.Instance == null || REnderer == null)
			return;

		bool flag = false;
		float xx = 1f;
		if (!isLighted && (CurrGrid.LightNum >= 3 || LvItemManager.Instance.VaseAlwaysLight))
		{
			xx = 0.3f;
			flag = true;
		}
		if (isLighted && CurrGrid.LightNum < 3 && !LvItemManager.Instance.VaseAlwaysLight)
		{
			flag = true;
		}
		if (flag)
		{
			isLighted = !isLighted;
			if (coroutine != null)
			{
				StopCoroutine(coroutine);
			}
			coroutine = StartCoroutine(Tofloat(xx));
		}
	}

	private IEnumerator Tofloat(float xx)
	{
		if (REnderer == null)
			yield break;

		float oo = 3f;
		if (REnderer.color.a > xx)
		{
			oo = -3f;
		}
		if (oo > 0f)
		{
			while (REnderer != null && REnderer.color.a <= xx)
			{
				yield return null;
				if (REnderer != null)
					REnderer.color = new Color(REnderer.color.r, REnderer.color.g, REnderer.color.b, Mathf.Clamp01(REnderer.color.a + oo * Time.deltaTime));
			}
		}
		else
		{
			while (REnderer != null && REnderer.color.a > xx)
			{
				yield return null;
				if (REnderer != null)
					REnderer.color = new Color(REnderer.color.r, REnderer.color.g, REnderer.color.b, Mathf.Clamp01(REnderer.color.a + oo * Time.deltaTime));
			}
		}
	}

	public void OnlineSyn(SynItem syn)
	{
		if (syn == null || syn.SynCode == null || syn.SynCode.Length < 2)
			return;

		if (syn.SynCode[0] == 1)
		{
			BreakVase();
		}
		else if (syn.SynCode[0] == 2)
		{
			SetVaseType(syn.SynCode[1]);
		}
		else if (syn.SynCode[0] == 3)
		{
			BreakEvent(synClient: true);
		}
	}
}
