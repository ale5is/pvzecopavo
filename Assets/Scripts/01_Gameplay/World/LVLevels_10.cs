using System.Collections.Generic;
using SaveClass;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;

public partial class LV
{
	private void LV10001()
	{
		StartTime = 480;
		LvNormalSunNum = 50;
		BootyPlant = PlantType.WallNut;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (!OnlyInfo)
		{
			ShowAwardText("你获得了一株新的植物!", "坚果", " 阻挡僵尸的前进，\n并保护你的其他植物");
			if (IsEasy)
			{
				SetupTime = new Vector2(14f, 16f);
				BigWaveNum = new List<int> { 3 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 10 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.NormalZombie
					}
				};
			}
			else
			{
				SetupTime = new Vector2(12f, 15f);
				BigWaveNum = new List<int> { 4 };
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 6, 8, 16 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.PeaShooterZombie,
						ZombieType.PeaShooterZombie
					}
				};
			}
		}
	}
	private void LV10002()
	{
		LvNormalSunNum = 50;
		StartTime = 500;
		BootyPlant = PlantType.PotatoMine;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (!OnlyInfo)
		{
			ShowAwardText("你获得了一株新的植物!", "土豆雷", "接触就会爆炸，\n但是需要一段时间准备");
			if (IsEasy)
			{
				SetupTime = new Vector2(14f, 16f);
				BigWaveNum = new List<int> { 4 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 1, 2, 4, 10 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie
					}
				};
			}
			else
			{
				SetupTime = new Vector2(12f, 15f);
				BigWaveNum = new List<int> { 4 };
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 4, 8, 14 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie
					}
				};
			}
		}
	}
	private void LV10003()
	{
		LvNormalSunNum = 50;
		StartTime = 520;
		BootyPlant = PlantType.Lilypad;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (IsEasy)
		{
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Rain, 3, 0)
			};
		}
		else
		{
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Rain, 3, 0)
			};
		}
		if (!OnlyInfo)
		{
			ShowAwardText("你获得了一株新的植物!", "荷叶", "使你将非水生植物种在上面");
			if (IsEasy)
			{
				SetupTime = new Vector2(14f, 16f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 1, 3, 4, 8, 15 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter
					}
				};
			}
			else
			{
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 6, 8, 12, 22 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.Polevaulter,
						ZombieType.WallNutZombie
					}
				};
			}
			BigWaveNum = new List<int> { 5 };
		}
	}
	private void LV10004()
	{
		LvNormalSunNum = 50;
		StartTime = 540;
		LoadMapTypes = new List<MapType> { MapType.BackYard };
		if (!OnlyInfo)
		{
			dayBgm = BgmType.WateryGraves;
			nightBgm = BgmType.RigorMormist;
			BootySprite = BootySprite.Shovel;
			ShowAwardText("你获得了一个新的道具!", "铲子", "让你可以铲掉一株植物，\n为别的植物腾出空间");
			BootyEvent = () =>
			{
				GameManager.Instance.LocalPlayerSave.ShovelUnLock = true;
			};
			if (IsEasy)
			{
				SetupTime = new Vector2(14f, 16f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 1, 2, 4, 10, 18 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.TubeZombie
					}
				};
			}
			else
			{
				SetupTime = new Vector2(10f, 14f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 4, 8, 12, 25 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.TubeZombie
					}
				};
			}
			BigWaveNum = new List<int> { 5 };
		}
	}
	private void LV10005()
	{
		LvNormalSunNum = 50;
		if (IsEasy)
		{
			StartTime = 550;
		}
		else
		{
			StartTime = 570;
		}
		CurrBankType = BankType.ConveryorBelt;
		BootyPlant = PlantType.Repeater;
		LvSpStates.Add(LVSpState.NutBowling);
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (OnlyInfo)
		{
			return;
		}
		dayBgm = BgmType.Loonboon;
		nightBgm = BgmType.Loonboon;
		ShowAwardText("你获得了一株新的植物!", "双发射手", "一次发射两颗豌豆");
		GeneralCardPool = new List<CardType>
		{
			new CardType(PlantType.WallNut),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.ExplodeNut)
		};
		if (IsEasy)
		{
			SetupTime = new Vector2(2f, 4f);
			Weights = new List<List<int>>
			{
				new List<int> { 10, 12, 10, 12, 25, 25, 30, 30, 40 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.Polevaulter
				}
			};
		}
		else
		{
			SetupTime = new Vector2(2f, 4f);
			Weights = new List<List<int>>
			{
				new List<int> { 15, 15, 25, 25, 45, 35, 35, 40, 45 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.Polevaulter,
					ZombieType.BucketZombie,
					ZombieType.Polevaulter
				}
			};
		}
		BigWaveNum = new List<int> { 4, 8 };
		MapOverAction = () =>
		{
			List<Grid> gridList = MapManager.Instance.mapList[0].GridList;
			for (int i = 0; i < gridList.Count; i++)
			{
				if (gridList[i].Point.x <= 2)
				{
					gridList[i].isOccupied = false;
				}
				else
				{
					gridList[i].isOccupied = true;
				}
			}
			MapManager.Instance.mapList[0].SetStripe(2);
		};
	}
	private void LV10006()
	{
		if (IsEasy)
		{
			StartTime = 740;
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Rain, 6, 0),
				new FutureWeather(WeatherType.Rain, 0, 242)
			};
		}
		else
		{
			StartTime = 800;
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Rain, 8, 0),
				new FutureWeather(WeatherType.Rain, 3, 380)
			};
		}
		BootyPlant = PlantType.Tanglekelp;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (!OnlyInfo)
		{
			ShowAwardText("你获得了一株新的植物!", "缠绕海草", "可以将僵尸直接拖入水底");
			if (IsEasy)
			{
				LvNormalSunNum = 150;
				SetupTime = new Vector2(12f, 15f);
				BigWaveNum = new List<int> { 5 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 8, 12, 22 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter
					}
				};
			}
			else
			{
				LvNormalSunNum = 200;
				SetupTime = new Vector2(8f, 12f);
				BigWaveNum = new List<int> { 5 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 8, 12, 22 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.Polevaulter,
						ZombieType.PeaShooterZombie
					}
				};
			}
		}
	}
	private void LV10007()
	{
		if (IsEasy)
		{
			StartTime = 570;
		}
		else
		{
			StartTime = 660;
		}
		BootyPlant = PlantType.Spike;
		LoadMapTypes = new List<MapType> { MapType.BackYard };
		if (!OnlyInfo)
		{
			dayBgm = BgmType.WateryGraves;
			nightBgm = BgmType.RigorMormist;
			ShowAwardText("你获得了一株新的植物!", "地刺", "扎破轮胎并伤害踩在上面的僵尸");
			if (IsEasy)
			{
				LvNormalSunNum = 100;
				SetupTime = new Vector2(12f, 15f);
				BigWaveNum = new List<int> { 6 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 8, 12, 18, 24 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.TubeZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.Zomboni
					}
				};
			}
			else
			{
				LvNormalSunNum = 50;
				SetupTime = new Vector2(10f, 14f);
				BigWaveNum = new List<int> { 4, 7 };
				Weights = new List<List<int>>
				{
					new List<int> { 2, 4, 8, 12, 26, 15, 22, 30 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.Zomboni
					}
				};
			}
		}
	}
	private void LV10008()
	{
		LvNormalSunNum = 50;
		if (IsEasy)
		{
			StartTime = 590;
		}
		else
		{
			StartTime = 720;
		}
		BootyPlant = PlantType.Coffeebean;
		LoadMapTypes = new List<MapType> { MapType.BackYard };
		if (!OnlyInfo)
		{
			dayBgm = BgmType.WateryGraves;
			nightBgm = BgmType.RigorMormist;
			ShowAwardText("你获得了一株新的植物!", "咖啡豆", "将它种在植物上来唤醒植物");
			if (IsEasy)
			{
				SetupTime = new Vector2(12f, 15f);
				BigWaveNum = new List<int> { 4, 7 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 4, 18, 10, 15, 24 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.Zomboni
					}
				};
			}
			else
			{
				SetupTime = new Vector2(8f, 12f);
				BigWaveNum = new List<int> { 4, 7 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 3, 8, 12, 18, 15, 18, 35 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.Zomboni,
						ZombieType.FootballZombie
					}
				};
			}
		}
	}
	private void LV10009()
	{
		LvNormalSunNum = 50;
		if (IsEasy)
		{
			StartTime = 660;
		}
		else
		{
			StartTime = 840;
		}
		CurrBankType = BankType.ConveryorBelt;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (OnlyInfo)
		{
			return;
		}
		dayBgm = BgmType.UltimateBattle;
		nightBgm = BgmType.UltimateBattle;
		BootySprite = BootySprite.ZombieNote;
		ShowAwardText("你获得了一个新的道具!", "纸条", "双面夹击！");
		BootyEvent = () =>
		{
			if (GameManager.Instance.LocalPlayerSave.CardSlotNum < 7)
			{
				GameManager.Instance.LocalPlayerSave.CardSlotNum = 7;
			}
		};
		GeneralCardPool = new List<CardType>
		{
			new CardType(PlantType.PeaShooter),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.Repeater),
			new CardType(PlantType.Spike),
			new CardType(PlantType.PotatoMine),
			new CardType(PlantType.PotatoMine),
			new CardType(PlantType.PeaShooter),
			new CardType(PlantType.Repeater)
		};
		if (IsEasy)
		{
			SetupTime = new Vector2(12f, 15f);
			Weights = new List<List<int>>
			{
				new List<int> { 1, 3, 8, 10, 12, 27, 16, 28, 45 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.Polevaulter,
					ZombieType.Zomboni,
					ZombieType.FootballZombie
				}
			};
		}
		else
		{
			SetupTime = new Vector2(8f, 12f);
			Weights = new List<List<int>>
			{
				new List<int> { 2, 4, 8, 12, 25, 38, 32, 45, 55 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.Polevaulter,
					ZombieType.Zomboni,
					ZombieType.FootballZombie,
					ZombieType.PeaShooterZombie,
					ZombieType.PeaShooterZombie
				}
			};
		}
		BigWaveNum = new List<int> { 5, 8 };
	}
	private void LV10010()
	{
		if (IsEasy)
		{
			StartTime = 700;
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Rain, 3, 100),
				new FutureWeather(WeatherType.Clear, 0, 272)
			};
		}
		else
		{
			StartTime = 890;
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Rain, 4, 0),
				new FutureWeather(WeatherType.Clear, 0, 372)
			};
		}
		BootyPlant = PlantType.Cherry;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.WateryGraves;
			ShowAwardText("你获得了一株新的植物!", "樱桃炸弹", "炸死一个区域内的全部僵尸");
			if (IsEasy)
			{
				LvNormalSunNum = 200;
				SetupTime = new Vector2(12f, 16f);
				Weights = new List<List<int>>
				{
					new List<int> { 0, 1, 2, 3, 12, 8, 10, 16 },
					new List<int> { 1, 2, 3, 6, 10, 8, 12, 20 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.TubeZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.BucketZombie,
						ZombieType.FootballZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 250;
				SetupTime = new Vector2(10f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 1, 1, 4, 8, 8, 14, 22 },
					new List<int> { 1, 1, 2, 4, 10, 8, 14, 22 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.PeaShooterZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.TubeZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.PaperZombie,
						ZombieType.Zomboni,
						ZombieType.FootballZombie,
						ZombieType.PeaShooterZombie
					}
				};
			}
			BigWaveNum = new List<int> { 4, 7 };
		}
	}
	private void LV10011()
	{
		if (IsEasy)
		{
			StartTime = 860;
		}
		else
		{
			StartTime = 1000;
		}
		BootyPlant = PlantType.SunShroom;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (!OnlyInfo)
		{
			ShowAwardText("你获得了一株新的植物!", "阳光菇", "开始提供少量阳光\n一段时间后提供大量阳光");
			if (IsEasy)
			{
				LvNormalSunNum = 100;
				SetupTime = new Vector2(12f, 15f);
				BigWaveNum = new List<int> { 5 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 3, 6, 16, 35 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 75;
				SetupTime = new Vector2(8f, 12f);
				BigWaveNum = new List<int> { 5 };
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 4, 10, 24, 45 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.FootballZombie
					}
				};
			}
		}
	}
	private void LV10012()
	{
		if (IsEasy)
		{
			StartTime = 1080;
		}
		else
		{
			StartTime = 1000;
		}
		BootyPlant = PlantType.PuffShroom;
		LoadMapTypes = new List<MapType> { MapType.BackYard };
		if (!OnlyInfo)
		{
			dayBgm = BgmType.WateryGraves;
			nightBgm = BgmType.RigorMormist;
			ShowAwardText("你获得了一株新的植物!", "小喷菇", "免费种植，但是射程很近。");
			if (IsEasy)
			{
				LvNormalSunNum = 150;
				SetupTime = new Vector2(12f, 15f);
				BigWaveNum = new List<int> { 5 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 1, 4, 6, 8, 16 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.BucketZombie,
						ZombieType.FootballZombie,
						ZombieType.PaperZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 75;
				SetupTime = new Vector2(8f, 10f);
				BigWaveNum = new List<int> { 5 };
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 4, 8, 14, 35 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.TubeConeZombie,
						ZombieType.BucketZombie,
						ZombieType.TubeBucketZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.FootballZombie
					}
				};
			}
		}
	}
	private void LV10013()
	{
		if (IsEasy)
		{
			StartTime = 1110;
		}
		else
		{
			StartTime = 1030;
		}
		BootyPlant = PlantType.FumeShroom;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (!OnlyInfo)
		{
			ShowAwardText("你获得了一株新的植物!", "大喷菇", "喷射可以穿过门板的气液。");
			if (IsEasy)
			{
				LvNormalSunNum = 75;
				SetupTime = new Vector2(13f, 16f);
				BigWaveNum = new List<int> { 5 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 6, 12, 16, 24 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorZombie,
						ZombieType.PaperZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 100;
				SetupTime = new Vector2(9f, 12f);
				BigWaveNum = new List<int> { 5 };
				Weights = new List<List<int>>
				{
					new List<int> { 3, 5, 10, 14, 24, 45 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.DoorZombie,
						ZombieType.DoorAndBucket,
						ZombieType.PeaShooterZombie
					}
				};
			}
		}
	}
	private void LV10014()
	{
		if (IsEasy)
		{
			StartTime = 1130;
		}
		else
		{
			StartTime = 1050;
		}
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (OnlyInfo)
		{
			return;
		}
		dayBgm = BgmType.WateryGraves;
		BootySprite = BootySprite.Almanac;
		GraveZombie = new List<ZombieType>
		{
			ZombieType.NormalZombie,
			ZombieType.ConeZombie
		};
		ShowAwardText("你获得了一个新的道具!", "图鉴", "记载你所有遇到的植物和僵尸");
		BootyEvent = () =>
		{
			GameManager.Instance.LocalPlayerSave.AlmanacUnLock = true;
		};
		if (IsEasy)
		{
			LvNormalSunNum = 150;
			SetupTime = new Vector2(12f, 16f);
			BigWaveNum = new List<int> { 5, 8 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 1, 2, 3, 6, 8, 10, 14, 22 },
				new List<int> { 0, 2, 3, 6, 8, 12, 10, 14, 22 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorZombie,
					ZombieType.Polevaulter,
					ZombieType.PaperZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.TubeZombie,
					ZombieType.ConeZombie,
					ZombieType.TubeConeZombie,
					ZombieType.PaperZombie,
					ZombieType.DoorZombie
				}
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum += 4;
				MapManager.Instance.mapList[0].GraveStoneLine = 6;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			};
			return;
		}
		LvNormalSunNum = 250;
		SetupTime = new Vector2(8f, 12f);
		BigWaveNum = new List<int> { 4, 8 };
		Weights = new List<List<int>>
		{
			new List<int> { 1, 4, 6, 8, 10, 16, 16, 24, 33 },
			new List<int> { 1, 2, 4, 8, 10, 16, 16, 24, 33 }
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.Polevaulter,
				ZombieType.DoorAndCone,
				ZombieType.PaperZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.TubeConeZombie,
				ZombieType.Polevaulter,
				ZombieType.PaperZombie,
				ZombieType.PaperZombie,
				ZombieType.DoorAndCone
			}
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].GraveStoneNum += 6;
			MapManager.Instance.mapList[0].GraveStoneLine = 5;
			MapManager.Instance.mapList[0].SpawnAllGraveStone();
			MapManager.Instance.mapList[1].GraveStoneNum += 8;
			MapManager.Instance.mapList[1].GraveStoneLine = 6;
			MapManager.Instance.mapList[1].SpawnAllGraveStone();
		};
	}
	private void LV10015()
	{
		if (IsEasy)
		{
			StartTime = 1140;
		}
		else
		{
			StartTime = 1140;
		}
		BootyPlant = PlantType.Gravebuster;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (OnlyInfo)
		{
			return;
		}
		dayBgm = BgmType.WateryGraves;
		ShowAwardText("你获得了一株新的植物!", "墓碑吞噬者", "将它种在墓碑上用来吞噬墓碑");
		if (IsEasy)
		{
			LvNormalSunNum = 150;
			SetupTime = new Vector2(18f, 22f);
			BigWaveNum = new List<int> { 6, 10 };
			Weights = new List<List<int>>
			{
				new List<int>
				{
					1, 0, 2, 2, 4, 10, 12, 12, 14, 18,
					22
				},
				new List<int>
				{
					0, 2, 2, 4, 4, 9, 10, 12, 12, 14,
					20
				}
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorZombie,
					ZombieType.Polevaulter,
					ZombieType.BucketZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorAndCone,
					ZombieType.DoorZombie
				}
			};
			StartAction = () =>
			{
				MapManager.Instance.CreatePortal(2, 0);
				MapManager.Instance.CreatePortal(2, 2);
			};
		}
		else
		{
			LvNormalSunNum = 75;
			SetupTime = new Vector2(15f, 20f);
			BigWaveNum = new List<int> { 6, 10 };
			Weights = new List<List<int>>
			{
				new List<int>
				{
					1, 1, 4, 6, 8, 12, 18, 12, 20, 15,
					25
				},
				new List<int>
				{
					1, 2, 2, 4, 4, 12, 25, 16, 18, 20,
					28
				}
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.Polevaulter,
					ZombieType.FootballZombie,
					ZombieType.PaperZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.PaperZombie,
					ZombieType.DoorZombie
				}
			};
			StartAction = () =>
			{
				MapManager.Instance.CreatePortal(2, 0);
				MapManager.Instance.CreatePortal(3, 1);
				MapManager.Instance.CreatePortal(3, 2);
			};
		}
	}
	private void LV10016()
	{
		if (IsEasy)
		{
			StartTime = 1170;
		}
		else
		{
			StartTime = 1140;
		}
		BootyPlant = PlantType.Chomper;
		LoadMapTypes = new List<MapType> { MapType.BackYard };
		if (OnlyInfo)
		{
			return;
		}
		dayBgm = BgmType.WateryGraves;
		nightBgm = BgmType.RigorMormist;
		ShowAwardText("你获得了一株新的植物!", "大嘴花", "能一次吞下一只僵尸，\n且咀嚼状态非常脆弱");
		if (IsEasy)
		{
			LvNormalSunNum = 100;
			SetupTime = new Vector2(12f, 15f);
			BigWaveNum = new List<int> { 6 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 1, 3, 8, 10, 16, 24 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.TubeConeZombie,
					ZombieType.DoorZombie,
					ZombieType.BlackFootball
				}
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum += 4;
				MapManager.Instance.mapList[0].GraveStoneLine = 6;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			};
			return;
		}
		LvNormalSunNum = 125;
		SetupTime = new Vector2(8f, 12f);
		BigWaveNum = new List<int> { 4, 8 };
		Weights = new List<List<int>>
		{
			new List<int> { 2, 2, 4, 6, 18, 16, 20, 24, 32 }
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.TubeDoorBucketZombie,
				ZombieType.Polevaulter,
				ZombieType.PaperZombie,
				ZombieType.DoorZombie,
				ZombieType.BlackFootball
			}
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].GraveStoneNum += 8;
			MapManager.Instance.mapList[0].GraveStoneLine = 5;
			MapManager.Instance.mapList[0].SpawnAllGraveStone();
		};
	}
	private void LV10017()
	{
		if (IsEasy)
		{
			StartTime = 1260;
		}
		else
		{
			StartTime = 1230;
		}
		BootyPlant = PlantType.Torchwood;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (OnlyInfo)
		{
			return;
		}
		ShowAwardText("你获得了一株新的植物!", "火炬树桩", "通过火炬树桩的豌豆将变为火球");
		if (IsEasy)
		{
			LvNormalSunNum = 50;
			SetupTime = new Vector2(12f, 15f);
			BigWaveNum = new List<int> { 5 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 2, 3, 6, 12, 20 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.BlackFootball,
					ZombieType.Zomboni
				}
			};
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(2);
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
				MapManager.Instance.mapList[0].GraveStoneNum += 6;
				MapManager.Instance.mapList[0].GraveStoneLine = 5;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			};
			TimeAction.Add(363, () =>
			{
				MapManager.Instance.mapList[0].fog.CloseFog();
			});
			return;
		}
		LvNormalSunNum = 75;
		SetupTime = new Vector2(10f, 14f);
		BigWaveNum = new List<int> { 5 };
		Weights = new List<List<int>>
		{
			new List<int> { 2, 3, 6, 10, 16, 40 }
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.PaperZombie,
				ZombieType.BucketZombie,
				ZombieType.Polevaulter,
				ZombieType.PaperZombie,
				ZombieType.BlackFootball,
				ZombieType.Zomboni,
				ZombieType.RepeaterZombie
			}
		};
		MapOverAction = () =>
		{
			MapManager.Instance.mapList[0].fog.CreateFog(4);
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].fog.MoveIn();
			MapManager.Instance.mapList[0].GraveStoneNum += 8;
			MapManager.Instance.mapList[0].GraveStoneLine = 5;
			MapManager.Instance.mapList[0].SpawnAllGraveStone();
		};
		TimeAction.Add(363, () =>
		{
			MapManager.Instance.mapList[0].fog.CloseFog();
		});
	}
	private void LV10018()
	{
		if (IsEasy)
		{
			StartTime = 1300;
		}
		else
		{
			StartTime = 1260;
		}
		BootyPlant = PlantType.Plantern;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (OnlyInfo)
		{
			return;
		}
		dayBgm = BgmType.WateryGraves;
		nightBgm = BgmType.RigorMormist;
		ShowAwardText("你获得了一株新的植物!", "路灯花", "照亮一片区域，清除迷雾，\n并且为白天产光植物增产");
		if (IsEasy)
		{
			LvNormalSunNum = 150;
			SetupTime = new Vector2(12f, 15f);
			BigWaveNum = new List<int> { 4, 7 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 1, 3, 6, 10, 8, 18, 24 },
				new List<int> { 1, 2, 2, 6, 12, 10, 18, 24 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.Polevaulter,
					ZombieType.FootballZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorAndCone,
					ZombieType.PaperZombie,
					ZombieType.Zomboni,
					ZombieType.SnorkleZombie
				}
			};
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(2);
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
				MapManager.Instance.mapList[0].GraveStoneNum += 3;
				MapManager.Instance.mapList[0].GraveStoneLine = 6;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			};
			TimeAction.Add(363, () =>
			{
				MapManager.Instance.mapList[0].fog.CloseFog();
			});
			return;
		}
		LvNormalSunNum = 200;
		SetupTime = new Vector2(12f, 16f);
		BigWaveNum = new List<int> { 4, 8 };
		Weights = new List<List<int>>
		{
			new List<int> { 2, 2, 3, 8, 22, 14, 18, 24, 26 },
			new List<int> { 2, 2, 4, 8, 16, 14, 16, 22, 32 }
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.BucketZombie,
				ZombieType.Polevaulter,
				ZombieType.PaperZombie,
				ZombieType.Zomboni,
				ZombieType.BlackFootball,
				ZombieType.PeaShooterZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.BucketZombie,
				ZombieType.Polevaulter,
				ZombieType.PaperZombie,
				ZombieType.Zomboni,
				ZombieType.BlackFootball,
				ZombieType.SnorkleZombie
			}
		};
		MapOverAction = () =>
		{
			MapManager.Instance.mapList[0].fog.CreateFog(4);
			MapManager.Instance.mapList[1].fog.CreateFog(4);
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].fog.MoveIn();
			MapManager.Instance.mapList[0].GraveStoneNum += 5;
			MapManager.Instance.mapList[0].GraveStoneLine = 6;
			MapManager.Instance.mapList[0].SpawnAllGraveStone();
			MapManager.Instance.mapList[1].fog.MoveIn();
			MapManager.Instance.mapList[1].GraveStoneNum += 4;
			MapManager.Instance.mapList[1].GraveStoneLine = 6;
			MapManager.Instance.mapList[1].SpawnAllGraveStone();
		};
		TimeAction.Add(363, () =>
		{
			MapManager.Instance.mapList[0].fog.CloseFog();
			MapManager.Instance.mapList[1].fog.CloseFog();
		});
	}
	private void LV10019()
	{
		if (IsEasy)
		{
			StartTime = 1260;
		}
		else
		{
			StartTime = 1230;
		}
		CurrBankType = BankType.ConveryorBelt;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (OnlyInfo)
		{
			return;
		}
		dayBgm = BgmType.UltimateBattle;
		nightBgm = BgmType.UltimateBattle;
		BootySprite = BootySprite.ZombieNote;
		ShowAwardText("你获得了一个新的道具!", "纸条", "雾中决战！");
		BootyEvent = () =>
		{
			if (GameManager.Instance.LocalPlayerSave.CardSlotNum < 8)
			{
				GameManager.Instance.LocalPlayerSave.CardSlotNum = 8;
			}
		};
		WaterZombieNum = 4;
		WaterZombie = new List<ZombieType>
		{
			ZombieType.TubeZombie,
			ZombieType.TubeConeZombie,
			ZombieType.TubeBucketZombie
		};
		GeneralCardPool = new List<CardType>
		{
			new CardType(PlantType.Chomper),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.Repeater),
			new CardType(PlantType.Cherry),
			new CardType(PlantType.Coffeebean),
			new CardType(PlantType.PuffShroom),
			new CardType(PlantType.PuffShroom),
			new CardType(PlantType.PuffShroom),
			new CardType(PlantType.FumeShroom),
			new CardType(PlantType.PotatoMine),
			new CardType(PlantType.FumeShroom),
			new CardType(PlantType.Repeater),
			new CardType(PlantType.Lilypad),
			new CardType(PlantType.Lilypad),
			new CardType(PlantType.Tanglekelp)
		};
		if (IsEasy)
		{
			SetupTime = new Vector2(4f, 8f);
			BigWaveNum = new List<int> { 4, 7 };
			Weights = new List<List<int>>
			{
				new List<int> { 4, 6, 12, 18, 24, 28, 22, 44 },
				new List<int> { 4, 8, 12, 14, 18, 22, 28, 42 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorZombie,
					ZombieType.Polevaulter,
					ZombieType.BucketZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.TubeZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorAndCone,
					ZombieType.DoorZombie,
					ZombieType.PaperZombie,
					ZombieType.FootballZombie
				}
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum += 3;
				MapManager.Instance.mapList[0].GraveStoneLine = 6;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			};
			return;
		}
		SetupTime = new Vector2(4f, 8f);
		BigWaveNum = new List<int> { 4, 7 };
		Weights = new List<List<int>>
		{
			new List<int> { 5, 8, 16, 22, 28, 38, 38, 54 },
			new List<int> { 4, 6, 18, 18, 34, 28, 38, 54 }
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.DoorZombie,
				ZombieType.Polevaulter,
				ZombieType.BlackFootball,
				ZombieType.PaperZombie,
				ZombieType.Zomboni,
				ZombieType.PeaShooterZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.TubeConeZombie,
				ZombieType.PaperZombie,
				ZombieType.DoorAndBucket,
				ZombieType.Polevaulter,
				ZombieType.FootballZombie,
				ZombieType.PeaShooterZombie
			}
		};
		MapOverAction = () =>
		{
			MapManager.Instance.mapList[0].fog.CreateFog(3);
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].fog.MoveIn();
			MapManager.Instance.mapList[0].GraveStoneNum += 3;
			MapManager.Instance.mapList[0].GraveStoneLine = 6;
			MapManager.Instance.mapList[0].SpawnAllGraveStone();
		};
		TimeAction.Add(376, () =>
		{
			MapManager.Instance.mapList[0].fog.CloseFog();
		});
	}
	private void LV10020()
	{
		if (IsEasy)
		{
			StartTime = 1320;
		}
		else
		{
			StartTime = 1260;
		}
		BootyPlant = PlantType.SeaShroom;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (OnlyInfo)
		{
			return;
		}
		dayBgm = BgmType.WateryGraves;
		ShowAwardText("你获得了一株新的植物!", "水兵菇", "可以直接种植在水中攻击僵尸");
		WaterZombieNum = 4;
		WaterZombie = new List<ZombieType>
		{
			ZombieType.TubeZombie,
			ZombieType.TubeConeZombie,
			ZombieType.TubeBucketZombie
		};
		if (IsEasy)
		{
			LvNormalSunNum = 150;
			SetupTime = new Vector2(12f, 16f);
			BigWaveNum = new List<int> { 5, 8, 11 };
			Weights = new List<List<int>>
			{
				new List<int>
				{
					1, 0, 2, 6, 6, 12, 12, 18, 24, 18,
					26, 34
				},
				new List<int>
				{
					0, 2, 3, 8, 8, 14, 12, 18, 28, 20,
					26, 32
				}
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.Polevaulter,
					ZombieType.BlackFootball
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.TubeZombie,
					ZombieType.ConeZombie,
					ZombieType.TubeConeZombie,
					ZombieType.DoorAndCone,
					ZombieType.Zomboni,
					ZombieType.PaperZombie,
					ZombieType.SnorkleZombie
				}
			};
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(2);
				MapManager.Instance.mapList[1].fog.CreateFog(4);
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
				MapManager.Instance.mapList[1].fog.MoveIn();
				MapManager.Instance.mapList[0].GraveStoneNum += 4;
				MapManager.Instance.mapList[0].GraveStoneLine = 6;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			};
			TimeAction.Add(376, () =>
			{
				MapManager.Instance.mapList[0].fog.CloseFog();
				MapManager.Instance.mapList[1].fog.CloseFog();
			});
			return;
		}
		LvNormalSunNum = 100;
		SetupTime = new Vector2(8f, 12f);
		BigWaveNum = new List<int> { 5, 8, 11 };
		Weights = new List<List<int>>
		{
			new List<int>
			{
				1, 1, 3, 6, 10, 16, 12, 22, 28, 20,
				26, 44
			},
			new List<int>
			{
				1, 2, 2, 6, 10, 16, 12, 24, 30, 20,
				26, 35
			}
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.Zomboni,
				ZombieType.Polevaulter,
				ZombieType.BlackFootball,
				ZombieType.PaperZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.TubeConeZombie,
				ZombieType.BucketZombie,
				ZombieType.PaperZombie,
				ZombieType.Polevaulter,
				ZombieType.FootballZombie,
				ZombieType.DoorAndCone,
				ZombieType.SnorkleZombie
			}
		};
		MapOverAction = () =>
		{
			MapManager.Instance.mapList[0].fog.CreateFog(4);
			MapManager.Instance.mapList[1].fog.CreateFog(6);
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].fog.MoveIn();
			MapManager.Instance.mapList[1].fog.MoveIn();
			MapManager.Instance.mapList[0].GraveStoneNum += 8;
			MapManager.Instance.mapList[0].GraveStoneLine = 5;
			MapManager.Instance.mapList[0].SpawnAllGraveStone();
			MapManager.Instance.mapList[1].GraveStoneNum += 3;
			MapManager.Instance.mapList[1].GraveStoneLine = 5;
			MapManager.Instance.mapList[1].SpawnAllGraveStone();
		};
		TimeAction.Add(396, () =>
		{
			MapManager.Instance.mapList[0].fog.CloseFog();
			MapManager.Instance.mapList[1].fog.CloseFog();
		});
	}
	private void LV10021()
	{
		if (IsEasy)
		{
			StartTime = 1340;
		}
		else
		{
			StartTime = 1250;
		}
		BootyPlant = PlantType.SplitPea;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (OnlyInfo)
		{
			return;
		}
		ShowAwardText("你获得了一株新的植物!", "裂荚射手", "前后双向发射豌豆");
		if (IsEasy)
		{
			LvNormalSunNum = 50;
			SetupTime = new Vector2(18f, 24f);
			BigWaveNum = new List<int> { 6 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 2, 3, 6, 10, 14, 22 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DiggerZombie
				}
			};
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(3);
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
				MapManager.Instance.mapList[0].GraveStoneNum += 3;
				MapManager.Instance.mapList[0].GraveStoneLine = 5;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			};
			TimeAction.Add(371, () =>
			{
				MapManager.Instance.mapList[0].fog.CloseFog();
			});
			return;
		}
		LvNormalSunNum = 50;
		SetupTime = new Vector2(16f, 22f);
		BigWaveNum = new List<int> { 5, 8 };
		Weights = new List<List<int>>
		{
			new List<int> { 1, 2, 3, 6, 8, 18, 12, 20, 34 }
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.PaperZombie,
				ZombieType.BucketZombie,
				ZombieType.Polevaulter,
				ZombieType.FootballZombie,
				ZombieType.DiggerZombie
			}
		};
		MapOverAction = () =>
		{
			MapManager.Instance.mapList[0].fog.CreateFog(6);
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].fog.MoveIn();
			MapManager.Instance.mapList[0].GraveStoneNum += 6;
			MapManager.Instance.mapList[0].GraveStoneLine = 5;
			MapManager.Instance.mapList[0].SpawnAllGraveStone();
		};
		TimeAction.Add(371, () =>
		{
			MapManager.Instance.mapList[0].fog.CloseFog();
		});
	}
	private void LV10022()
	{
		if (IsEasy)
		{
			StartTime = 1370;
		}
		else
		{
			StartTime = 1260;
		}
		BootyPlant = PlantType.Cactus;
		LoadMapTypes = new List<MapType> { MapType.BackYard };
		if (OnlyInfo)
		{
			return;
		}
		dayBgm = BgmType.WateryGraves;
		nightBgm = BgmType.RigorMormist;
		ShowAwardText("你获得了一株新的植物!", "仙人掌", "能发射穿透多个僵尸的子弹\n且能攻击气球僵尸");
		if (IsEasy)
		{
			LvNormalSunNum = 50;
			SetupTime = new Vector2(18f, 24f);
			BigWaveNum = new List<int> { 5, 8 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 2, 3, 6, 10, 16, 14, 18, 26 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.TubeZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DiggerZombie,
					ZombieType.PaperZombie,
					ZombieType.DoorAndCone,
					ZombieType.DolphinriderZombie
				}
			};
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(3);
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
				MapManager.Instance.mapList[0].GraveStoneNum += 5;
				MapManager.Instance.mapList[0].GraveStoneLine = 6;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			};
			TimeAction.Add(376, () =>
			{
				MapManager.Instance.mapList[0].fog.CloseFog();
			});
			return;
		}
		LvNormalSunNum = 50;
		SetupTime = new Vector2(16f, 22f);
		BigWaveNum = new List<int> { 5, 9 };
		Weights = new List<List<int>>
		{
			new List<int> { 1, 2, 2, 6, 8, 24, 16, 20, 26, 35 }
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.TubeConeZombie,
				ZombieType.PaperZombie,
				ZombieType.BucketZombie,
				ZombieType.Polevaulter,
				ZombieType.FootballZombie,
				ZombieType.DiggerZombie,
				ZombieType.DoorAndCone,
				ZombieType.DolphinriderZombie,
				ZombieType.RepeaterZombie
			}
		};
		MapOverAction = () =>
		{
			MapManager.Instance.mapList[0].fog.CreateFog(5);
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].fog.MoveIn();
			MapManager.Instance.mapList[0].GraveStoneNum += 7;
			MapManager.Instance.mapList[0].GraveStoneLine = 6;
			MapManager.Instance.mapList[0].SpawnAllGraveStone();
		};
		TimeAction.Add(376, () =>
		{
			MapManager.Instance.mapList[0].fog.CloseFog();
		});
	}
	private void LV10023()
	{
		if (IsEasy)
		{
			StartTime = 1370;
		}
		else
		{
			StartTime = 1260;
		}
		BootyPlant = PlantType.IceShroom;
		LoadMapTypes = new List<MapType> { MapType.BackYard };
		if (OnlyInfo)
		{
			return;
		}
		dayBgm = BgmType.WateryGraves;
		nightBgm = BgmType.RigorMormist;
		ShowAwardText("你获得了一株新的植物!", "寒冰菇", "暂时使所有敌人无法移动");
		if (IsEasy)
		{
			LvNormalSunNum = 50;
			SetupTime = new Vector2(18f, 24f);
			BigWaveNum = new List<int> { 6 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 2, 3, 4, 8, 14, 28 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.TubeZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.BalloonZombie,
					ZombieType.DiggerZombie
				}
			};
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(3);
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
				MapManager.Instance.mapList[0].GraveStoneNum += 4;
				MapManager.Instance.mapList[0].GraveStoneLine = 5;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			};
			TimeAction.Add(376, () =>
			{
				MapManager.Instance.mapList[0].fog.CloseFog();
			});
			return;
		}
		LvNormalSunNum = 50;
		SetupTime = new Vector2(16f, 22f);
		BigWaveNum = new List<int> { 5, 8 };
		Weights = new List<List<int>>
		{
			new List<int> { 2, 2, 4, 14, 16, 28, 14, 26, 38 }
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.TubeConeZombie,
				ZombieType.PaperZombie,
				ZombieType.BucketZombie,
				ZombieType.Polevaulter,
				ZombieType.FootballZombie,
				ZombieType.BalloonZombie,
				ZombieType.DiggerZombie
			}
		};
		MapOverAction = () =>
		{
			MapManager.Instance.mapList[0].fog.CreateFog(6);
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].fog.MoveIn();
			MapManager.Instance.mapList[0].GraveStoneNum += 6;
			MapManager.Instance.mapList[0].GraveStoneLine = 5;
			MapManager.Instance.mapList[0].SpawnAllGraveStone();
		};
		TimeAction.Add(376, () =>
		{
			MapManager.Instance.mapList[0].fog.CloseFog();
		});
	}
	private void LV10024()
	{
		if (IsEasy)
		{
			StartTime = 1400;
		}
		else
		{
			StartTime = 1300;
		}
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (OnlyInfo)
		{
			return;
		}
		BootySprite = BootySprite.Store;
		ShowAwardText("你获得了一个新的道具!", "商店钥匙", "现在你可以访问疯狂戴夫的商店！");
		BootyEvent = () =>
		{
			if (GameManager.Instance != null && GameManager.Instance.LocalPlayerSave != null &&
			    GameManager.Instance.LocalPlayerSave.StoreLvl < 1)
			{
				GameManager.Instance.LocalPlayerSave.StoreLvl = 1;
			}
		};
		if (IsEasy)
		{
			LvNormalSunNum = 150;
			SetupTime = new Vector2(16f, 20f);
			BigWaveNum = new List<int> { 5, 8 };
			Weights = new List<List<int>>
			{
				new List<int> { 0, 2, 4, 10, 10, 14, 18, 24, 28 },
				new List<int> { 1, 2, 4, 6, 10, 16, 16, 22, 28 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.Polevaulter,
					ZombieType.BalloonZombie,
					ZombieType.FootballZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.TubeZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.BlackFootball,
					ZombieType.PaperZombie,
					ZombieType.DiggerZombie,
					ZombieType.SnorkleZombie
				}
			};
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(4);
				MapManager.Instance.mapList[1].fog.CreateFog(3);
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
				MapManager.Instance.mapList[1].fog.MoveIn();
				MapManager.Instance.mapList[1].GraveStoneNum += 3;
				MapManager.Instance.mapList[1].GraveStoneLine = 6;
				MapManager.Instance.mapList[1].SpawnAllGraveStone();
			};
			TimeAction.Add(372, () =>
			{
				MapManager.Instance.mapList[0].fog.CloseFog();
				MapManager.Instance.mapList[1].fog.CloseFog();
			});
			return;
		}
		LvNormalSunNum = 100;
		SetupTime = new Vector2(8f, 12f);
		BigWaveNum = new List<int> { 5, 8, 11 };
		Weights = new List<List<int>>
		{
			new List<int>
			{
				1, 2, 4, 6, 8, 12, 18, 16, 20, 25,
				30, 45
			},
			new List<int>
			{
				1, 1, 4, 6, 8, 12, 18, 16, 20, 25,
				30, 45
			}
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.Zomboni,
				ZombieType.Polevaulter,
				ZombieType.BlackFootball,
				ZombieType.PaperZombie,
				ZombieType.BalloonZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.TubeZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.PaperZombie,
				ZombieType.Polevaulter,
				ZombieType.FootballZombie,
				ZombieType.DiggerZombie,
				ZombieType.Zomboni,
				ZombieType.SnorkleZombie,
				ZombieType.DolphinriderZombie
			}
		};
		MapOverAction = () =>
		{
			MapManager.Instance.mapList[0].fog.CreateFog(6);
			MapManager.Instance.mapList[1].fog.CreateFog(3);
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].fog.MoveIn();
			MapManager.Instance.mapList[1].fog.MoveIn();
			MapManager.Instance.mapList[0].GraveStoneNum += 4;
			MapManager.Instance.mapList[0].GraveStoneLine = 5;
			MapManager.Instance.mapList[0].SpawnAllGraveStone();
			MapManager.Instance.mapList[1].GraveStoneNum += 3;
			MapManager.Instance.mapList[1].GraveStoneLine = 6;
			MapManager.Instance.mapList[1].SpawnAllGraveStone();
		};
		TimeAction.Add(376, () =>
		{
			MapManager.Instance.mapList[0].fog.CloseFog();
			MapManager.Instance.mapList[1].fog.CloseFog();
		});
	}
	private void LV10025()
	{
		if (IsEasy)
		{
			StartTime = 1412;
		}
		else
		{
			StartTime = 1310;
		}
		BootyPlant = PlantType.Pot;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (OnlyInfo)
		{
			return;
		}
		LvSpStates.Add(LVSpState.SmallZombie);
		dayBgm = BgmType.WateryGraves;
		ShowAwardText("你获得了一株新的植物!", "花盆", "可以让你在屋顶上种植植物");
		if (IsEasy)
		{
			LvNormalSunNum = 250;
			SetupTime = new Vector2(25f, 30f);
			BigWaveNum = new List<int> { 5, 9 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 1, 2, 6, 12, 18, 12, 22, 28, 32 },
				new List<int> { 1, 2, 4, 8, 10, 18, 14, 26, 28, 32 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.PaperZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.TubeZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.Zomboni,
					ZombieType.PaperZombie,
					ZombieType.SnorkleZombie
				}
			};
			return;
		}
		LvNormalSunNum = 100;
		SetupTime = new Vector2(18f, 22f);
		BigWaveNum = new List<int> { 5, 9 };
		Weights = new List<List<int>>
		{
			new List<int> { 1, 2, 4, 6, 12, 22, 20, 28, 34, 45 },
			new List<int> { 2, 2, 4, 6, 15, 20, 18, 26, 28, 42 }
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.Zomboni,
				ZombieType.Polevaulter,
				ZombieType.BlackFootball,
				ZombieType.PaperZombie,
				ZombieType.SnowpeaShooterZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.TubeConeZombie,
				ZombieType.BucketZombie,
				ZombieType.PaperZombie,
				ZombieType.Polevaulter,
				ZombieType.FootballZombie,
				ZombieType.SnorkleZombie
			}
		};
		MapOverAction = () =>
		{
			MapManager.Instance.mapList[0].fog.CreateFog(2);
			MapManager.Instance.mapList[1].fog.CreateFog(3);
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].fog.MoveIn();
			MapManager.Instance.mapList[1].fog.MoveIn();
			MapManager.Instance.mapList[0].GraveStoneNum += 7;
			MapManager.Instance.mapList[0].GraveStoneLine = 6;
			MapManager.Instance.mapList[0].SpawnAllGraveStone();
		};
		TimeAction.Add(381, () =>
		{
			MapManager.Instance.mapList[0].fog.CloseFog();
			MapManager.Instance.mapList[1].fog.CloseFog();
		});
	}
	private void LV10026()
	{
		if (IsEasy)
		{
			StartTime = 360;
		}
		else
		{
			StartTime = 280;
		}
		BootyPlant = PlantType.Cabbagepult;
		LoadMapTypes = new List<MapType> { MapType.Roof };
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			ShowAwardText("你获得了一株新的植物!", "卷心菜投手", "投掷卷心菜来攻击僵尸");
			if (IsEasy)
			{
				LvNormalSunNum = 50;
				SetupTime = new Vector2(12f, 15f);
				BigWaveNum = new List<int> { 6 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 3, 6, 10, 12, 20 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 75;
				SetupTime = new Vector2(10f, 14f);
				BigWaveNum = new List<int> { 5, 8 };
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 6, 8, 10, 22, 16, 20, 32 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.PaperZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.LadderZombie,
						ZombieType.DoorAndCone
					}
				};
			}
		}
	}
	private void LV10027()
	{
		if (IsEasy)
		{
			StartTime = 392;
		}
		else
		{
			StartTime = 290;
		}
		BootyPlant = PlantType.HypnoShroom;
		LoadMapTypes = new List<MapType> { MapType.Roof };
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			ShowAwardText("你获得了一株新的植物!", "魅惑菇", "让一只僵尸为你作战");
			if (IsEasy)
			{
				LvNormalSunNum = 50;
				SetupTime = new Vector2(12f, 15f);
				BigWaveNum = new List<int> { 5, 8 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 6, 10, 12, 16, 12, 22, 30 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.BungiZombie,
						ZombieType.Polevaulter
					}
				};
			}
			else
			{
				LvNormalSunNum = 75;
				SetupTime = new Vector2(8f, 12f);
				BigWaveNum = new List<int> { 5, 8 };
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 4, 6, 12, 24, 20, 28, 42 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.PaperZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.BlackFootball,
						ZombieType.BungiZombie,
						ZombieType.CabbagepultZombie
					}
				};
			}
		}
	}
	private void LV10028()
	{
		if (IsEasy)
		{
			StartTime = 437;
		}
		else
		{
			StartTime = 312;
		}
		BootyPlant = PlantType.Tallnut;
		LoadMapTypes = new List<MapType> { MapType.Roof };
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			ShowAwardText("你获得了一株新的植物!", "高坚果", "不会被跳过的坚实堡垒");
			if (IsEasy)
			{
				LvNormalSunNum = 50;
				SetupTime = new Vector2(12f, 15f);
				BigWaveNum = new List<int> { 6 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 2, 6, 10, 12, 20 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.Polevaulter,
						ZombieType.PogoZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 75;
				SetupTime = new Vector2(16f, 22f);
				BigWaveNum = new List<int> { 5, 8 };
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 6, 8, 14, 24, 16, 25, 38 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.PogoZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.PogoZombie,
						ZombieType.BungiZombie
					}
				};
			}
		}
	}
	private void LV10029()
	{
		if (IsEasy)
		{
			StartTime = 454;
		}
		else
		{
			StartTime = 369;
		}
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.Roof
		};
		if (OnlyInfo)
		{
			return;
		}
		dayBgm = BgmType.GrazeTheRoof;
		BootySprite = BootySprite.ZombieNote;
		ShowAwardText("你获得了一个新的道具!", "纸条", "大战将要到来");
		BootyEvent = () =>
		{
			if (GameManager.Instance.LocalPlayerSave.CardSlotNum < 9)
			{
				GameManager.Instance.LocalPlayerSave.CardSlotNum = 9;
			}
		};
		if (IsEasy)
		{
			LvNormalSunNum = 150;
			SetupTime = new Vector2(12f, 15f);
			BigWaveNum = new List<int> { 5, 8 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 0, 2, 4, 10, 14, 12, 20, 30 },
				new List<int> { 0, 2, 2, 4, 6, 14, 10, 16, 20 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorAndCone,
					ZombieType.Polevaulter,
					ZombieType.FootballZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.PogoZombie,
					ZombieType.Polevaulter,
					ZombieType.DoorZombie
				}
			};
		}
		else
		{
			LvNormalSunNum = 100;
			SetupTime = new Vector2(8f, 12f);
			BigWaveNum = new List<int> { 5, 8 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 2, 4, 6, 10, 22, 15, 28, 45 },
				new List<int> { 2, 2, 4, 6, 8, 18, 15, 28, 45 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.Zomboni,
					ZombieType.Polevaulter,
					ZombieType.BlackFootball,
					ZombieType.PaperZombie,
					ZombieType.PogoZombie,
					ZombieType.Zomboni,
					ZombieType.SnowpeaShooterZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.PaperZombie,
					ZombieType.Polevaulter,
					ZombieType.FootballZombie,
					ZombieType.PogoZombie
				}
			};
		}
	}
	private void LV10030()
	{
		if (IsEasy)
		{
			StartTime = 491;
		}
		else
		{
			StartTime = 372;
		}
		BootyPlant = PlantType.Jalapeno;
		LoadMapTypes = new List<MapType>
		{
			MapType.BackYard,
			MapType.Roof
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Wind, 2, 30)
		};
		if (OnlyInfo)
		{
			return;
		}
		dayBgm = BgmType.GrazeTheRoof;
		nightBgm = BgmType.RigorMormist;
		ShowAwardText("你获得了一株新的植物!", "火爆辣椒", "消灭整行的敌人");
		WaterZombieNum = 4;
		WaterZombie = new List<ZombieType>
		{
			ZombieType.TubeZombie,
			ZombieType.TubeConeZombie,
			ZombieType.TubeBucketZombie
		};
		if (IsEasy)
		{
			LvNormalSunNum = 150;
			SetupTime = new Vector2(12f, 15f);
			BigWaveNum = new List<int> { 6, 11 };
			Weights = new List<List<int>>
			{
				new List<int>
				{
					1, 0, 2, 4, 12, 14, 18, 12, 18, 22,
					20, 34
				},
				new List<int>
				{
					0, 2, 4, 4, 8, 12, 18, 10, 18, 22,
					20, 28
				}
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.TubeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.Polevaulter,
					ZombieType.FootballZombie,
					ZombieType.DolphinriderZombie,
					ZombieType.SnorkleZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.PogoZombie,
					ZombieType.BungiZombie,
					ZombieType.PaperZombie
				}
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum += 3;
				MapManager.Instance.mapList[0].GraveStoneLine = 6;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			};
			return;
		}
		LvNormalSunNum = 100;
		SetupTime = new Vector2(8f, 12f);
		BigWaveNum = new List<int> { 5, 8, 11 };
		Weights = new List<List<int>>
		{
			new List<int>
			{
				1, 2, 6, 8, 12, 18, 16, 20, 25, 20,
				20, 42
			},
			new List<int>
			{
				1, 3, 4, 8, 12, 18, 16, 20, 25, 18,
				25, 42
			}
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.TubeZombie,
				ZombieType.BucketZombie,
				ZombieType.DolphinriderZombie,
				ZombieType.Polevaulter,
				ZombieType.BlackFootball,
				ZombieType.PaperZombie,
				ZombieType.Gargantuar,
				ZombieType.DiggerZombie,
				ZombieType.SnorkleZombie,
				ZombieType.PeaShooterZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.PaperZombie,
				ZombieType.Polevaulter,
				ZombieType.FootballZombie,
				ZombieType.PogoZombie,
				ZombieType.BungiZombie,
				ZombieType.DoorAndBucket,
				ZombieType.SunflowerZombie
			}
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].GraveStoneNum += 8;
			MapManager.Instance.mapList[0].GraveStoneLine = 5;
			MapManager.Instance.mapList[0].SpawnAllGraveStone();
		};
	}
	private void LV10031()
	{
		if (IsEasy)
		{
			StartTime = 542;
		}
		else
		{
			StartTime = 450;
		}
		BootyPlant = PlantType.Umbrellaleaf;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.Roof
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			ShowAwardText("你获得了一株新的植物!", "萝卜伞", "保护周围植物不被投石车伤害");
			if (IsEasy)
			{
				LvNormalSunNum = 100;
				SetupTime = new Vector2(12f, 15f);
				BigWaveNum = new List<int> { 6 };
				Weights = new List<List<int>>
				{
					new List<int> { 0, 1, 2, 4, 12, 14, 18 },
					new List<int> { 1, 2, 4, 4, 8, 12, 18 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.CatapultZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 50;
				SetupTime = new Vector2(8f, 12f);
				BigWaveNum = new List<int> { 5, 8 };
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 4, 8, 12, 22, 16, 20, 38 },
					new List<int> { 1, 2, 6, 8, 12, 18, 16, 26, 38 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.BlackFootball,
						ZombieType.PaperZombie,
						ZombieType.CatapultZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.PaperZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.CatapultZombie
					}
				};
			}
		}
	}
	private void LV10032()
	{
		if (IsEasy)
		{
			StartTime = 620;
		}
		else
		{
			StartTime = 563;
		}
		BootyPlant = PlantType.Cornpult;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.Roof
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 3, 5),
			new FutureWeather(WeatherType.Hail, 3, 30)
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			ShowAwardText("你获得了一株新的植物!", "玉米投手", "投掷玉米粒和黄油");
			if (IsEasy)
			{
				LvNormalSunNum = 100;
				SetupTime = new Vector2(12f, 15f);
				BigWaveNum = new List<int> { 5, 8 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 12, 14, 18, 12, 16, 22 },
					new List<int> { 0, 1, 2, 8, 12, 18, 10, 15, 20 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorZombie,
						ZombieType.Polevaulter,
						ZombieType.Zomboni,
						ZombieType.CatapultZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.CatapultZombie,
						ZombieType.BungiZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 50;
				SetupTime = new Vector2(8f, 12f);
				BigWaveNum = new List<int> { 5, 8 };
				Weights = new List<List<int>>
				{
					new List<int> { 2, 4, 6, 8, 18, 22, 16, 28, 30 },
					new List<int> { 1, 3, 6, 8, 18, 25, 16, 22, 38 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.BlackFootball,
						ZombieType.PaperZombie,
						ZombieType.BungiZombie,
						ZombieType.CatapultZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.PaperZombie,
						ZombieType.Polevaulter,
						ZombieType.BlackFootball,
						ZombieType.BungiZombie,
						ZombieType.CatapultZombie,
						ZombieType.PogoZombie
					}
				};
			}
		}
	}
	private void LV10033()
	{
		if (IsEasy)
		{
			StartTime = 674;
		}
		else
		{
			StartTime = 592;
		}
		BootyPlant = PlantType.ScaredyShroom;
		LoadMapTypes = new List<MapType>
		{
			MapType.BackYard,
			MapType.Roof
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			nightBgm = BgmType.RigorMormist;
			ShowAwardText("你获得了一株新的植物!", "胆小菇", "攻击整行的僵尸");
			if (IsEasy)
			{
				LvNormalSunNum = 100;
				SetupTime = new Vector2(18f, 20f);
				BigWaveNum = new List<int> { 7 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 2, 2, 4, 12, 14, 28 },
					new List<int> { 0, 1, 2, 4, 4, 8, 12, 32 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.TubeZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorZombie,
						ZombieType.Polevaulter,
						ZombieType.SnorkleZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Gargantuar
					}
				};
			}
			else
			{
				LvNormalSunNum = 50;
				SetupTime = new Vector2(15f, 18f);
				BigWaveNum = new List<int> { 5, 8 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 6, 8, 12, 22, 16, 28, 30 },
					new List<int> { 1, 4, 6, 8, 12, 22, 16, 22, 38 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.TubeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.BlackFootball,
						ZombieType.Gargantuar,
						ZombieType.BungiZombie,
						ZombieType.SnorkleZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.PaperZombie,
						ZombieType.Polevaulter,
						ZombieType.Gargantuar,
						ZombieType.GargantuarInjured,
						ZombieType.CatapultZombie
					}
				};
			}
		}
	}
	private void LV10034()
	{
		if (IsEasy)
		{
			StartTime = 722;
		}
		else
		{
			StartTime = 699;
		}
		LoadMapTypes = new List<MapType>
		{
			MapType.BackYard,
			MapType.Roof
		};
		if (OnlyInfo)
		{
			return;
		}
		dayBgm = BgmType.GrazeTheRoof;
		nightBgm = BgmType.RigorMormist;
		ShowAwardText("你获得了一个新的道具!", "奖杯", "沼泽关卡已开启");
		BootyEvent = () =>
		{
			GameManager.Instance.LocalPlayerSave.SwampOpen = true;
		};
		WaterZombieNum = 4;
		WaterZombie = new List<ZombieType>
		{
			ZombieType.TubeZombie,
			ZombieType.TubeConeZombie,
			ZombieType.TubeBucketZombie
		};
		if (IsEasy)
		{
			LvNormalSunNum = 100;
			SetupTime = new Vector2(16f, 20f);
			BigWaveNum = new List<int> { 5, 9 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 2, 2, 4, 12, 18, 10, 12, 16, 22 },
				new List<int> { 0, 1, 4, 4, 8, 18, 12, 10, 15, 25 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.TubeZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorZombie,
					ZombieType.Polevaulter,
					ZombieType.BalloonZombie,
					ZombieType.Gargantuar,
					ZombieType.SnorkleZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.Gargantuar
				}
			};
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(3);
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
			};
			TimeAction.Add(367, () =>
			{
				MapManager.Instance.mapList[0].fog.CloseFog();
			});
			return;
		}
		LvNormalSunNum = 50;
		SetupTime = new Vector2(15f, 20f);
		BigWaveNum = new List<int> { 5, 8 };
		Weights = new List<List<int>>
		{
			new List<int> { 1, 2, 4, 8, 12, 22, 16, 28, 35 },
			new List<int> { 2, 2, 4, 8, 12, 18, 16, 22, 35 }
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.TubeZombie,
				ZombieType.BucketZombie,
				ZombieType.Polevaulter,
				ZombieType.Zomboni,
				ZombieType.Gargantuar,
				ZombieType.CatapultZombie,
				ZombieType.BalloonZombie,
				ZombieType.SnorkleZombie,
				ZombieType.DolphinriderZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.PaperZombie,
				ZombieType.Polevaulter,
				ZombieType.GargantuarHelmet,
				ZombieType.BungiZombie,
				ZombieType.Gargantuar
			}
		};
		MapOverAction = () =>
		{
			MapManager.Instance.mapList[0].fog.CreateFog(5);
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].fog.MoveIn();
		};
		TimeAction.Add(367, () =>
		{
			MapManager.Instance.mapList[0].fog.CloseFog();
		});
	}
	private void LV10035()
	{
		if (IsEasy)
		{
			StartTime = 762;
		}
		else
		{
			StartTime = 739;
		}
		BootyPlant = PlantType.Starfruit;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.Roof
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			ShowAwardText("你获得了一株新的植物!", "杨桃", "朝五个方向发射发光的星星");
			if (IsEasy)
			{
				LvNormalSunNum = 150;
				SetupTime = new Vector2(16f, 20f);
				BigWaveNum = new List<int> { 6 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 0, 2, 8, 12, 14, 25 },
					new List<int> { 0, 1, 2, 4, 8, 12, 22 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.PogoZombie,
						ZombieType.JacksonZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.PogoZombie,
						ZombieType.PogoZombie,
						ZombieType.PogoZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 100;
				SetupTime = new Vector2(10f, 15f);
				BigWaveNum = new List<int> { 5, 8 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 8, 12, 22, 16, 22, 35 },
					new List<int> { 1, 2, 4, 6, 12, 18, 16, 22, 40 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.PogoZombie,
						ZombieType.PogoZombie,
						ZombieType.BungiZombie,
						ZombieType.JacksonZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.PogoZombie,
						ZombieType.BungiZombie,
						ZombieType.PogoZombie
					}
				};
			}
		}
	}
	private void LV10036()
	{
		if (IsEasy)
		{
			StartTime = 830;
		}
		else
		{
			StartTime = 720;
		}
		BootyPlant = PlantType.Pumpkin;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 10, 0)
		};
		if (!OnlyInfo)
		{
			nightBgm = BgmType.RigorMormist;
			ShowAwardText("你获得了一株新的植物!", "南瓜头", "可以用来保护其他植物");
			if (IsEasy)
			{
				LvNormalSunNum = 100;
				SetupTime = new Vector2(16f, 20f);
				BigWaveNum = new List<int> { 5, 9 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 0, 2, 4, 12, 18, 12, 12, 10, 22 },
					new List<int> { 0, 1, 2, 4, 8, 16, 12, 10, 15, 28 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.JacksonZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.TubeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.SnorkleZombie,
						ZombieType.GargantuarInjured
					}
				};
			}
			else
			{
				LvNormalSunNum = 75;
				SetupTime = new Vector2(10f, 15f);
				BigWaveNum = new List<int> { 5, 8, 11 };
				WaterZombieNum = 4;
				WaterZombie = new List<ZombieType>
				{
					ZombieType.TubeZombie,
					ZombieType.TubeConeZombie,
					ZombieType.TubeBucketZombie
				};
				Weights = new List<List<int>>
				{
					new List<int>
					{
						2, 2, 4, 8, 12, 22, 16, 22, 28, 15,
						25, 40
					},
					new List<int>
					{
						1, 2, 4, 8, 12, 18, 16, 22, 30, 20,
						25, 35
					}
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.Gargantuar,
						ZombieType.PaperZombie,
						ZombieType.DiggerZombie,
						ZombieType.JacksonZombie,
						ZombieType.PeaShooterZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.TubeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.SnorkleZombie,
						ZombieType.GargantuarHelmet,
						ZombieType.CatapultZombie,
						ZombieType.JacksonZombie
					}
				};
			}
		}
	}
	private void LV10037()
	{
		if (IsEasy)
		{
			StartTime = 1020;
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Rain, 3, 0),
				new FutureWeather(WeatherType.Thunder, 10, 240)
			};
		}
		else
		{
			StartTime = 912;
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Rain, 3, 0),
				new FutureWeather(WeatherType.Thunder, 10, 182)
			};
		}
		BootyPlant = PlantType.Clematis;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		WaterZombieNum = 4;
		WaterZombie = new List<ZombieType>
		{
			ZombieType.TubeZombie,
			ZombieType.TubeConeZombie,
			ZombieType.TubeBucketZombie
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.WateryGraves;
			ShowAwardText("你获得了一株新的植物!", "铁线莲", "大范围吸收雷电");
			if (IsEasy)
			{
				LvNormalSunNum = 100;
				SetupTime = new Vector2(16f, 20f);
				BigWaveNum = new List<int> { 8 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 0, 2, 2, 4, 12, 14, 14, 18 },
					new List<int> { 0, 1, 2, 4, 4, 8, 12, 18, 22 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorZombie,
						ZombieType.Polevaulter
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.TubeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 50;
				SetupTime = new Vector2(10f, 15f);
				BigWaveNum = new List<int> { 6, 9 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 6, 8, 12, 22, 16, 22, 35 },
					new List<int> { 0, 2, 4, 6, 8, 12, 18, 16, 22, 40 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorZombie,
						ZombieType.Polevaulter,
						ZombieType.BalloonZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.TubeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorZombie,
						ZombieType.Gargantuar,
						ZombieType.CatapultZombie,
						ZombieType.SnorkleZombie
					}
				};
			}
		}
	}
	private void LV10038()
	{
		if (IsEasy)
		{
			StartTime = 1021;
		}
		else
		{
			StartTime = 915;
		}
		BootyPlant = PlantType.Magnetshroom;
		LoadMapTypes = new List<MapType>
		{
			MapType.BackYard,
			MapType.Roof
		};
		if (OnlyInfo)
		{
			return;
		}
		dayBgm = BgmType.GrazeTheRoof;
		nightBgm = BgmType.RigorMormist;
		ShowAwardText("你获得了一株新的植物!", "磁力菇", "吸取僵尸的金属装备");
		if (IsEasy)
		{
			LvNormalSunNum = 100;
			SetupTime = new Vector2(16f, 20f);
			BigWaveNum = new List<int> { 6 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 0, 2, 4, 12, 14, 18 },
				new List<int> { 0, 2, 4, 8, 10, 14, 22 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.TubeConeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.Polevaulter,
					ZombieType.JackboxZombie,
					ZombieType.DolphinriderZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.JackboxZombie,
					ZombieType.Zomboni
				}
			};
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(3);
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
			};
			TimeAction.Add(367, () =>
			{
				MapManager.Instance.mapList[0].fog.CloseFog();
			});
			return;
		}
		LvNormalSunNum = 50;
		SetupTime = new Vector2(10f, 15f);
		BigWaveNum = new List<int> { 5, 8 };
		Weights = new List<List<int>>
		{
			new List<int> { 1, 2, 4, 8, 12, 22, 16, 22, 35 },
			new List<int> { 2, 3, 6, 8, 12, 22, 16, 22, 40 }
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.NormalZombie,
				ZombieType.TubeConeZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.DoorZombie,
				ZombieType.Polevaulter,
				ZombieType.JackboxZombie,
				ZombieType.DolphinriderZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.DoorZombie,
				ZombieType.JackboxZombie,
				ZombieType.Zomboni,
				ZombieType.Gargantuar
			}
		};
		MapOverAction = () =>
		{
			MapManager.Instance.mapList[0].fog.CreateFog(6);
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].fog.MoveIn();
		};
		TimeAction.Add(375, () =>
		{
			MapManager.Instance.mapList[0].fog.CloseFog();
		});
	}
	private void LV10039()
	{
		if (IsEasy)
		{
			StartTime = 1045;
		}
		else
		{
			StartTime = 930;
		}
		LoadMapTypes = new List<MapType>
		{
			MapType.BackYard,
			MapType.Roof
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Wind, 1, 0),
			new FutureWeather(WeatherType.Wind, 3, 36),
			new FutureWeather(WeatherType.Wind, 5, 140)
		};
		if (OnlyInfo)
		{
			return;
		}
		WaterZombieNum = 4;
		WaterZombie = new List<ZombieType>
		{
			ZombieType.TubeZombie,
			ZombieType.TubeConeZombie,
			ZombieType.TubeBucketZombie
		};
		dayBgm = BgmType.GrazeTheRoof;
		nightBgm = BgmType.RigorMormist;
		BootySprite = BootySprite.ZombieNote;
		ShowAwardText("你获得了一个新的道具!", "纸条", "规模更大的战斗即将来袭");
		if (IsEasy)
		{
			LvNormalSunNum = 100;
			SetupTime = new Vector2(16f, 20f);
			BigWaveNum = new List<int> { 5, 9 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 1, 2, 4, 12, 16, 12, 20, 18, 28 },
				new List<int> { 0, 1, 3, 4, 8, 22, 17, 20, 12, 34 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.TubeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.Polevaulter,
					ZombieType.JackboxZombie,
					ZombieType.SnorkleZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.JackboxZombie,
					ZombieType.Zomboni,
					ZombieType.GargantuarInjured
				}
			};
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(5);
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
				MapManager.Instance.mapList[0].GraveStoneNum += 4;
				MapManager.Instance.mapList[0].GraveStoneLine = 6;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			};
			TimeAction.Add(343, () =>
			{
				MapManager.Instance.mapList[0].fog.CloseFog();
			});
		}
		else
		{
			LvNormalSunNum = 50;
			SetupTime = new Vector2(10f, 15f);
			BigWaveNum = new List<int> { 5, 8 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 2, 4, 12, 14, 26, 22, 28, 45 },
				new List<int> { 0, 2, 6, 10, 18, 26, 22, 28, 38 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.TubeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.Polevaulter,
					ZombieType.JackboxZombie,
					ZombieType.Gargantuar,
					ZombieType.SnorkleZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.JackboxZombie,
					ZombieType.Zomboni,
					ZombieType.Gargantuar
				}
			};
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(6);
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
				MapManager.Instance.mapList[0].GraveStoneNum += 8;
				MapManager.Instance.mapList[0].GraveStoneLine = 5;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			};
			TimeAction.Add(353, () =>
			{
				MapManager.Instance.mapList[0].fog.CloseFog();
			});
		}
	}
	private void LV10040()
	{
		if (IsEasy)
		{
			StartTime = 1048;
		}
		else
		{
			StartTime = 947;
		}
		BootyPlant = PlantType.DoomShroom;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard,
			MapType.Roof
		};
		if (OnlyInfo)
		{
			return;
		}
		ShowAwardText("你获得了一株新的植物!", "毁灭菇", "摧毁大范围的僵尸");
		if (IsEasy)
		{
			LvNormalSunNum = 100;
			SetupTime = new Vector2(16f, 20f);
			BigWaveNum = new List<int> { 7 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 1, 2, 2, 4, 12, 14, 22 },
				new List<int> { 1, 0, 1, 2, 4, 12, 14, 18 },
				new List<int> { 0, 1, 2, 4, 4, 8, 12, 22 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.Polevaulter
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.TubeConeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.Polevaulter,
					ZombieType.Zomboni
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.CatapultZombie
				}
			};
			return;
		}
		LvNormalSunNum = 50;
		SetupTime = new Vector2(10f, 15f);
		BigWaveNum = new List<int> { 6, 9 };
		Weights = new List<List<int>>
		{
			new List<int> { 1, 2, 4, 6, 8, 12, 22, 16, 22, 45 },
			new List<int> { 1, 2, 4, 6, 8, 12, 22, 16, 22, 35 },
			new List<int> { 0, 2, 4, 6, 8, 12, 18, 16, 22, 30 }
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.DoorZombie,
				ZombieType.Polevaulter,
				ZombieType.GargantuarInjured,
				ZombieType.FootballZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.TubeConeZombie,
				ZombieType.BucketZombie,
				ZombieType.DoorZombie,
				ZombieType.Polevaulter,
				ZombieType.Zomboni,
				ZombieType.Gargantuar
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.DoorZombie,
				ZombieType.CatapultZombie,
				ZombieType.BlackFootball,
				ZombieType.Gargantuar
			}
		};
		MapOverAction = () =>
		{
			MapManager.Instance.mapList[0].fog.CreateFog(3);
			MapManager.Instance.mapList[1].fog.CreateFog(5);
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].fog.MoveIn();
			MapManager.Instance.mapList[1].fog.MoveIn();
		};
		TimeAction.Add(389, () =>
		{
			MapManager.Instance.mapList[0].fog.CloseFog();
			MapManager.Instance.mapList[1].fog.CloseFog();
		});
	}
	private void LV10041()
	{
		if (IsEasy)
		{
			StartTime = 1100;
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Snow, 2, 0),
				new FutureWeather(WeatherType.Snow, 5, 225)
			};
		}
		else
		{
			StartTime = 950;
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Snow, 3, 0),
				new FutureWeather(WeatherType.Snow, 7, 225)
			};
		}
		BootyPlant = PlantType.SnowPea;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (!OnlyInfo)
		{
			nightBgm = BgmType.RigorMormist;
			ShowAwardText("你获得了一株新的植物!", "寒冰射手", "降低僵尸移动速度");
			if (IsEasy)
			{
				LvNormalSunNum = 75;
				SetupTime = new Vector2(16f, 20f);
				BigWaveNum = new List<int> { 7 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 0, 2, 2, 4, 12, 14, 18 },
					new List<int> { 0, 1, 2, 4, 4, 8, 12, 22 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.TubeConeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorAndCone
					}
				};
			}
			else
			{
				LvNormalSunNum = 50;
				SetupTime = new Vector2(10f, 15f);
				BigWaveNum = new List<int> { 6, 9 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 6, 8, 12, 22, 16, 22, 35 },
					new List<int> { 1, 2, 4, 6, 8, 12, 18, 16, 22, 35 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorAndBucket,
						ZombieType.Polevaulter,
						ZombieType.Gargantuar
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorZombie,
						ZombieType.PaperZombie,
						ZombieType.Zomboni
					}
				};
			}
		}
	}
	private void LV10042()
	{
		if (IsEasy)
		{
			StartTime = 1165;
		}
		else
		{
			StartTime = 970;
		}
		BootyPlant = PlantType.ThreePeater;
		LoadMapTypes = new List<MapType>
		{
			MapType.BackYard,
			MapType.Roof
		};
		if (!OnlyInfo)
		{
			ShowAwardText("你获得了一株新的植物!", "三线射手", "同时向3条线发射豌豆");
			if (IsEasy)
			{
				LvNormalSunNum = 100;
				SetupTime = new Vector2(12f, 15f);
				BigWaveNum = new List<int> { 7 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 0, 2, 2, 4, 12, 14, 18 },
					new List<int> { 0, 1, 2, 4, 4, 8, 12, 22 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.TubeZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorAndBucket,
						ZombieType.FootballZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorAndCone,
						ZombieType.LadderZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 50;
				SetupTime = new Vector2(10f, 15f);
				BigWaveNum = new List<int> { 6, 9 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 8, 8, 12, 24, 20, 32, 35 },
					new List<int> { 2, 3, 4, 8, 10, 12, 28, 16, 32, 45 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.TubeDoorConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorAndBucket,
						ZombieType.Polevaulter,
						ZombieType.BlackFootball,
						ZombieType.BalloonZombie,
						ZombieType.Zomboni
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorAndBucket,
						ZombieType.LadderZombie,
						ZombieType.Gargantuar,
						ZombieType.JackboxZombie
					}
				};
			}
		}
	}
	private void LV10043()
	{
		if (IsEasy)
		{
			StartTime = 1045;
		}
		else
		{
			StartTime = 930;
		}
		BootyPlant = PlantType.Garlic;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (OnlyInfo)
		{
			return;
		}
		ShowAwardText("你获得了一株新的植物!", "大蒜", "使吃它的僵尸换行");
		WaterZombieNum = 4;
		WaterZombie = new List<ZombieType>
		{
			ZombieType.TubeZombie,
			ZombieType.TubeConeZombie,
			ZombieType.TubeBucketZombie
		};
		if (IsEasy)
		{
			LvNormalSunNum = 100;
			SetupTime = new Vector2(12f, 15f);
			BigWaveNum = new List<int> { 5, 8 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 0, 2, 4, 12, 18, 12, 18, 35 },
				new List<int> { 0, 1, 2, 4, 8, 12, 12, 20, 28 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.Polevaulter,
					ZombieType.LadderZombie,
					ZombieType.BlackFootball
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.TubeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorAndCone,
					ZombieType.LadderZombie,
					ZombieType.Zomboni,
					ZombieType.Gargantuar,
					ZombieType.JacksonZombie,
					ZombieType.DolphinriderZombie
				}
			};
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(5);
				MapManager.Instance.mapList[1].fog.CreateFog(3);
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
				MapManager.Instance.mapList[1].fog.MoveIn();
				MapManager.Instance.mapList[0].GraveStoneNum += 6;
				MapManager.Instance.mapList[0].GraveStoneLine = 6;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			};
			TimeAction.Add(349, () =>
			{
				MapManager.Instance.mapList[0].fog.CloseFog();
				MapManager.Instance.mapList[1].fog.CloseFog();
			});
			return;
		}
		LvNormalSunNum = 50;
		SetupTime = new Vector2(10f, 15f);
		BigWaveNum = new List<int> { 5, 8 };
		Weights = new List<List<int>>
		{
			new List<int> { 1, 2, 4, 8, 12, 22, 16, 22, 35 },
			new List<int> { 0, 1, 2, 6, 8, 18, 16, 22, 45 }
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.DoorZombie,
				ZombieType.Polevaulter,
				ZombieType.JackboxZombie,
				ZombieType.LadderZombie,
				ZombieType.DiggerZombie,
				ZombieType.SnowRepeaterZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.TubeConeZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.DoorAndBucket,
				ZombieType.Polevaulter,
				ZombieType.JackboxZombie,
				ZombieType.Zomboni,
				ZombieType.Gargantuar,
				ZombieType.LadderZombie,
				ZombieType.DiggerZombie,
				ZombieType.JacksonZombie,
				ZombieType.DolphinriderZombie
			}
		};
		MapOverAction = () =>
		{
			MapManager.Instance.mapList[0].fog.CreateFog(7);
			MapManager.Instance.mapList[1].fog.CreateFog(3);
		};
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].fog.MoveIn();
			MapManager.Instance.mapList[1].fog.MoveIn();
			MapManager.Instance.mapList[0].GraveStoneNum += 8;
			MapManager.Instance.mapList[0].GraveStoneLine = 5;
			MapManager.Instance.mapList[0].SpawnAllGraveStone();
		};
		TimeAction.Add(357, () =>
		{
			MapManager.Instance.mapList[0].fog.CloseFog();
			MapManager.Instance.mapList[1].fog.CloseFog();
		});
	}
	private void LV10044()
	{
		StartTime = 1148;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard,
			MapType.Roof
		};
		if (OnlyInfo)
		{
			return;
		}
		BootySprite = BootySprite.Taco;
		ShowAwardText("你获得了一个新的道具!", "玉米卷", "戴夫商店已出现新的货物");
		FirstBootyEvent = () =>
		{
			if (Coinbank.Instance != null)
				Coinbank.Instance.ShowCoinbank();
			if (PlayerManager.Instance != null)
				PlayerManager.Instance.Money += 1000;
			if (GameManager.Instance != null && GameManager.Instance.LocalPlayerSave != null &&
			    GameManager.Instance.LocalPlayerSave.StoreLvl < 2)
			{
				GameManager.Instance.LocalPlayerSave.StoreLvl = 2;
			}
		};
		BootyEvent = () =>
		{
			if (GameManager.Instance != null && GameManager.Instance.LocalPlayerSave != null &&
			    GameManager.Instance.LocalPlayerSave.StoreLvl < 2)
			{
				GameManager.Instance.LocalPlayerSave.StoreLvl = 2;
			}
		};
		dayBgm = BgmType.WateryGraves;
		nightBgm = BgmType.RigorMormist;
		if (IsEasy)
		{
			LvNormalSunNum = 150;
			SetupTime = new Vector2(20f, 22f);
			Weights = new List<List<int>>
			{
				new List<int> { 1, 0, 3, 8, 8, 12, 26, 18, 25, 35 },
				new List<int> { 0, 1, 3, 8, 6, 12, 20, 20, 28, 32 },
				new List<int> { 0, 1, 2, 8, 10, 20, 25, 15, 25, 28 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.Polevaulter,
					ZombieType.PaperZombie,
					ZombieType.ConeZombie,
					ZombieType.GargantuarInjured,
					ZombieType.BucketZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.TubeConeZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorAndCone,
					ZombieType.Gargantuar,
					ZombieType.FootballZombie,
					ZombieType.SnorkleZombie,
					ZombieType.DolphinriderZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.Polevaulter,
					ZombieType.JackboxZombie,
					ZombieType.CatapultZombie,
					ZombieType.Gargantuar,
					ZombieType.LadderZombie
				}
			};
			BigWaveNum = new List<int> { 3, 6, 9 };
		}
		else
		{
			LvNormalSunNum = 100;
			SetupTime = new Vector2(15f, 18f);
			Weights = new List<List<int>>
			{
				new List<int> { 1, 2, 3, 8, 8, 12, 22, 18, 35, 45 },
				new List<int> { 1, 1, 3, 8, 6, 12, 20, 25, 28, 38 },
				new List<int> { 1, 2, 3, 12, 10, 20, 25, 15, 30, 48 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.Polevaulter,
					ZombieType.PaperZombie,
					ZombieType.ConeZombie,
					ZombieType.GargantuarInjured,
					ZombieType.BlackFootball,
					ZombieType.CatapultZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.TubeConeZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorAndCone,
					ZombieType.Gargantuar,
					ZombieType.FootballZombie,
					ZombieType.GargantuarHelmet,
					ZombieType.SnorkleZombie,
					ZombieType.DolphinriderZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.Polevaulter,
					ZombieType.JackboxZombie,
					ZombieType.CatapultZombie,
					ZombieType.Gargantuar,
					ZombieType.BlackFootball,
					ZombieType.LadderZombie
				}
			};
			BigWaveNum = new List<int> { 3, 6, 9 };
		}
	}
	private void LV10045()
	{
		dayBgm = BgmType.GrazeTheRoof;
		nightBgm = BgmType.MoonGrains;
		if (IsEasy)
		{
			StartTime = 1045;
		}
		else
		{
			StartTime = 930;
		}
		BootyPlant = PlantType.Blover;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.Roof
		};
		if (OnlyInfo)
		{
			return;
		}
		CurrSeedBankType = SeedBankType.MoonBank;
		ShowAwardText("你获得了一株新的植物!", "三叶草", "吹走浓雾且推动僵尸");
		WaterZombieNum = 4;
		WaterZombie = new List<ZombieType>
		{
			ZombieType.TubeZombie,
			ZombieType.TubeConeZombie,
			ZombieType.TubeBucketZombie
		};
		if (IsEasy)
		{
			LvNormalSunNum = 200;
			SetupTime = new Vector2(22f, 25f);
			Weights = new List<List<int>>
			{
				new List<int> { 1, 1, 3, 12, 8, 12, 18, 15, 18, 22 },
				new List<int> { 0, 1, 3, 8, 10, 18, 18, 15, 20, 20 }
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum += 3;
				MapManager.Instance.mapList[0].GraveStoneLine = 6;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			};
		}
		else
		{
			LvNormalSunNum = 100;
			SetupTime = new Vector2(18f, 22f);
			Weights = new List<List<int>>
			{
				new List<int> { 1, 2, 6, 4, 8, 12, 22, 20, 25, 40 },
				new List<int> { 1, 2, 4, 10, 10, 18, 18, 15, 20, 30 }
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum += 5;
				MapManager.Instance.mapList[0].GraveStoneLine = 8;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			};
		}
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.PaperZombie,
				ZombieType.Polevaulter,
				ZombieType.Zomboni,
				ZombieType.ConeZombie,
				ZombieType.GargantuarInjured,
				ZombieType.JacksonZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.PaperZombie,
				ZombieType.DoorAndCone,
				ZombieType.CatapultZombie,
				ZombieType.Gargantuar
			}
		};
		BigWaveNum = new List<int> { 3, 6, 9 };
	}
	private void LV10046()
	{
		LvNormalSunNum = 75;
		StartTime = 880;
		BootyPlant = PlantType.Squash;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (IsEasy)
		{
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Snow, 2, 0),
				new FutureWeather(WeatherType.Snow, 5, 200),
				new FutureWeather(WeatherType.Snow, 8, 403)
			};
		}
		else
		{
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Snow, 2, 0),
				new FutureWeather(WeatherType.Snow, 7, 125),
				new FutureWeather(WeatherType.Snow, 10, 340)
			};
		}
		if (OnlyInfo)
		{
			return;
		}
		ShowAwardText("你获得了一株新的植物!", "窝瓜", "压扁第一个靠近它的僵尸");
		if (IsEasy)
		{
			SetupTime = new Vector2(15f, 20f);
			Weights = new List<List<int>>
			{
				new List<int>
				{
					0, 1, 2, 3, 4, 8, 20, 12, 20, 22,
					28
				},
				new List<int>
				{
					1, 2, 2, 2, 4, 8, 16, 10, 18, 16,
					20, 30
				}
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.BucketZombie,
					ZombieType.Polevaulter,
					ZombieType.GargantuarHelmet,
					ZombieType.Zomboni,
					ZombieType.SnowpeaShooterZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.GargantuarRedeye,
					ZombieType.PaperZombie,
					ZombieType.LadderZombie,
					ZombieType.Zomboni
				}
			};
			BigWaveNum = new List<int> { 6, 10 };
			TimeAction.Add(1283, () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum = 6;
				MapManager.Instance.mapList[0].GraveStoneLine = 6;
				MapManager.Instance.mapList[1].GraveStoneNum = 3;
				MapManager.Instance.mapList[1].GraveStoneLine = 6;
			});
			return;
		}
		SetupTime = new Vector2(15f, 20f);
		Weights = new List<List<int>>
		{
			new List<int>
			{
				1, 1, 2, 3, 4, 8, 20, 12, 20, 26,
				38
			},
			new List<int>
			{
				1, 2, 2, 2, 4, 8, 16, 10, 18, 16,
				26, 44
			}
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.BucketZombie,
				ZombieType.LadderZombie,
				ZombieType.Polevaulter,
				ZombieType.GargantuarHelmet,
				ZombieType.Zomboni,
				ZombieType.JacksonZombie,
				ZombieType.SnowRepeaterZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.GargantuarRedeye,
				ZombieType.PaperZombie,
				ZombieType.LadderZombie,
				ZombieType.Zomboni,
				ZombieType.SnowpeaShooterZombie
			}
		};
		BigWaveNum = new List<int> { 6, 10 };
		TimeAction.Add(1223, () =>
		{
			MapManager.Instance.mapList[0].GraveStoneNum = 8;
			MapManager.Instance.mapList[0].GraveStoneLine = 6;
			MapManager.Instance.mapList[1].GraveStoneNum = 7;
			MapManager.Instance.mapList[1].GraveStoneLine = 6;
		});
	}
	private void LV10047()
	{
		if (IsEasy)
		{
			StartTime = 1048;
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Snow, 2, 0),
				new FutureWeather(WeatherType.Snow, 5, 192),
				new FutureWeather(WeatherType.Snow, 7, 380)
			};
		}
		else
		{
			StartTime = 947;
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Snow, 3, 0),
				new FutureWeather(WeatherType.Snow, 5, 133),
				new FutureWeather(WeatherType.Snow, 10, 340)
			};
		}
		BootyPlant = PlantType.Melonpult;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard,
			MapType.Roof
		};
		if (OnlyInfo)
		{
			return;
		}
		ShowAwardText("你获得了一株新的植物!", "西瓜投手", "造成巨大伤害且范围溅射");
		if (IsEasy)
		{
			LvNormalSunNum = 250;
			SetupTime = new Vector2(16f, 20f);
			BigWaveNum = new List<int> { 7 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 1, 2, 2, 4, 12, 14, 22 },
				new List<int> { 1, 0, 1, 2, 4, 12, 14, 18 },
				new List<int> { 0, 1, 2, 4, 4, 8, 12, 22 }
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.DoorZombie,
					ZombieType.Polevaulter,
					ZombieType.Gargantuar,
					ZombieType.Zomboni,
					ZombieType.SnowpeaShooterZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorZombie,
					ZombieType.JackboxZombie,
					ZombieType.GargantuarHelmet,
					ZombieType.Zomboni,
					ZombieType.JacksonZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorZombie,
					ZombieType.FootballZombie,
					ZombieType.Polevaulter,
					ZombieType.LadderZombie,
					ZombieType.IceShroomZombie
				}
			};
			return;
		}
		LvNormalSunNum = 150;
		SetupTime = new Vector2(10f, 15f);
		BigWaveNum = new List<int> { 6, 9, 12 };
		Weights = new List<List<int>>
		{
			new List<int>
			{
				1, 1, 2, 4, 6, 8, 22, 16, 22, 35,
				18, 22, 45
			},
			new List<int>
			{
				1, 1, 3, 6, 8, 8, 18, 16, 22, 25,
				16, 22, 45
			},
			new List<int>
			{
				0, 1, 3, 6, 8, 6, 22, 16, 22, 22,
				18, 22, 45
			}
		};
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.DoorZombie,
				ZombieType.Polevaulter,
				ZombieType.PogoZombie,
				ZombieType.FootballZombie,
				ZombieType.Zomboni,
				ZombieType.GargantuarHelmet,
				ZombieType.JacksonZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.DoorZombie,
				ZombieType.Polevaulter,
				ZombieType.JackboxZombie,
				ZombieType.Zomboni,
				ZombieType.GargantuarHelmet,
				ZombieType.JacksonZombie,
				ZombieType.SnowRepeaterZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie,
				ZombieType.DoorZombie,
				ZombieType.JackboxZombie,
				ZombieType.Gargantuar,
				ZombieType.BungiZombie,
				ZombieType.LadderZombie,
				ZombieType.IceShroomZombie
			}
		};
		TimeAction.Add(1283, () =>
		{
			MapManager.Instance.mapList[0].GraveStoneNum = 6;
			MapManager.Instance.mapList[0].GraveStoneLine = 6;
			MapManager.Instance.mapList[1].GraveStoneNum = 3;
			MapManager.Instance.mapList[1].GraveStoneLine = 6;
		});
	}
	private void LV10048()
	{
		if (IsEasy)
		{
			StartTime = 1154;
		}
		else
		{
			StartTime = 1001;
		}
		BootyPlant = PlantType.Heronsbill;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard,
			MapType.Roof
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 3, 0)
		};
		if (!OnlyInfo)
		{
			ShowAwardText("你获得了一株新的植物!", "太阳花", "生产少量阳光且不会被吃");
			WaterZombieNum = 4;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.TubeZombie,
				ZombieType.TubeConeZombie,
				ZombieType.TubeBucketZombie
			};
			if (IsEasy)
			{
				LvNormalSunNum = 350;
				SetupTime = new Vector2(16f, 20f);
				BigWaveNum = new List<int> { 7, 11 };
				Weights = new List<List<int>>
				{
					new List<int>
					{
						1, 1, 2, 2, 4, 12, 14, 22, 14, 22,
						20, 35
					},
					new List<int>
					{
						1, 0, 1, 2, 4, 12, 14, 20, 14, 18,
						25, 30
					},
					new List<int>
					{
						0, 1, 2, 4, 4, 8, 12, 22, 18, 18,
						22, 35
					}
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.Zomboni,
						ZombieType.BlackFootball,
						ZombieType.ConeZombie,
						ZombieType.Gargantuar,
						ZombieType.Gargantuar
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.DiggerZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorAndCone,
						ZombieType.JackboxZombie,
						ZombieType.Gargantuar,
						ZombieType.Zomboni,
						ZombieType.SquashZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.DoorAndCone,
						ZombieType.JackboxZombie,
						ZombieType.FootballZombie,
						ZombieType.BungiZombie,
						ZombieType.CatapultZombie,
						ZombieType.Gargantuar,
						ZombieType.CabbagepultZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 250;
				SetupTime = new Vector2(10f, 15f);
				BigWaveNum = new List<int> { 6, 9 };
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 6, 8, 12, 18, 22, 16, 22, 45 },
					new List<int> { 1, 2, 6, 8, 8, 12, 22, 16, 22, 35 },
					new List<int> { 1, 2, 4, 6, 8, 18, 20, 18, 24, 35 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.Zomboni,
						ZombieType.BlackFootball,
						ZombieType.ConeZombie,
						ZombieType.Gargantuar,
						ZombieType.GargantuarHelmet,
						ZombieType.BungiZombie,
						ZombieType.DiggerZombie,
						ZombieType.UmbrellaZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.DiggerZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorAndCone,
						ZombieType.JackboxZombie,
						ZombieType.Gargantuar,
						ZombieType.CatapultZombie,
						ZombieType.Zomboni,
						ZombieType.GargantuarRedeye,
						ZombieType.JacksonZombie,
						ZombieType.SquashZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.DoorAndCone,
						ZombieType.JackboxZombie,
						ZombieType.FootballZombie,
						ZombieType.BungiZombie,
						ZombieType.CatapultZombie,
						ZombieType.Gargantuar,
						ZombieType.GargantuarRedeye,
						ZombieType.MelonpultZombie,
						ZombieType.UmbrellaZombie
					}
				};
			}
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum += 6;
				MapManager.Instance.mapList[0].GraveStoneLine = 6;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
				MapManager.Instance.mapList[1].GraveStoneNum += 8;
				MapManager.Instance.mapList[1].GraveStoneLine = 6;
				MapManager.Instance.mapList[1].SpawnAllGraveStone();
			};
		}
	}
	private void LV10049()
	{
		if (IsEasy)
		{
			StartTime = 1135;
		}
		else
		{
			StartTime = 847;
		}
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard,
			MapType.Roof
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 5, 0)
		};
		if (OnlyInfo)
		{
			return;
		}
		BootySprite = BootySprite.ZombieNote;
		ShowAwardText("你获得了一个新的道具!", "纸条", "终极大战来袭");
		WaterZombieNum = 4;
		WaterZombie = new List<ZombieType>
		{
			ZombieType.TubeZombie,
			ZombieType.TubeConeZombie,
			ZombieType.TubeBucketZombie
		};
		if (IsEasy)
		{
			LvNormalSunNum = 450;
			SetupTime = new Vector2(16f, 20f);
			BigWaveNum = new List<int> { 6, 9, 12 };
			Weights = new List<List<int>>
			{
				new List<int>
				{
					1, 1, 2, 2, 4, 12, 22, 18, 14, 25,
					18, 24, 35
				},
				new List<int>
				{
					1, 0, 1, 2, 4, 12, 14, 18, 12, 20,
					28, 24, 22, 30
				},
				new List<int>
				{
					0, 1, 2, 4, 4, 8, 12, 22, 20, 18,
					24, 24, 17, 28
				}
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.Polevaulter,
					ZombieType.PaperZombie,
					ZombieType.Zomboni,
					ZombieType.ConeZombie,
					ZombieType.Gargantuar,
					ZombieType.GargantuarHelmet,
					ZombieType.BungiZombie,
					ZombieType.JacksonZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.DiggerZombie,
					ZombieType.Polevaulter,
					ZombieType.PaperZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorAndCone,
					ZombieType.JackboxZombie,
					ZombieType.Gargantuar,
					ZombieType.CatapultZombie,
					ZombieType.Zomboni,
					ZombieType.SquashZombie,
					ZombieType.SnorkleZombie,
					ZombieType.DolphinriderZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.DoorAndCone,
					ZombieType.JackboxZombie,
					ZombieType.FootballZombie,
					ZombieType.BungiZombie,
					ZombieType.CatapultZombie,
					ZombieType.GargantuarRedeye,
					ZombieType.LadderZombie
				}
			};
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(5);
				MapManager.Instance.mapList[2].fog.CreateFog(3);
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
				MapManager.Instance.mapList[2].fog.MoveIn();
			};
			TimeAction.Add(347, () =>
			{
				MapManager.Instance.mapList[0].fog.CloseFog();
				MapManager.Instance.mapList[2].fog.CloseFog();
			});
		}
		else
		{
			LvNormalSunNum = 350;
			SetupTime = new Vector2(10f, 15f);
			BigWaveNum = new List<int> { 5, 8, 11 };
			Weights = new List<List<int>>
			{
				new List<int>
				{
					2, 2, 4, 6, 8, 18, 22, 16, 30, 28,
					32, 45
				},
				new List<int>
				{
					2, 2, 4, 6, 8, 22, 18, 22, 28, 23,
					30, 40
				},
				new List<int>
				{
					1, 2, 4, 6, 8, 12, 14, 18, 22, 25,
					35, 40
				}
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.Polevaulter,
					ZombieType.PaperZombie,
					ZombieType.ConeZombie,
					ZombieType.BalloonZombie,
					ZombieType.Gargantuar,
					ZombieType.GargantuarHelmet,
					ZombieType.BungiZombie,
					ZombieType.PogoZombie,
					ZombieType.DiggerZombie,
					ZombieType.LadderZombie,
					ZombieType.JacksonZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.DiggerZombie,
					ZombieType.Polevaulter,
					ZombieType.PaperZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorAndCone,
					ZombieType.JackboxZombie,
					ZombieType.Gargantuar,
					ZombieType.CatapultZombie,
					ZombieType.Zomboni,
					ZombieType.GargantuarRedeye,
					ZombieType.LadderZombie,
					ZombieType.SnorkleZombie,
					ZombieType.DolphinriderZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.Polevaulter,
					ZombieType.DoorAndCone,
					ZombieType.JackboxZombie,
					ZombieType.FootballZombie,
					ZombieType.BungiZombie,
					ZombieType.CatapultZombie,
					ZombieType.Gargantuar,
					ZombieType.GargantuarHelmet,
					ZombieType.GargantuarRedeye,
					ZombieType.LadderZombie,
					ZombieType.UmbrellaZombie,
					ZombieType.MelonpultZombie
				}
			};
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(5);
				MapManager.Instance.mapList[1].fog.CreateFog(5);
				MapManager.Instance.mapList[2].fog.CreateFog(4);
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
				MapManager.Instance.mapList[1].fog.MoveIn();
				MapManager.Instance.mapList[2].fog.MoveIn();
			};
		}
		StartAction = () =>
		{
			MapManager.Instance.mapList[0].GraveStoneNum += 6;
			MapManager.Instance.mapList[0].GraveStoneLine = 6;
			MapManager.Instance.mapList[0].SpawnAllGraveStone();
			MapManager.Instance.mapList[1].GraveStoneNum += 8;
			MapManager.Instance.mapList[1].GraveStoneLine = 6;
			MapManager.Instance.mapList[1].SpawnAllGraveStone();
		};
	}
	private void LV10050()
	{
		StartTime = 634;
		BootyPlant = PlantType.Mint;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard,
			MapType.Roof
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 6, 366),
			new FutureWeather(WeatherType.Thunder, 10, 486)
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			nightBgm = BgmType.RigorMormist;
			ShowAwardText("你获得了一株新的植物!", "薄荷", "给下方的植物清除冷却");
			WaterZombieNum = 4;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.TubeZombie,
				ZombieType.TubeConeZombie,
				ZombieType.TubeBucketZombie
			};
			if (IsEasy)
			{
				LvNormalSunNum = 1200;
				SetupTime = new Vector2(25f, 30f);
				Weights = new List<List<int>>
				{
					new List<int>
					{
						1, 2, 3, 10, 6, 8, 12, 16, 20, 30,
						20, 23, 40, 25, 35, 35
					},
					new List<int>
					{
						1, 2, 3, 8, 10, 16, 30, 15, 18, 28,
						30, 33, 40, 30, 30, 45
					},
					new List<int>
					{
						0, 1, 3, 8, 10, 18, 10, 15, 15, 20,
						20, 23, 40, 30, 30, 45
					}
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.Zomboni,
						ZombieType.BlackFootball,
						ZombieType.ConeZombie,
						ZombieType.Gargantuar,
						ZombieType.GargantuarHelmet,
						ZombieType.BungiZombie,
						ZombieType.LadderZombie,
						ZombieType.JacksonZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.DiggerZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorAndCone,
						ZombieType.JackboxZombie,
						ZombieType.Gargantuar,
						ZombieType.CatapultZombie,
						ZombieType.Zomboni,
						ZombieType.GargantuarRedeye,
						ZombieType.SnorkleZombie,
						ZombieType.DolphinriderZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.DoorAndCone,
						ZombieType.JackboxZombie,
						ZombieType.FootballZombie,
						ZombieType.BungiZombie,
						ZombieType.CatapultZombie,
						ZombieType.Gargantuar,
						ZombieType.GargantuarRedeye,
						ZombieType.LadderZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 1000;
				SetupTime = new Vector2(20f, 25f);
				Weights = new List<List<int>>
				{
					new List<int>
					{
						2, 2, 3, 16, 12, 12, 22, 26, 30, 40,
						30, 33, 50, 40, 50, 70
					},
					new List<int>
					{
						2, 2, 3, 12, 10, 20, 30, 15, 25, 28,
						30, 33, 60, 40, 50, 65
					},
					new List<int>
					{
						2, 2, 3, 8, 10, 18, 18, 15, 20, 30,
						30, 33, 50, 40, 50, 65
					}
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.Zomboni,
						ZombieType.BlackFootball,
						ZombieType.ConeZombie,
						ZombieType.BalloonZombie,
						ZombieType.Gargantuar,
						ZombieType.GargantuarHelmet,
						ZombieType.BungiZombie,
						ZombieType.PogoZombie,
						ZombieType.DiggerZombie,
						ZombieType.GargantuarHelmetRedeye,
						ZombieType.LadderZombie,
						ZombieType.JacksonZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.DiggerZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorAndCone,
						ZombieType.JackboxZombie,
						ZombieType.Gargantuar,
						ZombieType.CatapultZombie,
						ZombieType.Zomboni,
						ZombieType.GargantuarRedeye,
						ZombieType.GargantuarHelmet,
						ZombieType.LadderZombie,
						ZombieType.JacksonZombie,
						ZombieType.SnorkleZombie,
						ZombieType.DolphinriderZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.DoorAndCone,
						ZombieType.JackboxZombie,
						ZombieType.FootballZombie,
						ZombieType.BungiZombie,
						ZombieType.CatapultZombie,
						ZombieType.Gargantuar,
						ZombieType.GargantuarHelmet,
						ZombieType.GargantuarRedeye,
						ZombieType.GargantuarHelmetRedeye,
						ZombieType.LadderZombie,
						ZombieType.UmbrellaZombie
					}
				};
			}
			BigWaveNum = new List<int> { 3, 6, 9, 12, 15 };
			TimeAction.Add(1000, () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum = 10;
				MapManager.Instance.mapList[0].GraveStoneLine = 4;
				MapManager.Instance.mapList[1].GraveStoneNum = 8;
				MapManager.Instance.mapList[1].GraveStoneLine = 4;
			});
		}
	}
	private void LV10051()
	{
		LvNormalSunNum = 250;
		StartTime = 761;
		BootyPlant = PlantType.Marigold;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 6, 221),
			new FutureWeather(WeatherType.Thunder, 10, 452)
		};
		if (!OnlyInfo)
		{
			ShowAwardText("你获得了一株新的植物!", "金盏花", "为你生产一些金币");
			GraveZombie = new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.BucketZombie
			};
			WaterZombieNum = 4;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.TubeZombie,
				ZombieType.TubeConeZombie,
				ZombieType.TubeBucketZombie
			};
			if (IsEasy)
			{
				SetupTime = new Vector2(10f, 12f);
				BigWaveNum = new List<int> { 5, 10 };
				Weights = new List<List<int>>
				{
					new List<int>
					{
						1, 2, 3, 4, 5, 16, 8, 12, 10, 12,
						20
					},
					new List<int>
					{
						1, 2, 4, 6, 8, 10, 10, 14, 12, 10,
						28
					}
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.JacksonZombie,
						ZombieType.FootballZombie,
						ZombieType.Polevaulter,
						ZombieType.DiggerZombie,
						ZombieType.CatapultZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.Zomboni,
						ZombieType.BlackFootball,
						ZombieType.JacksonZombie,
						ZombieType.BungiZombie,
						ZombieType.Gargantuar
					}
				};
			}
			else
			{
				SetupTime = new Vector2(10f, 12f);
				BigWaveNum = new List<int> { 5, 10 };
				Weights = new List<List<int>>
				{
					new List<int>
					{
						2, 2, 3, 4, 5, 22, 8, 12, 10, 22,
						32
					},
					new List<int>
					{
						2, 3, 4, 6, 8, 18, 10, 14, 12, 28,
						36
					}
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.JacksonZombie,
						ZombieType.FootballZombie,
						ZombieType.Polevaulter,
						ZombieType.DiggerZombie,
						ZombieType.CatapultZombie,
						ZombieType.GargantuarRedeye
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.Zomboni,
						ZombieType.BlackFootball,
						ZombieType.JacksonZombie,
						ZombieType.BungiZombie,
						ZombieType.Gargantuar,
						ZombieType.Polevaulter,
						ZombieType.DiggerZombie
					}
				};
			}
			TimeAction.Add(1203, () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum += 3;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			});
			TimeAction.Add(982, () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum += 2;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
			});
			TimeAction.Add(922, () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum += 4;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
				MapManager.Instance.mapList[1].GraveStoneNum += 4;
				MapManager.Instance.mapList[1].SpawnAllGraveStone();
			});
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum = 2;
				MapManager.Instance.mapList[0].GraveStoneLine = 6;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
				MapManager.Instance.mapList[1].GraveStoneNum = 2;
				MapManager.Instance.mapList[1].GraveStoneLine = 7;
				MapManager.Instance.mapList[1].SpawnAllGraveStone();
			};
		}
	}
	private void LV10052()
	{
		if (IsEasy)
		{
			StartTime = 846;
		}
		else
		{
			StartTime = 1080;
		}
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 3, 5),
			new FutureWeather(WeatherType.Hail, 3, 72),
			new FutureWeather(WeatherType.Hail, 6, 160),
			new FutureWeather(WeatherType.Hail, 10, 420),
			new FutureWeather(WeatherType.Rain, 3, 720)
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			nightBgm = BgmType.RigorMormist;
			BootySprite = BootySprite.MoneyBag;
			ShowAwardText("你获得了一些钱!", "金币袋", "袋中的钱币已存入你的手中");
			if (IsEasy)
			{
				LvNormalSunNum = 350;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 3, 4, 6, 10, 18, 8, 20, 30 },
					new List<int> { 1, 1, 3, 8, 10, 14, 8, 18, 20 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.RepeaterZombie,
						ZombieType.RockCatapultZombie,
						ZombieType.MelonpultZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.Gargantuar,
						ZombieType.DoomShroomZombie,
						ZombieType.BucketZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.SnowRepeaterZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeBucketZombie,
						ZombieType.Polevaulter,
						ZombieType.SnorkleZombieHelmet,
						ZombieType.RockCatapultZombie,
						ZombieType.PaperZombie,
						ZombieType.SnorkleZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 150;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 3, 4, 8, 10, 24, 8, 20, 34 },
					new List<int> { 2, 3, 6, 8, 10, 18, 8, 21, 25 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.RepeaterZombie,
						ZombieType.RockCatapultZombie,
						ZombieType.MelonpultZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.Gargantuar,
						ZombieType.DoomShroomZombie,
						ZombieType.BucketZombie,
						ZombieType.LadderZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.SnowRepeaterZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeBucketZombie,
						ZombieType.Polevaulter,
						ZombieType.SnorkleZombieHelmet,
						ZombieType.RockCatapultZombie,
						ZombieType.PaperZombie,
						ZombieType.SnorkleZombie,
						ZombieType.IceShroomZombie
					}
				};
			}
			BigWaveNum = new List<int> { 5, 8 };
			StartPlants = new List<List<List<PlantType>>>
			{
				new List<List<PlantType>>
				{
					new List<PlantType>
					{
						PlantType.Nope,
						PlantType.SunFlower
					},
					new List<PlantType>
					{
						PlantType.Nope,
						PlantType.Umbrellaleaf
					},
					new List<PlantType>
					{
						PlantType.Nope,
						PlantType.SunFlower
					},
					new List<PlantType>
					{
						PlantType.Nope,
						PlantType.Umbrellaleaf
					},
					new List<PlantType>
					{
						PlantType.Nope,
						PlantType.SunFlower
					}
				}
			};
		}
	}
	private void LV10053()
	{
		if (IsEasy)
		{
			StartTime = 600;
		}
		else
		{
			StartTime = 1080;
		}
		StartCardCd = false;
		WeightLimit = false;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.Roof
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 3, 0),
			new FutureWeather(WeatherType.Rain, 10, 280),
			new FutureWeather(WeatherType.Clear, 0, 710)
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			nightBgm = BgmType.RigorMormist;
			BootySprite = BootySprite.MoneyBag;
			ShowAwardText("你获得了一些钱!", "金币袋", "袋中的钱币已存入你的手中");
			if (IsEasy)
			{
				LvNormalSunNum = 2200;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 5, 10, 16, 15, 24, 20, 38, 44 },
					new List<int> { 0, 0, 0, 4, 8, 4, 6, 12 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.BucketZombie,
						ZombieType.RoadrollerZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.Gargantuar
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.Polevaulter,
						ZombieType.CatapultZombie,
						ZombieType.PaperZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 1800;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 5, 16, 16, 22, 28, 20, 46, 54 },
					new List<int> { 0, 0, 0, 4, 8, 4, 10, 18 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.HyponShroomZombie,
						ZombieType.RoadrollerZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.Gargantuar
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.Polevaulter,
						ZombieType.CatapultZombie,
						ZombieType.PaperZombie
					}
				};
			}
			BigWaveNum = new List<int> { 4, 7 };
		}
	}
	private void LV10054()
	{
		if (IsEasy)
		{
			StartTime = 852;
		}
		else
		{
			StartTime = 1080;
		}
		CardNum = 12;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Wind, 1, 0),
			new FutureWeather(WeatherType.Wind, 3, 30),
			new FutureWeather(WeatherType.Rain, 6, 60),
			new FutureWeather(WeatherType.Wind, 5, 100)
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			nightBgm = BgmType.RigorMormist;
			BootySprite = BootySprite.MoneyBag;
			ShowAwardText("你获得了一些钱!", "金币袋", "袋中的钱币已存入你的手中");
			if (IsEasy)
			{
				LvNormalSunNum = 500;
				SetupTime = new Vector2(3f, 5f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 3, 6, 12, 6, 6, 16 },
					new List<int> { 1, 3, 8, 10, 6, 10, 20 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.JacksonZombie,
						ZombieType.ConeZombie,
						ZombieType.Zomboni,
						ZombieType.RepeaterZombie,
						ZombieType.SnowRepeaterZombie,
						ZombieType.Gargantuar
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.ConeZombie,
						ZombieType.DolphinriderZombie,
						ZombieType.SnorkleZombieHelmet,
						ZombieType.Zomboni,
						ZombieType.PaperZombie,
						ZombieType.FootballZombie,
						ZombieType.HeavyBungiZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 450;
				SetupTime = new Vector2(3f, 5f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 6, 8, 15, 8, 10, 22 },
					new List<int> { 3, 6, 8, 15, 8, 15, 28 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.JacksonZombie,
						ZombieType.ConeZombie,
						ZombieType.Zomboni,
						ZombieType.RepeaterZombie,
						ZombieType.SnowRepeaterZombie,
						ZombieType.Gargantuar,
						ZombieType.PeaShooterZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.ConeZombie,
						ZombieType.DolphinriderZombie,
						ZombieType.SnorkleZombieHelmet,
						ZombieType.Zomboni,
						ZombieType.PaperZombie,
						ZombieType.FootballZombie,
						ZombieType.HeavyBungiZombie
					}
				};
			}
			BigWaveNum = new List<int> { 3, 6 };
		}
	}
	private void LV10055()
	{
		if (IsEasy)
		{
			StartTime = 823;
		}
		else
		{
			StartTime = 1080;
		}
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 3, 0),
			new FutureWeather(WeatherType.Rain, 6, 160),
			new FutureWeather(WeatherType.Rain, 10, 420),
			new FutureWeather(WeatherType.Rain, 5, 720)
		};
		if (!OnlyInfo)
		{
			LvSpStates.Add(LVSpState.LastStand);
			dayBgm = BgmType.GrazeTheRoof;
			nightBgm = BgmType.RigorMormist;
			BootySprite = BootySprite.MoneyBag;
			ShowAwardText("你获得了一些钱!", "金币袋", "袋中的钱币已存入你的手中");
			if (IsEasy)
			{
				LvNormalSunNum = 9500;
				SetupTime = new Vector2(1f, 2f);
				Weights = new List<List<int>>
				{
					new List<int> { 35, 35, 45, 40, 70 },
					new List<int> { 30, 40, 50, 50, 55 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.GargantuarRedeye,
						ZombieType.JacksonZombie,
						ZombieType.DiggerZombie,
						ZombieType.BlackFootball,
						ZombieType.BucketZombie,
						ZombieType.RoadrollerZombie,
						ZombieType.Zomboni,
						ZombieType.RepeaterZombie,
						ZombieType.SnowRepeaterZombie,
						ZombieType.GargantuarHelmetRedeye
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.DolphinriderZombie,
						ZombieType.DolphinriderZombie,
						ZombieType.SnorkleZombieHelmet,
						ZombieType.SnorkleZombieHelmet,
						ZombieType.Zomboni,
						ZombieType.PaperZombie,
						ZombieType.FootballZombie,
						ZombieType.GargantuarRedeye,
						ZombieType.HeavyBungiZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 9000;
				SetupTime = new Vector2(1f, 2f);
				Weights = new List<List<int>>
				{
					new List<int> { 45, 44, 55, 50, 90 },
					new List<int> { 35, 40, 65, 60, 75 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.GargantuarRedeye,
						ZombieType.JacksonZombie,
						ZombieType.DiggerZombie,
						ZombieType.BlackFootball,
						ZombieType.BucketZombie,
						ZombieType.RoadrollerZombie,
						ZombieType.Zomboni,
						ZombieType.RepeaterZombie,
						ZombieType.SnowRepeaterZombie,
						ZombieType.GargantuarHelmetRedeye
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.DolphinriderZombie,
						ZombieType.DolphinriderZombie,
						ZombieType.SnorkleZombieHelmet,
						ZombieType.SnorkleZombieHelmet,
						ZombieType.Zomboni,
						ZombieType.PaperZombie,
						ZombieType.FootballZombie,
						ZombieType.GargantuarRedeye,
						ZombieType.HeavyBungiZombie
					}
				};
			}
			BigWaveNum = new List<int> { 2, 4 };
		}
	}
}
