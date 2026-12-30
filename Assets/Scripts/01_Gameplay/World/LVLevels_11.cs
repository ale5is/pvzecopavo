using System.Collections.Generic;
using SaveClass;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;

public partial class LV
{
	private void LV11001()
	{
		if (IsEasy)
		{
			StartTime = 480;
		}
		else
		{
			StartTime = 300;
		}
		LvName = "植物僵尸1";
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 3, 0),
			new FutureWeather(WeatherType.Rain, 6, 360),
			new FutureWeather(WeatherType.Rain, 10, 1010)
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrassWalk;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 300;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 6, 16, 12, 16, 26 },
					new List<int> { 1, 2, 4, 8, 14, 12, 18, 25 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.PeaShooterZombie,
						ZombieType.RepeaterZombie,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.WallNutZombie
					},
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.PeaShooterZombie,
						ZombieType.RepeaterZombie,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.WallNutZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 200;
				SetupTime = new Vector2(8f, 12f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 8, 10, 22, 14, 24, 35 },
					new List<int> { 2, 3, 6, 8, 22, 14, 28, 35 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.PeaShooterZombie,
						ZombieType.RepeaterZombie,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.WallNutZombie
					},
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.PeaShooterZombie,
						ZombieType.RepeaterZombie,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.WallNutZombie
					}
				};
			}
			BigWaveNum = new List<int> { 4, 7 };
		}
	}
	private void LV11002()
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
		LvName = "坚果保龄球";
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (OnlyInfo)
		{
			return;
		}
		LvSpStates.Add(LVSpState.NutBowling);
		dayBgm = BgmType.Loonboon;
		nightBgm = BgmType.Loonboon;
		GiveTrophy();
		NextWaveLossTime = -25;
		GeneralCardPool = new List<CardType>
		{
			new CardType(PlantType.WallNut),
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
				new List<int>
				{
					10, 12, 10, 12, 25, 25, 30, 35, 25, 20,
					45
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
					ZombieType.PaperZombie,
					ZombieType.DoorZombie
				}
			};
		}
		else
		{
			SetupTime = new Vector2(2f, 4f);
			Weights = new List<List<int>>
			{
				new List<int>
				{
					15, 15, 25, 25, 45, 35, 35, 45, 35, 35,
					55
				}
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.Polevaulter,
					ZombieType.BucketZombie,
					ZombieType.DoorAndBucket,
					ZombieType.Polevaulter,
					ZombieType.PaperZombie,
					ZombieType.FootballZombie
				}
			};
		}
		BigWaveNum = new List<int> { 4, 7, 10 };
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
	private void LV11003()
	{
		if (IsEasy)
		{
			StartTime = 495;
		}
		else
		{
			StartTime = 750;
		}
		CardNum = 1;
		LvName = "老虎机";
		CurrBankType = BankType.SlotMachine;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrassWalk;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			FixedCard = new List<CardType>
			{
				new CardType(PlantType.Cherry)
			};
			if (IsEasy)
			{
				LvNormalSunNum = 100;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 6, 14, 12, 12, 22 },
					new List<int> { 1, 2, 4, 8, 14, 10, 18, 22 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.FootballZombie,
						ZombieType.Polevaulter
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorZombie
					}
				};
				GeneralCardPool = new List<CardType>
				{
					new CardType(PlantType.Tanglekelp),
					new CardType(PlantType.ThreePeater),
					new CardType(PlantType.PeaShooter),
					new CardType(PlantType.ThreePeater),
					new CardType(PlantType.Torchwood),
					new CardType(PlantType.Cherry),
					new CardType(PlantType.SunFlower),
					new CardType(PlantType.SunFlower),
					new CardType(PlantType.SunFlower),
					new CardType(PlantType.WallNut),
					new CardType(PlantType.SnowPea),
					new CardType(PlantType.Cherry),
					new CardType(PlantType.Squash),
					new CardType(ZombieType.BucketZombie),
					new CardType(ZombieType.Polevaulter)
				};
			}
			else
			{
				LvNormalSunNum = 25;
				SetupTime = new Vector2(8f, 12f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 6, 10, 16, 12, 20, 25 },
					new List<int> { 1, 3, 6, 8, 18, 10, 18, 25 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.FootballZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.PeaShooterZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorZombie,
						ZombieType.PaperZombie
					}
				};
				GeneralCardPool = new List<CardType>
				{
					new CardType(PlantType.Tanglekelp),
					new CardType(PlantType.ThreePeater),
					new CardType(PlantType.PeaShooter),
					new CardType(PlantType.ThreePeater),
					new CardType(PlantType.Torchwood),
					new CardType(PlantType.Cherry),
					new CardType(PlantType.SunFlower),
					new CardType(PlantType.SunFlower),
					new CardType(PlantType.SunFlower),
					new CardType(PlantType.WallNut),
					new CardType(PlantType.SnowPea),
					new CardType(PlantType.Squash),
					new CardType(PlantType.Cherry),
					new CardType(ZombieType.BucketZombie),
					new CardType(ZombieType.Zomboni)
				};
			}
			BigWaveNum = new List<int> { 4, 7 };
		}
	}
	private void LV11004()
	{
		LvName = "大睡天";
		StartTime = 500;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (!OnlyInfo)
		{
			LvSpStates.Add(LVSpState.SleepDay);
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 300;
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie
				};
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 3, 8, 10, 18, 15, 20, 30 },
					new List<int> { 0, 1, 3, 6, 8, 18, 15, 20, 28 }
				};
				SetupTime = new Vector2(12f, 15f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.Zomboni,
						ZombieType.Gargantuar
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.FootballZombie,
						ZombieType.DolphinriderZombie,
						ZombieType.SnorkleZombie
					}
				};
				BigWaveNum = new List<int> { 5, 8 };
			}
			else
			{
				LvNormalSunNum = 200;
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie
				};
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 4, 8, 10, 24, 20, 28, 40 },
					new List<int> { 1, 2, 3, 6, 8, 22, 20, 25, 35 }
				};
				SetupTime = new Vector2(8f, 12f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.Zomboni,
						ZombieType.LadderZombie,
						ZombieType.Gargantuar,
						ZombieType.SnowpeaShooterZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeBucketZombie,
						ZombieType.FootballZombie,
						ZombieType.DolphinriderZombie,
						ZombieType.SnorkleZombie,
						ZombieType.Gargantuar
					}
				};
				BigWaveNum = new List<int> { 5, 8 };
			}
		}
	}
	private void LV11005()
	{
		if (IsEasy)
		{
			StartTime = 1140;
		}
		else
		{
			StartTime = 1140;
		}
		LvName = "雨中植物";
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 4, 0),
			new FutureWeather(WeatherType.Rain, 7, 260),
			new FutureWeather(WeatherType.Rain, 10, 1010)
		};
		if (!OnlyInfo)
		{
			LvSpStates.Add(LVSpState.RainPlant);
			dayBgm = BgmType.GrassWalk;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			FixedCard = new List<CardType>
			{
				new CardType(PlantType.Cherry)
			};
			GeneralCardPool = new List<CardType>
			{
				new CardType(PlantType.Tanglekelp),
				new CardType(PlantType.ThreePeater),
				new CardType(PlantType.PeaShooter),
				new CardType(PlantType.SplitPea),
				new CardType(PlantType.Torchwood),
				new CardType(PlantType.Cactus),
				new CardType(PlantType.Melonpult),
				new CardType(PlantType.Marigold),
				new CardType(PlantType.WallNut),
				new CardType(PlantType.SnowPea),
				new CardType(PlantType.Cherry),
				new CardType(PlantType.Lilypad),
				new CardType(PlantType.Lilypad),
				new CardType(PlantType.Lilypad),
				new CardType(PlantType.Cabbagepult),
				new CardType(PlantType.Cornpult),
				new CardType(PlantType.Jalapeno),
				new CardType(PlantType.RottenImitater),
				new CardType(PlantType.Pumpkin),
				new CardType(ZombieType.ConeZombie)
			};
			if (IsEasy)
			{
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 8, 14, 12, 18, 25 },
					new List<int> { 1, 2, 4, 8, 14, 12, 18, 25 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.FootballZombie,
						ZombieType.Polevaulter,
						ZombieType.BalloonZombie,
						ZombieType.LadderZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorZombie,
						ZombieType.DiggerZombie,
						ZombieType.SnorkleZombie
					}
				};
			}
			else
			{
				GeneralCardPool.Add(new CardType(ZombieType.Polevaulter));
				SetupTime = new Vector2(8f, 12f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 6, 8, 22, 14, 28, 35 },
					new List<int> { 2, 3, 6, 8, 22, 14, 28, 35 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.FootballZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.PeaShooterZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorZombie
					}
				};
			}
			BigWaveNum = new List<int> { 4, 7 };
		}
	}
	private void LV11006()
	{
		if (IsEasy)
		{
			StartTime = 1100;
		}
		else
		{
			StartTime = 1100;
		}
		LvName = "隐形食脑者";
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (OnlyInfo)
		{
			return;
		}
		LvSpStates.Add(LVSpState.InvisibleZombie);
		dayBgm = BgmType.WateryGraves;
		GiveTrophy();
		if (IsEasy)
		{
			LvNormalSunNum = 350;
			SetupTime = new Vector2(25f, 30f);
			BigWaveNum = new List<int> { 5, 8 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 1, 2, 4, 6, 18, 12, 18, 22 },
				new List<int> { 0, 1, 2, 4, 4, 15, 10, 18, 22 }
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
					ZombieType.PaperZombie,
					ZombieType.Polevaulter
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.TubeZombie,
					ZombieType.ConeZombie,
					ZombieType.BucketZombie,
					ZombieType.ConeZombie,
					ZombieType.Zomboni,
					ZombieType.PaperZombie
				}
			};
			return;
		}
		LvNormalSunNum = 200;
		SetupTime = new Vector2(15f, 20f);
		BigWaveNum = new List<int> { 5, 8 };
		Weights = new List<List<int>>
		{
			new List<int> { 1, 1, 2, 4, 6, 18, 14, 18, 35 },
			new List<int> { 1, 2, 2, 4, 10, 15, 18, 28, 32 }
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
				ZombieType.Gargantuar
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.TubeConeZombie,
				ZombieType.BucketZombie,
				ZombieType.PaperZombie,
				ZombieType.Polevaulter,
				ZombieType.FootballZombie,
				ZombieType.RepeaterZombie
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
	private void LV11007()
	{
		if (IsEasy)
		{
			StartTime = 540;
		}
		else
		{
			StartTime = 360;
		}
		LvName = "小僵尸大麻烦";
		LoadMapTypes = new List<MapType>
		{
			MapType.BackYard,
			MapType.Roof
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 5, 360),
			new FutureWeather(WeatherType.Rain, 10, 510)
		};
		if (!OnlyInfo)
		{
			LvSpStates.Add(LVSpState.SmallZombie);
			dayBgm = BgmType.GrassWalk;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 300;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 10, 10, 12, 20, 16, 20, 30 },
					new List<int> { 1, 2, 4, 10, 10, 14, 18, 20, 20, 32 }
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
						ZombieType.FootballZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorAndCone,
						ZombieType.CatapultZombie,
						ZombieType.Gargantuar
					}
				};
			}
			else
			{
				LvNormalSunNum = 200;
				SetupTime = new Vector2(8f, 12f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 6, 14, 12, 14, 28, 25, 30, 45 },
					new List<int> { 2, 3, 6, 14, 22, 14, 28, 22, 35, 40 }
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
						ZombieType.Gargantuar,
						ZombieType.TallNutZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.FootballZombie,
						ZombieType.CatapultZombie,
						ZombieType.GargantuarHelmetRedeye
					}
				};
			}
			BigWaveNum = new List<int> { 3, 6, 9 };
		}
	}
	private void LV11008()
	{
		if (IsEasy)
		{
			StartTime = 1140;
		}
		else
		{
			StartTime = 1040;
		}
		LvName = "传送门";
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
		GiveTrophy();
		if (IsEasy)
		{
			LvNormalSunNum = 150;
			SetupTime = new Vector2(18f, 22f);
			BigWaveNum = new List<int> { 5, 9 };
			Weights = new List<List<int>>
			{
				new List<int> { 1, 0, 2, 2, 10, 12, 12, 14, 18, 22 },
				new List<int> { 0, 2, 2, 4, 9, 10, 12, 18, 22, 30 }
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
					ZombieType.BucketZombie,
					ZombieType.DiggerZombie
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorAndCone,
					ZombieType.CatapultZombie,
					ZombieType.DoorZombie
				}
			};
			StartAction = () =>
			{
				MapManager.Instance.CreatePortal(2, 0);
				MapManager.Instance.CreatePortal(2, 2);
			};
			return;
		}
		LvNormalSunNum = 75;
		SetupTime = new Vector2(15f, 20f);
		BigWaveNum = new List<int> { 5, 9 };
		Weights = new List<List<int>>
		{
			new List<int> { 1, 1, 4, 6, 8, 18, 18, 20, 25, 35 },
			new List<int> { 1, 2, 2, 4, 8, 25, 18, 22, 24, 38 }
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
				ZombieType.DiggerZombie,
				ZombieType.PaperZombie,
				ZombieType.SnowpeaShooterZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.ConeZombie,
				ZombieType.PaperZombie,
				ZombieType.DoorZombie,
				ZombieType.Gargantuar,
				ZombieType.CatapultZombie,
				ZombieType.RepeaterZombie
			}
		};
		StartAction = () =>
		{
			MapManager.Instance.CreatePortal(2, 0);
			MapManager.Instance.CreatePortal(3, 1);
			MapManager.Instance.CreatePortal(3, 2);
		};
	}
	private void LV11009()
	{
		if (IsEasy)
		{
			StartTime = 480;
		}
		else
		{
			StartTime = 300;
		}
		LvName = "排山倒海";
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.Roof
		};
		if (!OnlyInfo)
		{
			CurrBankType = BankType.ConveryorBelt;
			LvSpStates.Add(LVSpState.PlantLikeColumn);
			dayBgm = BgmType.UltimateBattle;
			nightBgm = BgmType.UltimateBattle;
			GiveTrophy();
			GeneralCardPool = new List<CardType>
			{
				new CardType(PlantType.Melonpult),
				new CardType(PlantType.Pot),
				new CardType(PlantType.Pot),
				new CardType(PlantType.Tallnut),
				new CardType(PlantType.Torchwood),
				new CardType(PlantType.Pumpkin),
				new CardType(PlantType.PotatoMine),
				new CardType(PlantType.Repeater),
				new CardType(PlantType.Jalapeno),
				new CardType(PlantType.Squash)
			};
			NextWaveLossTime = -40;
			BeltTimeAdd = 4;
			if (IsEasy)
			{
				SetupTime = new Vector2(20f, 25f);
				Weights = new List<List<int>>
				{
					new List<int> { 20, 40, 40, 50, 60, 70 },
					new List<int> { 30, 40, 40, 50, 50, 70 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorAndCone,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.Zomboni,
						ZombieType.FootballZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.PaperZombie,
						ZombieType.FootballZombie,
						ZombieType.Gargantuar,
						ZombieType.JackboxZombie,
						ZombieType.LadderZombie
					}
				};
			}
			else
			{
				SetupTime = new Vector2(20f, 25f);
				Weights = new List<List<int>>
				{
					new List<int> { 30, 40, 50, 70, 80, 100 },
					new List<int> { 30, 40, 40, 50, 80, 100 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorAndCone,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.Zomboni,
						ZombieType.FootballZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.PaperZombie,
						ZombieType.FootballZombie,
						ZombieType.Gargantuar,
						ZombieType.JackboxZombie,
						ZombieType.LadderZombie
					}
				};
			}
			BigWaveNum = new List<int> { 3, 5 };
		}
	}
	private void LV11010()
	{
		if (IsEasy)
		{
			StartTime = 730;
		}
		else
		{
			StartTime = 1080;
		}
		LvName = "变变变";
		CardNum = 14;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 1, 0),
			new FutureWeather(WeatherType.Rain, 6, 200),
			new FutureWeather(WeatherType.Clear, 0, 710)
		};
		if (!OnlyInfo)
		{
			BanMultyCardAdd = true;
			FixedCard = new List<CardType>
			{
				new CardType(PlantType.RottenImitater),
				new CardType(PlantType.RottenImitater),
				new CardType(PlantType.RottenImitater),
				new CardType(PlantType.RottenImitater),
				new CardType(PlantType.RottenImitater),
				new CardType(PlantType.RottenImitater),
				new CardType(PlantType.RottenImitater),
				new CardType(PlantType.RottenImitater),
				new CardType(PlantType.RottenImitater)
			};
			dayBgm = BgmType.WateryGraves;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 300;
				SetupTime = new Vector2(15f, 18f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 1, 3, 6, 8, 16, 10, 18, 24 },
					new List<int> { 0, 1, 2, 6, 10, 14, 10, 14, 22 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorAndCone,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.Zomboni,
						ZombieType.BungiZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.TubeDoorConeZombie,
						ZombieType.DolphinriderZombie,
						ZombieType.SnorkleZombie,
						ZombieType.LadderZombie,
						ZombieType.BungiZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 200;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 3, 5, 6, 14, 22, 10, 24, 32 },
					new List<int> { 1, 2, 4, 6, 14, 24, 10, 14, 34 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorAndCone,
						ZombieType.Polevaulter,
						ZombieType.Gargantuar,
						ZombieType.PaperZombie,
						ZombieType.Zomboni,
						ZombieType.BungiZombie,
						ZombieType.FootballZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.TubeDoorConeZombie,
						ZombieType.DolphinriderZombie,
						ZombieType.SnorkleZombie,
						ZombieType.LadderZombie,
						ZombieType.BungiZombie,
						ZombieType.PeaShooterZombie
					}
				};
			}
			BigWaveNum = new List<int> { 5, 8 };
		}
	}
	private void LV11011()
	{
		if (IsEasy)
		{
			StartTime = 960;
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Snow, 2, 0),
				new FutureWeather(WeatherType.Snow, 5, 258),
				new FutureWeather(WeatherType.Snow, 8, 448)
			};
		}
		else
		{
			StartTime = 1080;
			LoadWeathers = new List<FutureWeather>
			{
				new FutureWeather(WeatherType.Snow, 2, 0),
				new FutureWeather(WeatherType.Snow, 6, 198),
				new FutureWeather(WeatherType.Snow, 10, 388)
			};
		}
		LvName = "雪橇区";
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.WateryGraves;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 750;
				SetupTime = new Vector2(20f, 25f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 6, 8, 12, 18, 12, 20, 28 },
					new List<int> { 1, 2, 3, 8, 10, 18, 16, 18, 32 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.BobsledZombie,
						ZombieType.BobsledZombie,
						ZombieType.Zomboni,
						ZombieType.BobsledZombieSled,
						ZombieType.Zomboni
					},
					new List<ZombieType>
					{
						ZombieType.BobsledZombie,
						ZombieType.BobsledZombieSled,
						ZombieType.Zomboni,
						ZombieType.BobsledZombieSled,
						ZombieType.BobsledZombieHelmetSled
					}
				};
			}
			else
			{
				LvNormalSunNum = 550;
				SetupTime = new Vector2(15f, 20f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 4, 8, 8, 12, 24, 18, 28, 34 },
					new List<int> { 2, 3, 3, 8, 10, 24, 22, 28, 42 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.BobsledZombie,
						ZombieType.BobsledZombie,
						ZombieType.Zomboni,
						ZombieType.BobsledZombieSled,
						ZombieType.Zomboni
					},
					new List<ZombieType>
					{
						ZombieType.BobsledZombie,
						ZombieType.BobsledZombieSled,
						ZombieType.Zomboni,
						ZombieType.BobsledZombieSled,
						ZombieType.BobsledZombieHelmetSled
					}
				};
			}
			BigWaveNum = new List<int> { 5, 8 };
			BigWaveAction = () =>
			{
				ZombieManager.Instance.UpdateZombieOnRandomLine(ZombieType.Yeti, MapManager.Instance.mapList[Random.Range(0, 2)].transform.position);
			};
		}
	}
	private void LV11012()
	{
		if (IsEasy)
		{
			StartTime = 1145;
		}
		else
		{
			StartTime = 930;
		}
		LvName = "僵尸大战僵尸";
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
		dayBgm = BgmType.GrazeTheRoof;
		nightBgm = BgmType.MoonGrains;
		GiveTrophy();
		CurrSeedBankType = SeedBankType.MoonBank;
		WaterZombieNum = 4;
		WaterZombie = new List<ZombieType>
		{
			ZombieType.TubeZombie,
			ZombieType.TubeConeZombie,
			ZombieType.TubeBucketZombie
		};
		if (IsEasy)
		{
			LvNormalSunNum = 400;
			SetupTime = new Vector2(22f, 25f);
			Weights = new List<List<int>>
			{
				new List<int> { 1, 0, 2, 6, 4, 12, 18, 10, 18, 22 },
				new List<int> { 0, 1, 2, 8, 4, 10, 16, 8, 12, 22 },
				new List<int> { 0, 1, 2, 6, 10, 12, 14, 10, 15, 20 }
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
			LvNormalSunNum = 350;
			SetupTime = new Vector2(18f, 22f);
			Weights = new List<List<int>>
			{
				new List<int> { 1, 1, 3, 8, 8, 12, 22, 20, 25, 34 },
				new List<int> { 0, 1, 2, 8, 10, 12, 18, 8, 15, 30 },
				new List<int> { 1, 2, 3, 8, 14, 14, 18, 15, 20, 30 }
			};
			StartAction = () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum += 5;
				MapManager.Instance.mapList[0].GraveStoneLine = 8;
				MapManager.Instance.mapList[0].SpawnAllGraveStone();
				MapManager.Instance.mapList[1].GraveStoneNum += 5;
				MapManager.Instance.mapList[1].GraveStoneLine = 8;
				MapManager.Instance.mapList[1].SpawnAllGraveStone();
			};
		}
		ZombieTypes = new List<List<ZombieType>>
		{
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.PaperZombie,
				ZombieType.Polevaulter,
				ZombieType.Zomboni,
				ZombieType.ConeZombie,
				ZombieType.GargantuarInjured,
				ZombieType.JacksonZombie,
				ZombieType.RepeaterZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.BucketZombie,
				ZombieType.DiggerZombie,
				ZombieType.Polevaulter,
				ZombieType.PaperZombie,
				ZombieType.ConeZombie,
				ZombieType.DoorAndCone,
				ZombieType.BucketZombie,
				ZombieType.RepeaterZombie
			},
			new List<ZombieType>
			{
				ZombieType.NormalZombie,
				ZombieType.ConeZombie,
				ZombieType.PaperZombie,
				ZombieType.DoorAndCone,
				ZombieType.CatapultZombie,
				ZombieType.Gargantuar,
				ZombieType.CatapultZombie
			}
		};
		BigWaveNum = new List<int> { 3, 6, 9 };
	}
	private void LV11013()
	{
		LvName = "僵尸快跑";
		StartTime = 420;
		LoadMapTypes = new List<MapType>
		{
			MapType.BackYard,
			MapType.Roof
		};
		if (!OnlyInfo)
		{
			LvSpStates.Add(LVSpState.QuickZombie);
			dayBgm = BgmType.WateryGraves;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 200;
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie
				};
				Weights = new List<List<int>>
				{
					new List<int> { 1, 0, 4, 8, 10, 12, 10, 18, 24 },
					new List<int> { 0, 1, 3, 6, 8, 12, 10, 15, 20 }
				};
				SetupTime = new Vector2(20f, 25f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.SnorkleZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.CatapultZombie,
						ZombieType.LadderZombie
					}
				};
				BigWaveNum = new List<int> { 5, 8 };
			}
			else
			{
				LvNormalSunNum = 150;
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie
				};
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 8, 10, 18, 14, 18, 24 },
					new List<int> { 1, 1, 3, 6, 8, 20, 15, 22, 30 }
				};
				SetupTime = new Vector2(15f, 20f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.SquashZombie,
						ZombieType.BlackFootball,
						ZombieType.SnorkleZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.CatapultZombie,
						ZombieType.Gargantuar,
						ZombieType.LadderZombie,
						ZombieType.SquashZombie
					}
				};
				BigWaveNum = new List<int> { 5, 8 };
			}
		}
	}
	private void LV11014()
	{
		if (IsEasy)
		{
			StartTime = 980;
		}
		else
		{
			StartTime = 1200;
		}
		LvName = "植物僵尸2";
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrassWalk;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 300;
				SetupTime = new Vector2(14f, 18f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 8, 12, 18, 16, 20, 25 },
					new List<int> { 1, 1, 4, 8, 10, 18, 12, 18, 25 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.SnowRepeaterZombie,
						ZombieType.TallNutZombie,
						ZombieType.WallNutZombie,
						ZombieType.SquashZombie
					},
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.RepeaterZombie,
						ZombieType.GatlingZombie,
						ZombieType.TorchwoodZombie,
						ZombieType.TallNutZombie,
						ZombieType.WallNutZombie,
						ZombieType.JalapenoZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 200;
				SetupTime = new Vector2(10f, 12f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 8, 10, 14, 22, 16, 24, 35 },
					new List<int> { 2, 3, 6, 8, 14, 22, 16, 28, 35 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.RepeaterZombie,
						ZombieType.GatlingZombie,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.SnowRepeaterZombie,
						ZombieType.TallNutZombie,
						ZombieType.WallNutZombie,
						ZombieType.SquashZombie
					},
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.RepeaterZombie,
						ZombieType.GatlingZombie,
						ZombieType.TorchwoodZombie,
						ZombieType.SquashZombie,
						ZombieType.TallNutZombie,
						ZombieType.WallNutZombie,
						ZombieType.JalapenoZombie
					}
				};
			}
			BigWaveNum = new List<int> { 5, 8 };
		}
	}
	private void LV11015()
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
		LvSpStates.Add(LVSpState.NutBowling);
		LvName = "坚果保龄球2";
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (OnlyInfo)
		{
			return;
		}
		dayBgm = BgmType.Loonboon;
		nightBgm = BgmType.Loonboon;
		BootySprite = BootySprite.Trophy;
		ShowAwardText("你获得了一个奖杯!", "奖杯", "继续解锁更多奖杯吧！");
		NextWaveLossTime = -35;
		GeneralCardPool = new List<CardType>
		{
			new CardType(PlantType.WallNut),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.WallNut),
			new CardType(PlantType.ExplodeNut),
			new CardType(PlantType.ExplodeNut),
			new CardType(PlantType.ExplodeNut),
			new CardType(PlantType.ExplodeNut),
			new CardType(PlantType.HugeNut)
		};
		if (IsEasy)
		{
			SetupTime = new Vector2(2f, 4f);
			Weights = new List<List<int>>
			{
				new List<int>
				{
					8, 10, 15, 20, 22, 25, 25, 35, 30, 35,
					45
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
					ZombieType.DoorAndCone,
					ZombieType.PaperZombie,
					ZombieType.DoorZombie,
					ZombieType.JacksonZombie,
					ZombieType.BlackFootball,
					ZombieType.Gargantuar
				}
			};
		}
		else
		{
			SetupTime = new Vector2(2f, 4f);
			Weights = new List<List<int>>
			{
				new List<int>
				{
					8, 15, 20, 25, 30, 35, 45, 45, 35, 45,
					60
				}
			};
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.Polevaulter,
					ZombieType.BucketZombie,
					ZombieType.DoorAndBucket,
					ZombieType.Polevaulter,
					ZombieType.PaperZombie,
					ZombieType.FootballZombie,
					ZombieType.BlackFootball,
					ZombieType.JacksonZombie,
					ZombieType.Gargantuar
				}
			};
		}
		BigWaveNum = new List<int> { 4, 7, 10 };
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
	private void LV11016()
	{
		LvName = "向后看";
		StartTime = 920;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (!OnlyInfo)
		{
			LvSpStates.Add(LVSpState.PlantReverse);
			dayBgm = BgmType.WateryGraves;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 200;
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie
				};
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 8, 10, 22, 18, 24, 34 },
					new List<int> { 1, 2, 3, 6, 8, 18, 16, 20, 34 }
				};
				SetupTime = new Vector2(12f, 15f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.DiggerZombie,
						ZombieType.PaperZombie,
						ZombieType.HyponShroomZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.BlackFootball,
						ZombieType.SnorkleZombie,
						ZombieType.Gargantuar
					}
				};
				BigWaveNum = new List<int> { 5, 8 };
			}
			else
			{
				LvNormalSunNum = 100;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 4, 4, 8, 18, 28, 28, 34, 44 },
					new List<int> { 2, 2, 6, 8, 18, 28, 22, 30, 44 }
				};
				SetupTime = new Vector2(12f, 15f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.DiggerZombie,
						ZombieType.PaperZombie,
						ZombieType.HyponShroomZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.BlackFootball,
						ZombieType.SnorkleZombie,
						ZombieType.DolphinriderZombie,
						ZombieType.Gargantuar
					}
				};
				BigWaveNum = new List<int> { 5, 8 };
			}
		}
	}
	private void LV11017()
	{
		LvName = "巨型狂潮";
		StartTime = 1200;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (!OnlyInfo)
		{
			WeightLimit = false;
			dayBgm = BgmType.WateryGraves;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			BigWaveFixedZombie = new List<ZombieType> { ZombieType.FlagZombie };
			NextWaveLossTime = 15;
			if (IsEasy)
			{
				LvNormalSunNum = 1000;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 0, 1, 14, 2, 18, 18, 25, 38 },
					new List<int> { 0, 1, 2, 2, 14, 14, 18, 25, 30 }
				};
				SetupTime = new Vector2(12f, 15f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.GargantuarInjured,
						ZombieType.Gargantuar,
						ZombieType.GargantuarRedeye,
						ZombieType.GargantuarHelmet
					},
					new List<ZombieType>
					{
						ZombieType.GargantuarInjured,
						ZombieType.Gargantuar,
						ZombieType.GargantuarRedeye,
						ZombieType.GargantuarHelmet
					}
				};
				BigWaveNum = new List<int> { 5, 8 };
			}
			else
			{
				LvNormalSunNum = 600;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 1, 1, 14, 2, 28, 24, 35, 58 },
					new List<int> { 1, 1, 2, 2, 14, 28, 24, 45, 54 }
				};
				SetupTime = new Vector2(12f, 15f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.GargantuarInjured,
						ZombieType.SwampGargantuarBlueEye,
						ZombieType.Gargantuar,
						ZombieType.GargantuarRedeye,
						ZombieType.GargantuarHelmet
					},
					new List<ZombieType>
					{
						ZombieType.GargantuarInjured,
						ZombieType.SwampGargantuar,
						ZombieType.Gargantuar,
						ZombieType.GargantuarRedeye,
						ZombieType.GargantuarHelmet
					}
				};
				BigWaveNum = new List<int> { 5, 8 };
			}
		}
	}
	private void LV11018()
	{
		StartTime = 1148;
		LvName = "超混沌传送门";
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
		GiveTrophy();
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
					ZombieType.GargantuarInjured
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.ConeZombie,
					ZombieType.DoorAndCone,
					ZombieType.Gargantuar,
					ZombieType.SnorkleZombie,
					ZombieType.FootballZombie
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
			StartAction = () =>
			{
				MapManager.Instance.CreatePortal(3, 0);
				MapManager.Instance.CreatePortal(2, 1);
				MapManager.Instance.CreatePortal(2, 2);
			};
			return;
		}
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
				ZombieType.ConeZombie,
				ZombieType.DoorAndCone,
				ZombieType.Gargantuar,
				ZombieType.FootballZombie,
				ZombieType.SnorkleZombie,
				ZombieType.GargantuarHelmet,
				ZombieType.PeaShooterZombie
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
		StartAction = () =>
		{
			MapManager.Instance.CreatePortal(3, 0);
			MapManager.Instance.CreatePortal(4, 1);
			MapManager.Instance.CreatePortal(2, 2);
		};
	}
	private void LV11019()
	{
		if (IsEasy)
		{
			StartTime = 1260;
		}
		else
		{
			StartTime = 1100;
		}
		LvName = "植物僵尸3";
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 3, 0),
			new FutureWeather(WeatherType.Rain, 6, 360)
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrassWalk;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 250;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 3, 8, 10, 14, 18, 12, 20, 28 },
					new List<int> { 1, 3, 6, 8, 10, 18, 12, 18, 27 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.HyponShroomZombie,
						ZombieType.DoomShroomZombie,
						ZombieType.GloomShroomZombie,
						ZombieType.FumeShroomZombie,
						ZombieType.JalapenoZombie,
						ZombieType.SquashZombie,
						ZombieType.WallNutZombie
					},
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.HyponShroomZombie,
						ZombieType.IceShroomZombie,
						ZombieType.DoomShroomZombie,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.TallNutZombie,
						ZombieType.WallNutZombie,
						ZombieType.FumeShroomZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 300;
				SetupTime = new Vector2(15f, 18f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 8, 10, 14, 24, 18, 20, 38 },
					new List<int> { 2, 4, 8, 12, 16, 24, 18, 20, 37 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.HyponShroomZombie,
						ZombieType.DoomShroomZombie,
						ZombieType.IceShroomZombie,
						ZombieType.GloomShroomZombie,
						ZombieType.FumeShroomZombie,
						ZombieType.JalapenoZombie,
						ZombieType.SquashZombie,
						ZombieType.WallNutZombie
					},
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.HyponShroomZombie,
						ZombieType.IceShroomZombie,
						ZombieType.DoomShroomZombie,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.TallNutZombie,
						ZombieType.WallNutZombie,
						ZombieType.GloomShroomZombie,
						ZombieType.FumeShroomZombie
					}
				};
			}
			BigWaveNum = new List<int> { 5, 8 };
		}
	}
	private void LV11020()
	{
		LvName = "免费日";
		StartTime = 420;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 3, 100),
			new FutureWeather(WeatherType.Rain, 6, 360),
			new FutureWeather(WeatherType.Thunder, 10, 610)
		};
		if (!OnlyInfo)
		{
			LvSpStates.Add(LVSpState.FreeDay);
			dayBgm = BgmType.WateryGraves;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie
				};
				Weights = new List<List<int>>
				{
					new List<int> { 4, 8, 12, 28, 20, 28, 40, 28, 34, 64 },
					new List<int> { 2, 4, 8, 20, 18, 24, 38, 30, 40, 60 }
				};
				SetupTime = new Vector2(12f, 15f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.BlackFootball,
						ZombieType.GargantuarRedeye
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.BlackFootball,
						ZombieType.SnorkleZombie,
						ZombieType.Gargantuar,
						ZombieType.DolphinriderZombie,
						ZombieType.GatlingZombie
					}
				};
				BigWaveNum = new List<int> { 3, 6, 9 };
			}
			else
			{
				Weights = new List<List<int>>
				{
					new List<int> { 8, 8, 24, 38, 30, 48, 58, 48, 64, 84 },
					new List<int> { 4, 8, 22, 34, 25, 34, 58, 48, 60, 78 }
				};
				SetupTime = new Vector2(8f, 12f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.DiggerZombie,
						ZombieType.BucketZombie,
						ZombieType.CatapultZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.BlackFootball,
						ZombieType.SnowRepeaterZombie,
						ZombieType.SwampGargantuarBlueEye,
						ZombieType.GargantuarHelmet,
						ZombieType.GatlingZombie,
						ZombieType.UmbrellaZombie
					},
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.TubeConeZombie,
						ZombieType.TubeBucketZombie,
						ZombieType.Polevaulter,
						ZombieType.DiggerZombie,
						ZombieType.CatapultZombie,
						ZombieType.Zomboni,
						ZombieType.SnorkleZombie,
						ZombieType.Polevaulter,
						ZombieType.DolphinriderZombie,
						ZombieType.GargantuarHelmetRedeye,
						ZombieType.GatlingZombie,
						ZombieType.UmbrellaZombie
					}
				};
				BigWaveNum = new List<int> { 3, 6, 9 };
			}
		}
	}
	private void LV11021()
	{
		if (IsEasy)
		{
			StartTime = 762;
		}
		else
		{
			StartTime = 739;
		}
		LvName = "跳跳舞会";
		LoadMapTypes = new List<MapType>
		{
			MapType.BackYard,
			MapType.Roof
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 150;
				SetupTime = new Vector2(16f, 20f);
				BigWaveNum = new List<int> { 5, 8, 11 };
				Weights = new List<List<int>>
				{
					new List<int>
					{
						1, 2, 4, 6, 8, 14, 12, 16, 24, 18,
						24, 30
					},
					new List<int>
					{
						0, 2, 4, 6, 8, 12, 10, 16, 22, 18,
						24, 33
					}
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.PogoZombie,
						ZombieType.JacksonZombie,
						ZombieType.Polevaulter,
						ZombieType.DolphinriderZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.PogoZombie,
						ZombieType.PogoZombie,
						ZombieType.Polevaulter,
						ZombieType.BungiZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 100;
				SetupTime = new Vector2(10f, 15f);
				BigWaveNum = new List<int> { 5, 8, 11 };
				Weights = new List<List<int>>
				{
					new List<int>
					{
						1, 2, 4, 6, 8, 22, 18, 26, 30, 22,
						28, 35
					},
					new List<int>
					{
						2, 2, 4, 6, 8, 22, 18, 20, 24, 20,
						28, 40
					}
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.Polevaulter,
						ZombieType.PogoZombie,
						ZombieType.JacksonZombie,
						ZombieType.DolphinriderZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.PogoZombie,
						ZombieType.BungiZombie,
						ZombieType.PogoZombie
					}
				};
			}
		}
	}
	private void LV11022()
	{
		if (IsEasy)
		{
			StartTime = 1145;
		}
		else
		{
			StartTime = 930;
		}
		LvName = "僵尸大战植物";
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard,
			MapType.Roof
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			nightBgm = BgmType.MoonGrains;
			GiveTrophy();
			CurrSeedBankType = SeedBankType.MoonBank;
			if (IsEasy)
			{
				LvNormalSunNum = 200;
				SetupTime = new Vector2(22f, 25f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 1, 3, 12, 8, 12, 18, 15, 18, 22 },
					new List<int> { 0, 1, 4, 8, 10, 12, 16, 8, 12, 18 },
					new List<int> { 0, 1, 3, 8, 10, 18, 18, 15, 20, 20 }
				};
			}
			else
			{
				LvNormalSunNum = 100;
				SetupTime = new Vector2(18f, 22f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 6, 4, 8, 12, 22, 20, 25, 40 },
					new List<int> { 0, 1, 4, 8, 10, 12, 16, 8, 12, 28 },
					new List<int> { 1, 2, 4, 10, 10, 18, 18, 15, 20, 30 }
				};
			}
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.PeaShooterZombie,
					ZombieType.SunflowerZombie,
					ZombieType.WallNutZombie,
					ZombieType.RepeaterZombie,
					ZombieType.TorchwoodZombie,
					ZombieType.GatlingZombie,
					ZombieType.JalapenoZombie,
					ZombieType.DoomShroomZombie
				},
				new List<ZombieType>
				{
					ZombieType.PeaShooterZombie,
					ZombieType.SunflowerZombie,
					ZombieType.TallNutZombie,
					ZombieType.IceShroomZombie,
					ZombieType.SnowpeaShooterZombie,
					ZombieType.SnowRepeaterZombie,
					ZombieType.WinterMelonZombie
				},
				new List<ZombieType>
				{
					ZombieType.PeaShooterZombie,
					ZombieType.SunflowerZombie,
					ZombieType.TallNutZombie,
					ZombieType.CabbagepultZombie,
					ZombieType.JalapenoZombie,
					ZombieType.GloomShroomZombie,
					ZombieType.MelonpultZombie
				}
			};
			BigWaveNum = new List<int> { 3, 6, 9 };
		}
	}
	private void LV11023()
	{
		LvName = "炸弹工厂";
		StartTime = 500;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.Roof
		};
		if (!OnlyInfo)
		{
			CardNum = 0;
			StartCardCd = false;
			dayBgm = BgmType.WateryGraves;
			nightBgm = BgmType.RigorMormist;
			BanMultyCardAdd = true;
			WeightLimit = false;
			GiveTrophy();
			FixedCard = new List<CardType>
			{
				new CardType(PlantType.SunFlower),
				new CardType(PlantType.Pot),
				new CardType(PlantType.Coffeebean),
				new CardType(PlantType.WallNut),
				new CardType(PlantType.Cherry),
				new CardType(PlantType.Cherry),
				new CardType(PlantType.PotatoMine),
				new CardType(PlantType.PotatoMine),
				new CardType(PlantType.Jalapeno),
				new CardType(PlantType.Jalapeno),
				new CardType(PlantType.Squash),
				new CardType(PlantType.IceShroom),
				new CardType(PlantType.DoomShroom)
			};
			if (IsEasy)
			{
				LvNormalSunNum = 300;
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie
				};
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 8, 10, 16, 12, 18, 28 },
					new List<int> { 1, 2, 6, 6, 12, 18, 10, 20, 28 }
				};
				SetupTime = new Vector2(12f, 15f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorZombie,
						ZombieType.BucketZombie,
						ZombieType.BlackFootball,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.Gargantuar,
						ZombieType.PaperZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.BlackFootball,
						ZombieType.GargantuarHelmet
					}
				};
				BigWaveNum = new List<int> { 5, 8 };
			}
			else
			{
				LvNormalSunNum = 200;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 8, 10, 12, 22, 18, 26, 44 },
					new List<int> { 1, 2, 6, 12, 12, 28, 18, 30, 38 }
				};
				SetupTime = new Vector2(12f, 15f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.Gargantuar,
						ZombieType.BucketZombie,
						ZombieType.BlackFootball,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.DiggerZombie,
						ZombieType.SwampGargantuarBlueEye
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.BlackFootball,
						ZombieType.GargantuarHelmet,
						ZombieType.Gargantuar
					}
				};
				BigWaveNum = new List<int> { 5, 8 };
			}
		}
	}
	private void LV11024()
	{
		StartTime = 771;
		LvName = "排山倒海2";
		LoadMapTypes = new List<MapType>
		{
			MapType.BackYard,
			MapType.Roof
		};
		if (!OnlyInfo)
		{
			LvSpStates.Add(LVSpState.PlantLikeColumn);
			dayBgm = BgmType.GrazeTheRoof;
			nightBgm = BgmType.RigorMormist;
			WeightLimit = false;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 500;
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie
				};
				Weights = new List<List<int>>
				{
					new List<int> { 2, 4, 8, 18, 12, 24, 28, 28, 44 },
					new List<int> { 2, 4, 6, 8, 12, 28, 28, 38, 48 }
				};
				SetupTime = new Vector2(12f, 15f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorZombie,
						ZombieType.BucketZombie,
						ZombieType.BlackFootball,
						ZombieType.JacksonZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.PaperZombie,
						ZombieType.JackboxZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.JackboxZombie,
						ZombieType.BlackFootball,
						ZombieType.Gargantuar,
						ZombieType.PaperZombie,
						ZombieType.CabbagepultZombie
					}
				};
				BigWaveNum = new List<int> { 5, 8 };
			}
			else
			{
				LvNormalSunNum = 300;
				Weights = new List<List<int>>
				{
					new List<int> { 4, 4, 8, 18, 28, 34, 28, 44, 64 },
					new List<int> { 4, 8, 8, 12, 18, 48, 36, 48, 64 }
				};
				SetupTime = new Vector2(12f, 15f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.Gargantuar,
						ZombieType.BucketZombie,
						ZombieType.BlackFootball,
						ZombieType.JacksonZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.JackboxZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.BlackFootball,
						ZombieType.GargantuarHelmetRedeye,
						ZombieType.MelonpultZombie,
						ZombieType.PaperZombie,
						ZombieType.CabbagepultZombie
					}
				};
				BigWaveNum = new List<int> { 5, 8 };
			}
		}
	}
	private void LV11025()
	{
		if (IsEasy)
		{
			StartTime = 1240;
		}
		else
		{
			StartTime = 1360;
		}
		LvName = "小僵尸大麻烦2";
		LoadMapTypes = new List<MapType>
		{
			MapType.BackYard,
			MapType.Roof
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 3, 0),
			new FutureWeather(WeatherType.Rain, 10, 210)
		};
		if (!OnlyInfo)
		{
			WeightLimit = false;
			LvSpStates.Add(LVSpState.SmallZombie);
			dayBgm = BgmType.GrassWalk;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 300;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 10, 10, 12, 20, 16, 20, 30 },
					new List<int> { 1, 2, 4, 10, 10, 14, 18, 20, 20, 32 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.BucketZombie,
						ZombieType.Zomboni,
						ZombieType.SnorkleZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.GargantuarRedeye
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.BucketZombie,
						ZombieType.BlackFootball,
						ZombieType.DoorAndCone,
						ZombieType.CatapultZombie,
						ZombieType.Gargantuar,
						ZombieType.TallNutZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 200;
				SetupTime = new Vector2(8f, 12f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 6, 14, 12, 14, 28, 25, 30, 45 },
					new List<int> { 2, 3, 6, 14, 22, 14, 28, 22, 35, 48 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.BucketZombie,
						ZombieType.Zomboni,
						ZombieType.SnorkleZombie,
						ZombieType.Polevaulter,
						ZombieType.BlackFootball,
						ZombieType.SwampGargantuarBlueEye,
						ZombieType.TallNutZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.BucketZombie,
						ZombieType.BlackFootball,
						ZombieType.CatapultZombie,
						ZombieType.Gargantuar,
						ZombieType.GargantuarHelmetRedeye
					}
				};
			}
			BigWaveNum = new List<int> { 3, 6, 9 };
		}
	}
	private void LV11026()
	{
		if (IsEasy)
		{
			StartTime = 666;
		}
		else
		{
			StartTime = 777;
		}
		LvName = "植物僵尸4";
		LoadMapTypes = new List<MapType>
		{
			MapType.BackYard,
			MapType.Roof
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrassWalk;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 500;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 6, 14, 18, 16, 28, 30 },
					new List<int> { 1, 1, 3, 8, 14, 18, 16, 24, 25 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.StarfruitZombie,
						ZombieType.DoomShroomZombie,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.SnowRepeaterZombie,
						ZombieType.FumeShroomZombie,
						ZombieType.TallNutZombie,
						ZombieType.SquashZombie
					},
					new List<ZombieType>
					{
						ZombieType.CabbagepultZombie,
						ZombieType.MelonpultZombie,
						ZombieType.WinterMelonZombie,
						ZombieType.UmbrellaZombie,
						ZombieType.JalapenoZombie,
						ZombieType.TallNutZombie,
						ZombieType.WallNutZombie,
						ZombieType.SquashZombie,
						ZombieType.SunflowerZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 300;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 4, 6, 14, 26, 18, 28, 35 },
					new List<int> { 2, 2, 4, 8, 14, 24, 22, 28, 38 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.StarfruitZombie,
						ZombieType.DoomShroomZombie,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.SnowRepeaterZombie,
						ZombieType.FumeShroomZombie,
						ZombieType.GloomShroomZombie,
						ZombieType.TallNutZombie,
						ZombieType.SquashZombie,
						ZombieType.SquashZombie
					},
					new List<ZombieType>
					{
						ZombieType.CabbagepultZombie,
						ZombieType.MelonpultZombie,
						ZombieType.WinterMelonZombie,
						ZombieType.UmbrellaZombie,
						ZombieType.JalapenoZombie,
						ZombieType.TallNutZombie,
						ZombieType.WallNutZombie,
						ZombieType.SquashZombie,
						ZombieType.SunflowerZombie,
						ZombieType.SunflowerZombie
					}
				};
			}
			BigWaveNum = new List<int> { 5, 8 };
		}
	}
	private void LV11027()
	{
		if (IsEasy)
		{
			StartTime = 600;
		}
		else
		{
			StartTime = 600;
		}
		LvName = "极致炎热";
		LoadMapTypes = new List<MapType>
		{
			MapType.BackYard,
			MapType.Roof
		};
		if (!OnlyInfo)
		{
			LvTemperature = 25;
			dayBgm = BgmType.GrazeTheRoof;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 500;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 3, 6, 8, 12, 22, 20, 36, 44 },
					new List<int> { 1, 2, 6, 12, 18, 20, 12, 24, 42 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.NormalZombie,
						ZombieType.TubeDoorConeZombie,
						ZombieType.TubeBucketZombie,
						ZombieType.DolphinriderZombie,
						ZombieType.SnorkleZombie,
						ZombieType.Gargantuar,
						ZombieType.RepeaterZombie,
						ZombieType.TorchwoodZombie,
						ZombieType.JalapenoZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorAndBucket,
						ZombieType.Polevaulter,
						ZombieType.Gargantuar,
						ZombieType.CatapultZombie,
						ZombieType.PaperZombie,
						ZombieType.LadderZombie,
						ZombieType.TorchwoodZombie,
						ZombieType.GatlingZombie,
						ZombieType.JalapenoZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 500;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 6, 8, 12, 22, 20, 36, 44 },
					new List<int> { 2, 2, 6, 12, 18, 28, 18, 34, 42 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.PeaShooterZombie,
						ZombieType.TubeDoorConeZombie,
						ZombieType.TubeBucketZombie,
						ZombieType.DolphinriderZombie,
						ZombieType.SnorkleZombie,
						ZombieType.Gargantuar,
						ZombieType.TorchwoodZombie,
						ZombieType.GatlingZombie,
						ZombieType.JalapenoZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorAndBucket,
						ZombieType.Polevaulter,
						ZombieType.Gargantuar,
						ZombieType.CatapultZombie,
						ZombieType.PaperZombie,
						ZombieType.LadderZombie,
						ZombieType.RepeaterZombie,
						ZombieType.TorchwoodZombie,
						ZombieType.GatlingZombie,
						ZombieType.JalapenoZombie
					}
				};
			}
			BigWaveNum = new List<int> { 5, 8 };
		}
	}
	private void LV11028()
	{
		if (IsEasy)
		{
			StartTime = 711;
		}
		else
		{
			StartTime = 821;
		}
		LvName = "大混战";
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard,
			MapType.Roof
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 3, 100),
			new FutureWeather(WeatherType.Rain, 8, 500)
		};
		if (!OnlyInfo)
		{
			CurrSeedBankType = SeedBankType.SunAndMoonBank;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 800;
				SetupTime = new Vector2(25f, 30f);
				Weights = new List<List<int>>
				{
					new List<int>
					{
						1, 2, 3, 10, 6, 8, 12, 16, 20, 30,
						20, 23, 40, 25, 35, 55
					},
					new List<int>
					{
						1, 2, 3, 8, 10, 16, 30, 15, 18, 28,
						30, 33, 40, 30, 30, 55
					},
					new List<int>
					{
						1, 2, 5, 8, 10, 18, 10, 15, 15, 20,
						20, 23, 40, 30, 30, 55
					}
				};
			}
			else
			{
				LvNormalSunNum = 600;
				SetupTime = new Vector2(18f, 22f);
				Weights = new List<List<int>>
				{
					new List<int>
					{
						2, 2, 3, 16, 12, 12, 22, 26, 30, 40,
						30, 43, 50, 50, 60, 80
					},
					new List<int>
					{
						2, 5, 8, 12, 10, 20, 30, 15, 25, 28,
						30, 33, 60, 50, 60, 75
					},
					new List<int>
					{
						1, 3, 6, 8, 10, 18, 18, 15, 20, 30,
						30, 33, 60, 50, 60, 75
					}
				};
			}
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
					ZombieType.RepeaterZombie,
					ZombieType.Gargantuar,
					ZombieType.GargantuarHelmet,
					ZombieType.BungiZombie,
					ZombieType.PogoZombie,
					ZombieType.DiggerZombie,
					ZombieType.GargantuarHelmetRedeye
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
					ZombieType.GargantuarHelmet
				},
				new List<ZombieType>
				{
					ZombieType.NormalZombie,
					ZombieType.Polevaulter,
					ZombieType.JackboxZombie,
					ZombieType.FootballZombie,
					ZombieType.RepeaterZombie,
					ZombieType.CatapultZombie,
					ZombieType.Gargantuar,
					ZombieType.GargantuarHelmet,
					ZombieType.MelonpultZombie,
					ZombieType.GargantuarHelmetRedeye,
					ZombieType.UmbrellaZombie,
					ZombieType.CabbagepultZombie
				}
			};
			BigWaveNum = new List<int> { 3, 6, 9, 12, 15 };
			TimeAction.Add(1100, () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum = 6;
				MapManager.Instance.mapList[0].GraveStoneLine = 4;
				MapManager.Instance.mapList[1].GraveStoneNum = 6;
				MapManager.Instance.mapList[1].GraveStoneLine = 4;
			});
		}
	}
	private void LV11029()
	{
		if (IsEasy)
		{
			StartTime = 1140;
		}
		else
		{
			StartTime = 1200;
		}
		LvName = "极致寒冷";
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Snow, 10, 0)
		};
		if (!OnlyInfo)
		{
			LvTemperature = -40;
			dayBgm = BgmType.WateryGraves;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 700;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 6, 8, 12, 18, 16, 20, 28 },
					new List<int> { 1, 2, 3, 8, 10, 18, 12, 18, 32 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.Zomboni,
						ZombieType.BobsledZombieSled,
						ZombieType.Polevaulter,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.Gargantuar
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Zomboni,
						ZombieType.BobsledZombieSled,
						ZombieType.PaperZombie,
						ZombieType.BucketZombie,
						ZombieType.DoorAndCone,
						ZombieType.IceShroomZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 500;
				SetupTime = new Vector2(8f, 12f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 6, 8, 12, 28, 22, 28, 34 },
					new List<int> { 1, 2, 3, 6, 10, 28, 18, 28, 42 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.BucketZombie,
						ZombieType.Zomboni,
						ZombieType.BobsledZombieSled,
						ZombieType.Gargantuar,
						ZombieType.Polevaulter,
						ZombieType.SnowRepeaterZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.Zomboni,
						ZombieType.BobsledZombieSled,
						ZombieType.DoorAndCone,
						ZombieType.GargantuarRedeye,
						ZombieType.IceShroomZombie,
						ZombieType.WinterMelonZombie
					}
				};
			}
			BigWaveNum = new List<int> { 5, 8 };
			BigWaveAction = () =>
			{
				ZombieManager.Instance.UpdateZombieOnRandomLine(ZombieType.Yeti, MapManager.Instance.mapList[Random.Range(0, 2)].transform.position);
			};
		}
	}
	private void LV11030()
	{
		if (IsEasy)
		{
			StartTime = 480;
		}
		else
		{
			StartTime = 1200;
		}
		LvName = "植物僵尸5";
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard,
			MapType.Roof
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 3, 320),
			new FutureWeather(WeatherType.Rain, 8, 999)
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrassWalk;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				LvNormalSunNum = 600;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 8, 12, 18, 10, 14, 28 },
					new List<int> { 1, 1, 3, 4, 14, 16, 12, 20, 30 },
					new List<int> { 1, 1, 3, 8, 14, 22, 12, 22, 25 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.HyponShroomZombie,
						ZombieType.IceShroomZombie,
						ZombieType.TorchwoodZombie,
						ZombieType.RepeaterZombie,
						ZombieType.GatlingZombie,
						ZombieType.JalapenoZombie,
						ZombieType.SquashZombie,
						ZombieType.WallNutZombie,
						ZombieType.SunflowerZombie,
						ZombieType.SunflowerZombie
					},
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.StarfruitZombie,
						ZombieType.DoomShroomZombie,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.SnowRepeaterZombie,
						ZombieType.FumeShroomZombie,
						ZombieType.GloomShroomZombie,
						ZombieType.TallNutZombie,
						ZombieType.SquashZombie,
						ZombieType.SquashZombie
					},
					new List<ZombieType>
					{
						ZombieType.CabbagepultZombie,
						ZombieType.MelonpultZombie,
						ZombieType.WinterMelonZombie,
						ZombieType.UmbrellaZombie,
						ZombieType.JalapenoZombie,
						ZombieType.TallNutZombie,
						ZombieType.WallNutZombie,
						ZombieType.SquashZombie,
						ZombieType.SunflowerZombie,
						ZombieType.SunflowerZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 400;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 4, 8, 10, 14, 24, 16, 24, 38 },
					new List<int> { 2, 2, 3, 4, 14, 16, 18, 28, 35 },
					new List<int> { 1, 3, 3, 8, 14, 22, 18, 28, 35 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.HyponShroomZombie,
						ZombieType.IceShroomZombie,
						ZombieType.TorchwoodZombie,
						ZombieType.RepeaterZombie,
						ZombieType.GatlingZombie,
						ZombieType.JalapenoZombie,
						ZombieType.SquashZombie,
						ZombieType.WallNutZombie,
						ZombieType.SunflowerZombie,
						ZombieType.SunflowerZombie
					},
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.StarfruitZombie,
						ZombieType.DoomShroomZombie,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.SnowRepeaterZombie,
						ZombieType.FumeShroomZombie,
						ZombieType.GloomShroomZombie,
						ZombieType.TallNutZombie,
						ZombieType.SquashZombie,
						ZombieType.SquashZombie
					},
					new List<ZombieType>
					{
						ZombieType.CabbagepultZombie,
						ZombieType.MelonpultZombie,
						ZombieType.WinterMelonZombie,
						ZombieType.UmbrellaZombie,
						ZombieType.JalapenoZombie,
						ZombieType.TallNutZombie,
						ZombieType.WallNutZombie,
						ZombieType.SquashZombie,
						ZombieType.SunflowerZombie,
						ZombieType.SunflowerZombie
					}
				};
			}
			BigWaveNum = new List<int> { 5, 8 };
		}
	}
	private void LV11031()
	{
		LvName = "小游戏派对";
		StartTime = 480;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 3, 100),
			new FutureWeather(WeatherType.Rain, 6, 360),
			new FutureWeather(WeatherType.Thunder, 10, 610)
		};
		if (!OnlyInfo)
		{
			StartCardCd = false;
			LvSpStates.Add(LVSpState.FreeDay);
			LvSpStates.Add(LVSpState.NutBowling);
			LvSpStates.Add(LVSpState.PlantReverse);
			LvSpStates.Add(LVSpState.SleepDay);
			dayBgm = BgmType.WateryGraves;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			if (IsEasy)
			{
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie,
					ZombieType.NormalZombie
				};
				Weights = new List<List<int>>
				{
					new List<int> { 2, 4, 8, 18, 20, 28, 40, 28, 34, 54 },
					new List<int> { 2, 4, 8, 20, 18, 24, 38, 30, 40, 50 }
				};
				SetupTime = new Vector2(12f, 15f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.BlackFootball,
						ZombieType.Zomboni,
						ZombieType.GargantuarHelmet
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.TubeConeZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.BlackFootball,
						ZombieType.SnorkleZombie,
						ZombieType.Gargantuar,
						ZombieType.PeaShooterZombie
					}
				};
				BigWaveNum = new List<int> { 3, 6, 9 };
			}
			else
			{
				Weights = new List<List<int>>
				{
					new List<int> { 4, 8, 8, 28, 20, 38, 50, 48, 54, 74 },
					new List<int> { 3, 8, 8, 28, 25, 34, 58, 40, 60, 70 }
				};
				SetupTime = new Vector2(8f, 12f);
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.DiggerZombie,
						ZombieType.BucketZombie,
						ZombieType.CatapultZombie,
						ZombieType.Polevaulter,
						ZombieType.FootballZombie,
						ZombieType.BlackFootball,
						ZombieType.SnowRepeaterZombie,
						ZombieType.GargantuarRedeye,
						ZombieType.GargantuarHelmet
					},
					new List<ZombieType>
					{
						ZombieType.PeaShooterZombie,
						ZombieType.TubeConeZombie,
						ZombieType.TubeBucketZombie,
						ZombieType.Polevaulter,
						ZombieType.DiggerZombie,
						ZombieType.CatapultZombie,
						ZombieType.Zomboni,
						ZombieType.SnorkleZombie,
						ZombieType.Polevaulter,
						ZombieType.DolphinriderZombie,
						ZombieType.GargantuarHelmetRedeye,
						ZombieType.RepeaterZombie
					}
				};
				BigWaveNum = new List<int> { 3, 6, 9 };
			}
			StartAction = () =>
			{
				MapManager.Instance.CreatePortal(2, 0);
				MapManager.Instance.CreatePortal(2, 2);
			};
		}
	}
	private void LV11032()
	{
		StartTime = 434;
		LvName = "终极决战";
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard,
			MapType.Roof
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 6, 466),
			new FutureWeather(WeatherType.Thunder, 10, 586)
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.GrazeTheRoof;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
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
						20, 23, 40, 25, 35, 35, 30, 40, 55
					},
					new List<int>
					{
						1, 2, 3, 8, 10, 16, 30, 15, 18, 28,
						30, 33, 40, 30, 30, 45, 30, 40, 55
					},
					new List<int>
					{
						0, 1, 3, 8, 10, 18, 10, 15, 15, 20,
						20, 23, 40, 30, 30, 45, 30, 45, 55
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
						ZombieType.GatlingZombie,
						ZombieType.TorchwoodZombie,
						ZombieType.GargantuarHelmet,
						ZombieType.BungiZombie,
						ZombieType.LadderZombie,
						ZombieType.JacksonZombie,
						ZombieType.RepeaterZombie,
						ZombieType.RoadrollerZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.DiggerZombie,
						ZombieType.Polevaulter,
						ZombieType.SnorkleZombie,
						ZombieType.DolphinriderZombie,
						ZombieType.PaperZombie,
						ZombieType.ConeZombie,
						ZombieType.DoorAndCone,
						ZombieType.JackboxZombie,
						ZombieType.Gargantuar,
						ZombieType.CatapultZombie,
						ZombieType.Zomboni,
						ZombieType.GargantuarRedeye,
						ZombieType.JalapenoZombie,
						ZombieType.SnowRepeaterZombie,
						ZombieType.HeavyBungiZombie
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
						ZombieType.LadderZombie,
						ZombieType.WinterMelonZombie,
						ZombieType.CabbagepultZombie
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
						30, 33, 50, 40, 50, 70, 40, 50, 85
					},
					new List<int>
					{
						2, 2, 3, 12, 10, 20, 30, 15, 25, 28,
						30, 33, 60, 40, 50, 65, 40, 50, 85
					},
					new List<int>
					{
						2, 2, 3, 8, 10, 18, 18, 15, 20, 30,
						30, 33, 50, 40, 50, 65, 40, 50, 85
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
						ZombieType.GatlingZombie,
						ZombieType.TorchwoodZombie,
						ZombieType.GargantuarHelmet,
						ZombieType.BungiZombie,
						ZombieType.PogoZombie,
						ZombieType.DiggerZombie,
						ZombieType.GargantuarHelmetRedeye,
						ZombieType.LadderZombie,
						ZombieType.JacksonZombie,
						ZombieType.DoomShroomZombie,
						ZombieType.RepeaterZombie,
						ZombieType.UmbrellaZombie,
						ZombieType.RoadrollerZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.DiggerZombie,
						ZombieType.Polevaulter,
						ZombieType.SnorkleZombie,
						ZombieType.DolphinriderZombie,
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
						ZombieType.JalapenoZombie,
						ZombieType.SnowRepeaterZombie,
						ZombieType.TallNutZombie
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
						ZombieType.WinterMelonZombie,
						ZombieType.IceShroomZombie,
						ZombieType.UmbrellaZombie
					}
				};
			}
			BigWaveNum = new List<int> { 3, 6, 9, 12, 15, 18 };
			TimeAction.Add(1000, () =>
			{
				MapManager.Instance.mapList[0].GraveStoneNum = 10;
				MapManager.Instance.mapList[0].GraveStoneLine = 4;
				MapManager.Instance.mapList[1].GraveStoneNum = 8;
				MapManager.Instance.mapList[1].GraveStoneLine = 4;
			});
		}
	}
	private void LV11033()
	{
		if (IsEasy)
		{
			StartTime = 790;
		}
		else
		{
			StartTime = 880;
		}
		LvName = "蹦极闪电战";
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.Roof
		};
		if (!OnlyInfo)
		{
			BungiSpRate = 0.9f;
			LvSpStates.Add(LVSpState.BungiMode);
			dayBgm = BgmType.GrazeTheRoof;
			nightBgm = BgmType.RigorMormist;
			BootySprite = BootySprite.MoneyBag;
			ShowAwardText("你获得了一些钱!", "金币袋", "袋中的钱币已存入你的手中");
			if (IsEasy)
			{
				LvNormalSunNum = 450;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 3, 6, 10, 18, 8, 15, 25 },
					new List<int> { 1, 3, 8, 6, 15, 8, 15, 25 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.GargantuarRedeye,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.RoadrollerZombie,
						ZombieType.Zomboni,
						ZombieType.RepeaterZombie,
						ZombieType.HeavyBungiZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.BucketZombie,
						ZombieType.ConeZombie,
						ZombieType.Gargantuar
					}
				};
			}
			else
			{
				LvNormalSunNum = 550;
				SetupTime = new Vector2(12f, 15f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 4, 6, 14, 23, 14, 22, 35 },
					new List<int> { 2, 3, 8, 10, 18, 12, 21, 35 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.GargantuarRedeye,
						ZombieType.ConeZombie,
						ZombieType.BucketZombie,
						ZombieType.RoadrollerZombie,
						ZombieType.Zomboni,
						ZombieType.RepeaterZombie,
						ZombieType.HeavyBungiZombie,
						ZombieType.JacksonZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.BucketZombie,
						ZombieType.ConeZombie,
						ZombieType.LadderZombie,
						ZombieType.GargantuarRedeye,
						ZombieType.JackboxZombie,
						ZombieType.JalapenoZombie
					}
				};
			}
			BigWaveNum = new List<int> { 4, 7 };
		}
	}
	private void LV11034()
	{
		if (IsEasy)
		{
			StartTime = 480;
		}
		else
		{
			StartTime = 720;
		}
		LvName = "手套战争1";
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (!OnlyInfo)
		{
			CardNum = 4;
			BanMultyCardAdd = true;
			dayBgm = BgmType.GrassWalk;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			EnablePlantGlove = true;
			FixedCard = new List<CardType>
			{
				new CardType(PlantType.Lilypad),
				new CardType(PlantType.Cherry),
				new CardType(PlantType.PotatoMine),
				new CardType(PlantType.Squash)
			};
			if (IsEasy)
			{
				LvNormalSunNum = 50;
				SetupTime = new Vector2(3f, 5f);
				Weights = new List<List<int>>
				{
					new List<int> { 3, 3, 8, 12, 16, 8, 12, 18 },
					new List<int> { 3, 8, 6, 12, 14, 8, 10, 16 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.PeaShooterZombie,
						ZombieType.DoorZombie,
						ZombieType.BucketZombie,
						ZombieType.BalloonZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.DoorZombie,
						ZombieType.ConeZombie
					}
				};
				StartPlants = new List<List<List<PlantType>>>
				{
					new List<List<PlantType>>
					{
						new List<PlantType>
						{
							PlantType.Nope,
							PlantType.WallNut,
							PlantType.GatlingPea
						},
						new List<PlantType>
						{
							PlantType.Nope,
							PlantType.ThreePeater,
							PlantType.SnowPea
						},
						new List<PlantType>
						{
							PlantType.Nope,
							PlantType.Melonpult,
							PlantType.Cactus
						},
						new List<PlantType>
						{
							PlantType.Nope,
							PlantType.Tallnut,
							PlantType.Torchwood
						},
						new List<PlantType>
						{
							PlantType.Nope,
							PlantType.TwinSunflower,
							PlantType.Cabbagepult
						}
					}
				};
			}
			else
			{
				LvNormalSunNum = 0;
				SetupTime = new Vector2(1f, 3f);
				Weights = new List<List<int>>
				{
					new List<int> { 6, 8, 10, 10, 22, 14, 15, 25 },
					new List<int> { 6, 8, 10, 10, 22, 14, 18, 25 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.PeaShooterZombie,
						ZombieType.DoorZombie,
						ZombieType.BucketZombie,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.BalloonZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.Polevaulter,
						ZombieType.PaperZombie,
						ZombieType.DoorZombie,
						ZombieType.ConeZombie,
						ZombieType.RepeaterZombie,
						ZombieType.CatapultZombie
					}
				};
				StartPlants = new List<List<List<PlantType>>>
				{
					new List<List<PlantType>>
					{
						new List<PlantType>
						{
							PlantType.Nope,
							PlantType.SunFlower,
							PlantType.GatlingPea
						},
						new List<PlantType>
						{
							PlantType.Nope,
							PlantType.ThreePeater,
							PlantType.SnowPea
						},
						new List<PlantType>
						{
							PlantType.Umbrellaleaf,
							PlantType.Melonpult,
							PlantType.Cactus
						},
						new List<PlantType>
						{
							PlantType.Nope,
							PlantType.Tallnut,
							PlantType.Torchwood
						},
						new List<PlantType>
						{
							PlantType.Nope,
							PlantType.SunFlower,
							PlantType.Cabbagepult
						}
					}
				};
			}
			BigWaveNum = new List<int> { 4, 7 };
		}
	}
	private void LV11035()
	{
		if (IsEasy)
		{
			StartTime = 1200;
		}
		else
		{
			StartTime = 1280;
		}
		LvName = "手套战争2";
		CurrSeedBankType = SeedBankType.MoonBank;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontYard,
			MapType.BackYard
		};
		if (!OnlyInfo)
		{
			CardNum = 6;
			BanMultyCardAdd = true;
			dayBgm = BgmType.GrassWalk;
			nightBgm = BgmType.RigorMormist;
			GiveTrophy();
			EnableZombieGlove = true;
			FixedCard = new List<CardType>
			{
				new CardType(PlantType.MoonTombStone),
				new CardType(ZombieType.PeaShooterZombie),
				new CardType(ZombieType.SnowpeaShooterZombie),
				new CardType(ZombieType.FumeShroomZombie),
				new CardType(ZombieType.CabbagepultZombie),
				new CardType(ZombieType.BucketZombie),
				new CardType(ZombieType.DoorAndBucket)
			};
			if (IsEasy)
			{
				LvNormalSunNum = 300;
				SetupTime = new Vector2(3f, 5f);
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 10, 16, 15, 16, 26 },
					new List<int> { 1, 2, 6, 8, 20, 15, 18, 25 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.PeaShooterZombie,
						ZombieType.ConeZombie,
						ZombieType.Polevaulter,
						ZombieType.BucketZombie,
						ZombieType.CatapultZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.PaperZombie,
						ZombieType.ConeZombie,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.BucketZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 200;
				SetupTime = new Vector2(1f, 3f);
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 10, 15, 22, 18, 24, 35 },
					new List<int> { 2, 3, 14, 15, 22, 20, 28, 35 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.RepeaterZombie,
						ZombieType.SnowpeaShooterZombie,
						ZombieType.BucketZombie,
						ZombieType.Polevaulter,
						ZombieType.CatapultZombie
					},
					new List<ZombieType>
					{
						ZombieType.NormalZombie,
						ZombieType.ConeZombie,
						ZombieType.RepeaterZombie,
						ZombieType.PaperZombie,
						ZombieType.BucketZombie,
						ZombieType.FootballZombie,
						ZombieType.Polevaulter,
						ZombieType.Zomboni
					}
				};
			}
			BigWaveNum = new List<int> { 4, 7 };
		}
	}
}
