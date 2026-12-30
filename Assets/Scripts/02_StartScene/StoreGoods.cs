using SaveClass;
using UnityEngine;

namespace StartScene
{
	public class StoreGoods : MonoBehaviour
	{
		public GoodsType Type;

		private SpriteRenderer REnderer;

		private SpriteRenderer SoldOutLabel;

		private TextMesh PriceText;

		private string DaveInfo;

		private int Price;

		private bool isSoldOut;

		private UserSave PlayerSave =>
			GameManager.Instance != null
				? GameManager.Instance.LocalPlayerSave
				: null;

		private void SetSoldOut(bool soldOut)
		{
			isSoldOut = soldOut;
			if (SoldOutLabel != null)
			{
				SoldOutLabel.sprite = soldOut && StoreScence.Instance != null
					? StoreScence.Instance.SoldOut
					: null;
			}
		}

		private void Start()
		{
			REnderer = GetComponent<SpriteRenderer>();
			Transform priceTag = transform.Find("Store_PriceTag");
			Transform price = priceTag != null ? priceTag.Find("Price") : null;
			PriceText = price != null ? price.GetComponent<TextMesh>() : null;
			Transform soldOutLabel = transform.Find("Store_SoldOutLabel");
			SoldOutLabel = soldOutLabel != null
				? soldOutLabel.GetComponent<SpriteRenderer>()
				: null;
		}

		public void InitGoods()
		{
			UserSave save = PlayerSave;
			if (save == null)
				return;

			if (save.SpItems == null)
				save.SpItems = new System.Collections.Generic.List<SpItem>();
			if (save.UnlockedPlants == null)
				save.UnlockedPlants = new System.Collections.Generic.List<PlantType>();

			StoreOffer offer = StoreCatalog.GetOffer(Type, save);
			Price = offer.Price;
			DaveInfo = offer.Description;
			SetSoldOut(offer.IsSoldOut);

			if (PriceText != null)
				PriceText.text = "$" + Price;
		}

		private void OnMouseEnter()
		{
			if (!MyTool.IsPointerOverGameObject())
			{
				if (REnderer != null && REnderer.material != null)
					REnderer.material.SetFloat("_Brightness", 1.3f);
				if (StoreScence.Instance != null)
					StoreScence.Instance.DaveLoadInfo(DaveInfo);
			}
		}

		private void OnMouseExit()
		{
			if (REnderer != null && REnderer.material != null)
				REnderer.material.SetFloat("_Brightness", 1f);
			if (StoreScence.Instance != null)
				StoreScence.Instance.GoodsMouseExit();
		}

		private void OnMouseDown()
		{
			if (MyTool.IsPointerOverGameObject() ||
				isSoldOut ||
				Price <= 0 ||
				PlayerSave == null ||
				PlayerManager.Instance == null ||
				UIManager.Instance == null ||
				UIManager.Instance.ConfirmPanelPresentation == null)
			{
				return;
			}

			if (AudioManager.Instance != null &&
				GameManager.Instance != null &&
				GameManager.Instance.AudioConf != null)
			{
				AudioClip tapClip = Random.Range(0, 2) == 1
					? GameManager.Instance.AudioConf.Tap
					: GameManager.Instance.AudioConf.Tap2;
				if (tapClip != null)
					AudioManager.Instance.PlayEFAudio(tapClip, transform.position, isAll: true);
			}

			if (PlayerManager.Instance.Money < Price)
			{
				UIManager.Instance.ConfirmPanelPresentation.InitEvent(
					() => { },
					"无法购买物品",
					"你的金钱不足以购买这件物品。",
					""
				);
				return;
			}

			UIManager.Instance.ConfirmPanelPresentation.InitEvent(() =>
			{
				if (PlayerSave == null ||
					PlayerManager.Instance == null ||
					GameManager.Instance == null)
				{
					return;
				}

				// Another confirmation may have completed while this dialog was open.
				InitGoods();
				if (isSoldOut || Price <= 0)
					return;

				if (PlayerManager.Instance.Money < Price)
				{
					if (UIManager.Instance != null &&
						UIManager.Instance.ConfirmPanelPresentation != null)
					{
						UIManager.Instance.ConfirmPanelPresentation.InitEvent(
							() => { },
							"无法购买物品",
							"你的金钱不足以购买这件物品。",
						""
						);
					}
					return;
				}

				UserSave save = PlayerSave;
				if (save == null ||
					(int)Type < (int)GoodsType.CardSlot ||
					(int)Type > (int)GoodsType.MeltTorch)
				{
					return;
				}
				if (save.SpItems == null)
					save.SpItems = new System.Collections.Generic.List<SpItem>();
				if (save.UnlockedPlants == null)
					save.UnlockedPlants = new System.Collections.Generic.List<PlantType>();

				// Persist the payment before plant-unlock helpers save the profile.
				PlayerManager.Instance.Money -= Price;
					if (!StorePurchaseService.TryApplyGrant(save, Type, GameManager.Instance.AddNewPlant))
					{
						PlayerManager.Instance.Money += Price;
						return;
					}

                StatsRecorder.AddStatsNum(StatsEnum.SpendMoney, Price);

				InitGoods();
				GameManager.Instance.SaveUserInfo();
				GameManager.Instance.SaveSAInfo();
			}, "确定购买物品", "你确定要花费$" + Price + "购买这个物品吗？", "");
		}
	}
}
