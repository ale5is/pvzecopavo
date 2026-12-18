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

			Price = 0;
			SetSoldOut(false);

			switch (Type)
			{
			case GoodsType.CardSlot:
			{
				DaveInfo = "增加卡片槽数，让你\n每关可选更多的植物！";
				int num = 0;
				for (int i = 0; i < PlayerSave.SpItems.Count; i++)
				{
					if (PlayerSave.SpItems[i] == SpItem.StoreCardSlot)
					{
						num++;
					}
				}
				Price = 160000;
				SetSoldOut(false);
				if (num == 0)
				{
					Price = 2500;
				}
				else if (num == 1)
				{
					Price = 5000;
				}
				else if (num == 2)
				{
					Price = 20000;
				}
				else if (num == 3)
				{
					Price = 60000;
				}
				else if (num == 4)
				{
					Price = 100000;
				}
				else if (num == 5)
				{
					Price = 160000;
				}
				else if (num > 5)
				{
					SetSoldOut(true);
				}
				break;
			}
			case GoodsType.PoolCleaner:
				Price = 1000;
				DaveInfo = "这辆池塘清洁车,能用来\n提高池塘的防御等级！";
				if (PlayerSave.SpItems.Contains(SpItem.PoolCleaner))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.Rack:
				Price = 200;
				DaveInfo = "这把干草叉能击倒最快碰\n到它的那只僵尸!一次性购买3把！";
				if (PlayerSave.SpItems.Contains(SpItem.Rack))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.RoofCleaner:
				Price = 3000;
				DaveInfo = "这辆屋顶推车，能加强屋顶\n的防御等级！";
				if (PlayerSave.SpItems.Contains(SpItem.RoofCleaner))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.GatlingPea:
				Price = 5000;
				DaveInfo = "让你的双发射手变成机枪\n射手！机枪射手一次能够\n射出6颗豌豆！";
				if (PlayerSave.UnlockedPlants.Contains(PlantType.GatlingPea))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.TwinSunflower:
				Price = 5000;
				DaveInfo = "让你的向日葵变成双胞\n向日葵！双胞向日葵提供的\n阳光是向日葵的2倍！";
				if (PlayerSave.UnlockedPlants.Contains(PlantType.TwinSunflower))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.GloomShroom:
				Price = 7500;
				DaveInfo = "让你的大喷菇变成忧郁菇！\n忧郁菇能在小范围内\n做迅速的攻击！";
				if (PlayerSave.UnlockedPlants.Contains(PlantType.GloomShroom))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.Cattail:
				Price = 15000;
				DaveInfo = "让你的莲叶变成猫尾草！\n猫尾草能够攻击任一路线上的\n僵尸，而且能打下气球僵尸！";
				if (PlayerSave.UnlockedPlants.Contains(PlantType.Cattail))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.SpikeRock:
				Price = 7500;
				DaveInfo = "让你的地刺变成钢地刺！\n钢地刺有着2倍的\n攻击力且非常耐用！";
				if (PlayerSave.UnlockedPlants.Contains(PlantType.SpikeRock))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.GoldMagnet:
				Price = 7500;
				DaveInfo = "让你的磁力菇变成吸金磁！\n吸金磁可以全方位吸取\n更多金属防具并且\n可以收集金币和钻石！";
				if (PlayerSave.UnlockedPlants.Contains(PlantType.GoldMagnet))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.WinterMelon:
				Price = 15000;
				DaveInfo = "让你的西瓜投手变成冰瓜投手！\n冰瓜投手有高攻击力的同时\n可以让被击中的僵尸慢下来！";
				if (PlayerSave.UnlockedPlants.Contains(PlantType.Wintermelonpult))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.CobCannon:
				Price = 20000;
				DaveInfo = "让你的玉米投手变成玉米加农炮！\n点击一个玉米加农炮\n发动致命攻击！";
				if (PlayerSave.UnlockedPlants.Contains(PlantType.CobCannon))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.Imitater:
				Price = 30000;
				DaveInfo = "变身茄子让你在游戏中\n同时拥有两个相同的植物！";
				if (PlayerSave.UnlockedPlants.Contains(PlantType.Imitater))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.RottenImitater:
				Price = 60000;
				DaveInfo = "腐烂模仿者会随机变成\n一个植物或者是僵尸！";
				if (PlayerSave.UnlockedPlants.Contains(PlantType.RottenImitater))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.FirstAidNut:
				Price = 8000;
				DaveInfo = "坚果愈合术可以让你受伤的\n坚果焕然一新，\n对其他防御植物一样有效！";
				if (PlayerSave.SpItems.Contains(SpItem.FirstAidNut))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.SnowRepeater:
				Price = 10000;
				DaveInfo = "让你的寒冰射手变成极冻射手！\n极冻射手拥有\n超强的僵尸控制能力！";
				if (PlayerSave.UnlockedPlants.Contains(PlantType.SnowRepeater))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.Glowstarfruit:
				Price = 15000;
				DaveInfo = "让你的杨桃变成荧光杨桃！\n荧光杨桃拥有\n强大的控制与输出能力！";
				if (PlayerSave.UnlockedPlants.Contains(PlantType.Glowstarfruit))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			case GoodsType.MeltTorch:
				Price = 45000;
				DaveInfo = "让你的火炬树桩变成熔融树桩！\n熔融树桩可将豌豆变为\n超级强大的熔融豌豆！";
				if (PlayerSave.UnlockedPlants.Contains(PlantType.MeltTorch))
				{
					SetSoldOut(true);
				}
				else
				{
					SetSoldOut(false);
				}
				break;
			default:
				SetSoldOut(true);
				break;
			}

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

				switch (Type)
				{
					case GoodsType.CardSlot:
						save.SpItems.Add(SpItem.StoreCardSlot);
						break;
					case GoodsType.PoolCleaner:
						save.SpItems.Add(SpItem.PoolCleaner);
						break;
					case GoodsType.Rack:
						save.SpItems.Add(SpItem.Rack);
						save.SpItems.Add(SpItem.Rack);
						save.SpItems.Add(SpItem.Rack);
						break;
					case GoodsType.RoofCleaner:
						save.SpItems.Add(SpItem.RoofCleaner);
						break;
					case GoodsType.GatlingPea:
						GameManager.Instance.AddNewPlant(PlantType.GatlingPea);
						break;
					case GoodsType.TwinSunflower:
						GameManager.Instance.AddNewPlant(PlantType.TwinSunflower);
						break;
					case GoodsType.GloomShroom:
						GameManager.Instance.AddNewPlant(PlantType.GloomShroom);
						break;
					case GoodsType.Cattail:
						GameManager.Instance.AddNewPlant(PlantType.Cattail);
						break;
					case GoodsType.SpikeRock:
						GameManager.Instance.AddNewPlant(PlantType.SpikeRock);
						break;
					case GoodsType.GoldMagnet:
						GameManager.Instance.AddNewPlant(PlantType.GoldMagnet);
						break;
					case GoodsType.WinterMelon:
						GameManager.Instance.AddNewPlant(PlantType.Wintermelonpult);
						break;
					case GoodsType.CobCannon:
						GameManager.Instance.AddNewPlant(PlantType.CobCannon);
						break;
					case GoodsType.Imitater:
						GameManager.Instance.AddNewPlant(PlantType.Imitater);
						break;
					case GoodsType.FirstAidNut:
						save.SpItems.Add(SpItem.FirstAidNut);
						break;
					case GoodsType.SnowRepeater:
						GameManager.Instance.AddNewPlant(PlantType.SnowRepeater);
						break;
					case GoodsType.Glowstarfruit:
						GameManager.Instance.AddNewPlant(PlantType.Glowstarfruit);
						break;
					case GoodsType.RottenImitater:
						GameManager.Instance.AddNewPlant(PlantType.RottenImitater);
						break;
					case GoodsType.MeltTorch:
						GameManager.Instance.AddNewPlant(PlantType.MeltTorch);
						break;
					default:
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
