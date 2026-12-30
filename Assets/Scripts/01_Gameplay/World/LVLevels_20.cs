using System.Collections.Generic;
using SaveClass;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;

public partial class LV
{
	private void LV20001()
	{
		StartTime = 900;
		LoadMapTypes = new List<MapType> { MapType.FrontSwamp };
		if (!OnlyInfo)
		{
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(500);
			if (IsEasy)
			{
				Weights = new List<List<int>>
				{
					new List<int> { 1, 1, 3, 6, 18, 12, 20 }
				};
			}
			else
			{
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 8, 22, 18, 28 }
				};
			}
			LvNormalSunNum = 100;
			SetupTime = new Vector2(15f, 18f);
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor
				}
			};
			BigWaveNum = new List<int> { 4, 6 };
		}
	}
	private void LV20002()
	{
		StartTime = 700;
		LoadMapTypes = new List<MapType> { MapType.FrontSwamp };
		if (!OnlyInfo)
		{
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(500);
			if (IsEasy)
			{
				LvNormalSunNum = 150;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 2, 4, 10, 6, 8, 12, 20 }
				};
			}
			else
			{
				LvNormalSunNum = 100;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 3, 6, 14, 8, 10, 18, 28 }
				};
			}
			SetupTime = new Vector2(13f, 15f);
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.StoolZombie
				}
			};
			BigWaveNum = new List<int> { 4, 8 };
		}
	}
	private void LV20003()
	{
		StartTime = 700;
		LoadMapTypes = new List<MapType> { MapType.FrontSwamp };
		if (!OnlyInfo)
		{
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(500);
			if (IsEasy)
			{
				LvNormalSunNum = 150;
				Weights = new List<List<int>>
				{
					new List<int>
					{
						1, 2, 2, 6, 10, 6, 8, 12, 20, 18,
						25
					}
				};
			}
			else
			{
				LvNormalSunNum = 100;
				Weights = new List<List<int>>
				{
					new List<int>
					{
						2, 2, 3, 6, 14, 8, 10, 18, 28, 20,
						35
					}
				};
			}
			SetupTime = new Vector2(13f, 15f);
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.SwampDoorAndStool,
					ZombieType.StoolZombie
				}
			};
			BigWaveNum = new List<int> { 4, 8, 10 };
		}
	}
	private void LV20004()
	{
		LoadMapTypes = new List<MapType> { MapType.FrontSwamp };
		StartTime = 12;
		if (!OnlyInfo)
		{
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(500);
			if (IsEasy)
			{
				LvNormalSunNum = 150;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 6, 18, 12, 22, 10, 16, 26 }
				};
			}
			else
			{
				LvNormalSunNum = 50;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 8, 8, 24, 18, 28, 14, 20, 30 }
				};
			}
			CardNum = 15;
			SetupTime = new Vector2(10f, 12f);
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.SwampDoorAndStool,
					ZombieType.SwampDoorAndBucket,
					ZombieType.StoolZombie
				}
			};
			BigWaveNum = new List<int> { 4, 6, 9 };
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(3);
			};
			TimeAction.Add(120, () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
			});
		}
	}
	private void LV20005()
	{
		StartTime = 45;
		LoadMapTypes = new List<MapType> { MapType.BackSwamp };
		if (!OnlyInfo)
		{
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(500);
			if (IsEasy)
			{
				LvNormalSunNum = 200;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 3, 5, 12, 16, 12, 16, 20, 24 }
				};
			}
			else
			{
				LvNormalSunNum = 75;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 6, 8, 12, 20, 16, 20, 24, 36 }
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagBucketSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampBucket
				};
			}
			SetupTime = new Vector2(13f, 15f);
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.SwampDoorAndBucket
				}
			};
			BigWaveNum = new List<int> { 5, 9 };
		}
	}
	private void LV20006()
	{
		LoadMapTypes = new List<MapType> { MapType.FrontSwamp };
		StartTime = 60;
		if (!OnlyInfo)
		{
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(500);
			if (IsEasy)
			{
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 3, 4, 10, 10, 15 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampBucket,
						ZombieType.Ghost,
						ZombieType.Ghost
					}
				};
			}
			else
			{
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 3, 6, 18, 16, 22 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampBucket,
						ZombieType.StoolZombie,
						ZombieType.Ghost,
						ZombieType.Ghost,
						ZombieType.Ghost
					}
				};
			}
			LvNormalSunNum = 100;
			SetupTime = new Vector2(13f, 15f);
			BigWaveNum = new List<int> { 6 };
		}
	}
	private void LV20007()
	{
		LoadMapTypes = new List<MapType> { MapType.FrontSwamp };
		StartTime = 100;
		if (!OnlyInfo)
		{
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(500);
			if (IsEasy)
			{
				Weights = new List<List<int>>
				{
					new List<int>
					{
						1, 2, 3, 6, 12, 8, 10, 12, 22, 25,
						35
					}
				};
			}
			else
			{
				Weights = new List<List<int>>
				{
					new List<int>
					{
						2, 2, 3, 6, 18, 10, 12, 18, 28, 35,
						48
					}
				};
			}
			LvNormalSunNum = 100;
			SetupTime = new Vector2(13f, 15f);
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.StoolZombie,
					ZombieType.Ghost,
					ZombieType.Ghost
				}
			};
			BigWaveNum = new List<int> { 4, 8, 10 };
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(3);
			};
			TimeAction.Add(150, () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
			});
		}
	}
	private void LV20008()
	{
		LvNormalSunNum = 100;
		StartTime = 420;
		LoadMapTypes = new List<MapType> { MapType.FrontSwamp };
		if (!OnlyInfo)
		{
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(500);
			if (IsEasy)
			{
				LvNormalSunNum = 125;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 3, 5, 12, 12, 18 }
				};
			}
			else
			{
				LvNormalSunNum = 75;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 6, 8, 12, 16, 26 }
				};
			}
			SetupTime = new Vector2(13f, 15f);
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.StoolZombie,
					ZombieType.SwampDoorAndStool,
					ZombieType.Crocodile,
					ZombieType.Crocodile,
					ZombieType.Crocodile
				}
			};
			BigWaveNum = new List<int> { 6 };
		}
	}
	private void LV20009()
	{
		StartTime = 466;
		LoadMapTypes = new List<MapType> { MapType.BackSwamp };
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 4, 0)
		};
		if (!OnlyInfo)
		{
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			BootySprite = BootySprite.ZombieNote;
			ShowAwardText("你获得了一个新的道具!", "纸条", "两面夹击");
			if (IsEasy)
			{
				LvNormalSunNum = 150;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 3, 5, 12, 16, 12, 12, 16, 24 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampBucket,
						ZombieType.SwampDoor,
						ZombieType.SwampDoorAndStool,
						ZombieType.Crocodile,
						ZombieType.Crocodile
					}
				};
			}
			else
			{
				LvNormalSunNum = 75;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 6, 8, 12, 22, 18, 20, 24, 36 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampBucket,
						ZombieType.SwampDoor,
						ZombieType.StoolZombie,
						ZombieType.SwampDoorAndStool,
						ZombieType.Crocodile,
						ZombieType.Crocodile,
						ZombieType.Crocodile,
						ZombieType.Ghost
					}
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagBucketSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampBucket
				};
			}
			SetupTime = new Vector2(13f, 15f);
			BigWaveNum = new List<int> { 5, 9 };
		}
	}
	private void LV20010()
	{
		StartTime = 480;
		BootyPlant = PlantType.JellyShroom;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontSwamp,
			MapType.BackSwamp
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 4, 0),
			new FutureWeather(WeatherType.Rain, 10, 344)
		};
		if (!OnlyInfo)
		{
			ShowAwardText("你获得了一株新的植物!", PlantManager.Instance != null ? PlantManager.Instance.GetPlantName(BootyPlant) : BootyPlant.ToString(), "改变子弹方向或弹飞子弹，\n并提升子弹伤害");
			FirstBootyEvent = () =>
			{
				if (PlayerManager.Instance != null)
					PlayerManager.Instance.Money += 1500;
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			WaterZombieNum = 4;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			SetupTime = new Vector2(13f, 15f);
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			BigWaveNum = new List<int> { 4, 7 };
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.Crocodile,
					ZombieType.SwampDoor
				},
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.StoolZombie,
					ZombieType.Ghost,
					ZombieType.Crocodile
				}
			};
			if (IsEasy)
			{
				LvNormalSunNum = 250;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 1, 2, 4, 12, 8, 12, 20 },
					new List<int> { 0, 1, 3, 4, 10, 10, 14, 16 }
				};
			}
			else
			{
				LvNormalSunNum = 100;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 2, 4, 18, 8, 12, 26 },
					new List<int> { 1, 1, 3, 4, 16, 10, 14, 26 }
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagBucketSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampBucket
				};
			}
		}
	}
	private void LV20011()
	{
		LvNormalSunNum = 100;
		StartTime = 524;
		LoadMapTypes = new List<MapType> { MapType.FrontSwamp };
		if (!OnlyInfo)
		{
			WaterZombieNum = 4;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(500);
			if (IsEasy)
			{
				LvNormalSunNum = 150;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 1, 2, 4, 12, 10, 12, 24 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampNormal,
						ZombieType.SwampBucket,
						ZombieType.SwampDoor,
						ZombieType.SwampDoorAndStool,
						ZombieType.SwampGargantuar
					}
				};
			}
			else
			{
				LvNormalSunNum = 75;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 3, 6, 16, 10, 20, 32 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampNormal,
						ZombieType.SwampBucket,
						ZombieType.SwampDoor,
						ZombieType.SwampDoorAndStool,
						ZombieType.Crocodile,
						ZombieType.Ghost,
						ZombieType.SwampGargantuar
					}
				};
			}
			SetupTime = new Vector2(10f, 15f);
			BigWaveNum = new List<int> { 7 };
		}
	}
	private void LV20012()
	{
		StartTime = 622;
		LoadMapTypes = new List<MapType> { MapType.BackSwamp };
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 8, 0)
		};
		if (!OnlyInfo)
		{
			WaterZombieNum = 4;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(500);
			if (IsEasy)
			{
				LvNormalSunNum = 250;
				Weights = new List<List<int>>
				{
					new List<int>
					{
						1, 1, 2, 4, 4, 8, 20, 12, 16, 20,
						26
					}
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampNormal,
						ZombieType.SwampBucket,
						ZombieType.SwampDoor,
						ZombieType.SwampDoorAndStool,
						ZombieType.SwampGargantuar,
						ZombieType.SwampGargantuarNoCro
					}
				};
			}
			else
			{
				LvNormalSunNum = 150;
				Weights = new List<List<int>>
				{
					new List<int>
					{
						2, 2, 3, 6, 8, 12, 28, 16, 20, 24,
						35
					}
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampNormal,
						ZombieType.SwampBucket,
						ZombieType.SwampDoor,
						ZombieType.SwampDoorAndStool,
						ZombieType.Crocodile,
						ZombieType.SwampGargantuar,
						ZombieType.Ghost,
						ZombieType.SwampGargantuarNoCro
					}
				};
			}
			SetupTime = new Vector2(12f, 15f);
			BigWaveNum = new List<int> { 6, 10 };
		}
	}
	private void LV20013()
	{
		StartTime = 666;
		LoadMapTypes = new List<MapType> { MapType.BackSwamp };
		if (!OnlyInfo)
		{
			WaterZombieNum = 4;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(600);
			if (IsEasy)
			{
				LvNormalSunNum = 200;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 1, 3, 6, 14, 12, 14, 22 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampBucket,
						ZombieType.SwampDoor,
						ZombieType.StoolZombie,
						ZombieType.Ghost,
						ZombieType.Crocodile
					}
				};
			}
			else
			{
				LvNormalSunNum = 100;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 6, 8, 24, 18, 16, 32 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampBucket,
						ZombieType.SwampDoor,
						ZombieType.StoolZombie,
						ZombieType.Ghost,
						ZombieType.Crocodile,
						ZombieType.SwampGargantuar
					}
				};
			}
			SetupTime = new Vector2(10f, 12f);
			BigWaveNum = new List<int> { 4, 7 };
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(4);
			};
			TimeAction.Add(734, () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
			});
		}
	}
	private void LV20014()
	{
		StartTime = 722;
		LoadMapTypes = new List<MapType> { MapType.FrontSwamp };
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 6, 0),
			new FutureWeather(WeatherType.Thunder, 10, 40)
		};
		if (!OnlyInfo)
		{
			WaterZombieNum = 4;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(1500);
			if (IsEasy)
			{
				LvNormalSunNum = 500;
				SetupTime = new Vector2(14f, 16f);
				Weights = new List<List<int>>
				{
					new List<int>
					{
						1, 2, 4, 6, 18, 12, 20, 12, 16, 24,
						20, 25, 25, 30, 35
					}
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampNormal,
						ZombieType.SwampBucket,
						ZombieType.SwampDoor,
						ZombieType.StoolZombie,
						ZombieType.SwampGargantuar,
						ZombieType.Crocodile
					}
				};
			}
			else
			{
				LvNormalSunNum = 300;
				SetupTime = new Vector2(10f, 12f);
				Weights = new List<List<int>>
				{
					new List<int>
					{
						2, 2, 8, 8, 24, 18, 28, 14, 20, 30,
						20, 25, 45, 38, 55
					}
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampBucket,
						ZombieType.SwampDoor,
						ZombieType.StoolZombie,
						ZombieType.Ghost,
						ZombieType.Crocodile,
						ZombieType.SwampGargantuar
					}
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagBucketSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampBucket
				};
			}
			BigWaveNum = new List<int> { 4, 6, 9, 12, 14 };
		}
	}
	private void LV20015()
	{
		StartTime = 860;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontSwamp,
			MapType.BackSwamp
		};
		if (!OnlyInfo)
		{
			GiveMoneyBag(1500);
			WaterZombieNum = 4;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			SetupTime = new Vector2(13f, 15f);
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			BigWaveNum = new List<int> { 4, 7 };
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.Crocodile,
					ZombieType.SwampDoor,
					ZombieType.SwampGargantuar
				},
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.StoolZombie,
					ZombieType.Ghost,
					ZombieType.Crocodile,
					ZombieType.SwampGargantuar
				}
			};
			if (IsEasy)
			{
				LvNormalSunNum = 250;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 1, 2, 4, 12, 8, 12, 16 },
					new List<int> { 0, 1, 3, 4, 12, 8, 12, 16 }
				};
			}
			else
			{
				LvNormalSunNum = 100;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 2, 4, 12, 12, 16, 26 },
					new List<int> { 1, 2, 3, 4, 18, 14, 18, 28 }
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagBucketSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampBucket
				};
			}
			MapOverAction = () =>
			{
				MapManager.Instance.mapList[0].fog.CreateFog(4);
				MapManager.Instance.mapList[1].fog.CreateFog(4);
			};
			TimeAction.Add(982, () =>
			{
				MapManager.Instance.mapList[0].fog.MoveIn();
				MapManager.Instance.mapList[1].fog.MoveIn();
			});
		}
	}
	private void LV20016()
	{
		if (IsEasy)
		{
			StartTime = 900;
		}
		else
		{
			StartTime = 1000;
		}
		LoadMapTypes = new List<MapType> { MapType.FrontSwamp };
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 2, 0)
		};
		if (!OnlyInfo)
		{
			GiveMoneyBag(1500);
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			SetupTime = new Vector2(13f, 15f);
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SlimeZombie
			};
			BigWaveNum = new List<int> { 5 };
			if (IsEasy)
			{
				LvNormalSunNum = 150;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 3, 4, 8, 18 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampDoor,
						ZombieType.SwampBucket,
						ZombieType.SlimeZombie,
						ZombieType.SwampDoorAndBucket
					}
				};
			}
			else
			{
				LvNormalSunNum = 100;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 5, 8, 10, 24 }
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagBucketSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.SlimeZombie,
					ZombieType.SlimeZombie,
					ZombieType.SwampBucket
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampDoor,
						ZombieType.SwampBucket,
						ZombieType.SlimeZombie,
						ZombieType.SwampGargantuar,
						ZombieType.Ghost
					}
				};
			}
		}
	}
	private void LV20017()
	{
		if (IsEasy)
		{
			StartTime = 980;
		}
		else
		{
			StartTime = 1080;
		}
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontSwamp,
			MapType.BackSwamp
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 2, 0),
			new FutureWeather(WeatherType.Rain, 6, 280),
			new FutureWeather(WeatherType.Clear, 0, 710)
		};
		if (!OnlyInfo)
		{
			GiveMoneyBag(1500);
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			WaterZombieNum = 2;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			SetupTime = new Vector2(13f, 15f);
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SlimeZombie,
				ZombieType.SlimeZombie
			};
			BigWaveNum = new List<int> { 3, 7 };
			if (IsEasy)
			{
				LvNormalSunNum = 250;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 3, 8, 6, 10, 12, 24 },
					new List<int> { 1, 2, 3, 8, 8, 8, 12, 22 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampDoor,
						ZombieType.Ghost,
						ZombieType.SlimeZombie,
						ZombieType.SwampGargantuar
					},
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.StoolZombie,
						ZombieType.SwampBucket,
						ZombieType.Crocodile,
						ZombieType.SlimeZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 150;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 6, 10, 8, 10, 16, 28 },
					new List<int> { 2, 4, 6, 10, 8, 12, 18, 30 }
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagBucketSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampBucket
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampDoor,
						ZombieType.Ghost,
						ZombieType.SlimeZombie,
						ZombieType.SwampGargantuar
					},
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.StoolZombie,
						ZombieType.SwampBucket,
						ZombieType.Ghost,
						ZombieType.Crocodile,
						ZombieType.SlimeZombie,
						ZombieType.SwampGargantuar
					}
				};
			}
		}
	}
	private void LV20018()
	{
		if (IsEasy)
		{
			StartTime = 1020;
		}
		else
		{
			StartTime = 1099;
		}
		LoadMapTypes = new List<MapType> { MapType.BackSwamp };
		if (!OnlyInfo)
		{
			GiveMoneyBag(1500);
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			WaterZombieNum = 2;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			SetupTime = new Vector2(13f, 15f);
			BigWaveNum = new List<int> { 5 };
			if (IsEasy)
			{
				LvNormalSunNum = 250;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 6, 8, 12 }
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagSwampZombie,
					ZombieType.StarveZombie,
					ZombieType.SwampNormal
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampDoor,
						ZombieType.BucketZombie,
						ZombieType.StarveZombie
					}
				};
			}
			else
			{
				LvNormalSunNum = 150;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 4, 8, 12, 22 }
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagSwampZombie,
					ZombieType.StarveZombie,
					ZombieType.StarveZombie
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampDoor,
						ZombieType.StoolZombie,
						ZombieType.Ghost,
						ZombieType.StarveZombie,
						ZombieType.SlimeZombie
					}
				};
			}
		}
	}
	private void LV20019()
	{
		if (IsEasy)
		{
			StartTime = 960;
		}
		else
		{
			StartTime = 1080;
		}
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontSwamp,
			MapType.BackSwamp
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 1, 0),
			new FutureWeather(WeatherType.Rain, 10, 280),
			new FutureWeather(WeatherType.Clear, 0, 710)
		};
		if (!OnlyInfo)
		{
			GiveMoneyBag(1500);
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			WaterZombieNum = 2;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			SetupTime = new Vector2(13f, 15f);
			BigWaveNum = new List<int> { 4, 7 };
			if (IsEasy)
			{
				LvNormalSunNum = 250;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 4, 10, 6, 8, 20 },
					new List<int> { 1, 1, 3, 4, 12, 8, 10, 16 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampDoor,
						ZombieType.Ghost,
						ZombieType.StarveZombie,
						ZombieType.SwampBucket
					},
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.StoolZombie,
						ZombieType.SwampGargantuar,
						ZombieType.SlimeZombie,
						ZombieType.StarveZombie
					}
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.StarveZombie
				};
			}
			else
			{
				LvNormalSunNum = 150;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 8, 12, 8, 14, 26 },
					new List<int> { 2, 2, 4, 8, 15, 8, 15, 26 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampDoor,
						ZombieType.Ghost,
						ZombieType.StarveZombie,
						ZombieType.SlimeZombie,
						ZombieType.SwampGargantuar
					},
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.StoolZombie,
						ZombieType.SwampGargantuar,
						ZombieType.Ghost,
						ZombieType.SlimeZombie,
						ZombieType.StarveZombie
					}
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.StarveZombie,
					ZombieType.StarveZombie
				};
			}
		}
	}
	private void LV20020()
	{
		if (IsEasy)
		{
			StartTime = 960;
		}
		else
		{
			StartTime = 1080;
		}
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontSwamp,
			MapType.BackSwamp
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 6, 0),
			new FutureWeather(WeatherType.Rain, 10, 280)
		};
		if (!OnlyInfo)
		{
			GiveMoneyBag(1500);
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			WaterZombieNum = 2;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			SetupTime = new Vector2(13f, 15f);
			BigWaveNum = new List<int> { 4, 7 };
			if (IsEasy)
			{
				LvNormalSunNum = 1050;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 3, 6, 8, 18, 14, 20, 25 },
					new List<int> { 2, 3, 4, 8, 16, 12, 20, 25 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampDoor,
						ZombieType.StoolZombie,
						ZombieType.StarveZombie,
						ZombieType.SlimeZombie,
						ZombieType.SwampBucket
					},
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.StoolZombie,
						ZombieType.Ghost,
						ZombieType.SwampDoor,
						ZombieType.SlimeZombie,
						ZombieType.StarveZombie,
						ZombieType.SwampGargantuar
					}
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.StarveZombie
				};
			}
			else
			{
				LvNormalSunNum = 650;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 4, 8, 12, 22, 18, 24, 36 },
					new List<int> { 2, 4, 6, 12, 25, 18, 25, 36 }
				};
				ZombieTypes = new List<List<ZombieType>>
				{
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.SwampDoor,
						ZombieType.StoolZombie,
						ZombieType.Ghost,
						ZombieType.StarveZombie,
						ZombieType.Crocodile,
						ZombieType.SlimeZombie,
						ZombieType.SwampGargantuar
					},
					new List<ZombieType>
					{
						ZombieType.SwampNormal,
						ZombieType.StoolZombie,
						ZombieType.Ghost,
						ZombieType.SlimeZombie,
						ZombieType.Crocodile,
						ZombieType.StarveZombie,
						ZombieType.SwampGargantuar
					}
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.StarveZombie,
					ZombieType.StarveZombie
				};
			}
		}
	}
	private void LV20021()
	{
		StartTime = 900;
		LoadMapTypes = new List<MapType> { MapType.BackSwamp };
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 3, 0),
			new FutureWeather(WeatherType.Thunder, 10, 335)
		};
		if (!OnlyInfo)
		{
			WaterZombieNum = 4;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(1500);
			if (IsEasy)
			{
				LvNormalSunNum = 400;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 6, 18, 12, 24, 12, 16, 24 }
				};
			}
			else
			{
				LvNormalSunNum = 300;
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 8, 8, 24, 18, 28, 14, 20, 30 }
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagBucketSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal
				};
			}
			SetupTime = new Vector2(10f, 12f);
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.StarveZombie,
					ZombieType.StoolZombie,
					ZombieType.Ghost,
					ZombieType.Crocodile,
					ZombieType.SwampGargantuar
				}
			};
			BigWaveNum = new List<int> { 4, 6, 9 };
		}
	}
	private void LV20022()
	{
		StartTime = 920;
		LoadMapTypes = new List<MapType> { MapType.FrontSwamp };
		if (!OnlyInfo)
		{
			WaterZombieNum = 4;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(1500);
			if (IsEasy)
			{
				Weights = new List<List<int>>
				{
					new List<int> { 1, 1, 4, 6, 8, 12, 20, 28 }
				};
			}
			else
			{
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 8, 12, 18, 20, 32 }
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagBucketSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal
				};
			}
			LvNormalSunNum = 300;
			SetupTime = new Vector2(10f, 12f);
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.StoolZombie,
					ZombieType.SlimeZombie,
					ZombieType.Crocodile,
					ZombieType.SwampGargantuarBlueEye
				}
			};
			BigWaveNum = new List<int> { 7 };
		}
	}
	private void LV20023()
	{
		StartTime = 940;
		LoadMapTypes = new List<MapType> { MapType.BackSwamp };
		if (!OnlyInfo)
		{
			WaterZombieNum = 4;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(1500);
			if (IsEasy)
			{
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 4, 6, 18, 12, 24, 12, 12, 26 }
				};
			}
			else
			{
				Weights = new List<List<int>>
				{
					new List<int> { 2, 2, 8, 8, 24, 18, 28, 14, 26, 35 }
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagBucketSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal
				};
			}
			LvNormalSunNum = 300;
			SetupTime = new Vector2(10f, 12f);
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampDoorAndStool,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.StoolZombie,
					ZombieType.StarveZombie,
					ZombieType.SlimeZombie,
					ZombieType.Ghost,
					ZombieType.SwampGargantuarBlueEye
				}
			};
			BigWaveNum = new List<int> { 4, 6, 9 };
		}
	}
	private void LV20024()
	{
		StartTime = 860;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontSwamp,
			MapType.BackSwamp
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 10, 0)
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			BootySprite = BootySprite.ZombieNote;
			ShowAwardText("你获得了一个新的道具!", "纸条", "规模更大的战斗即将来袭");
			WaterZombieNum = 4;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			SetupTime = new Vector2(13f, 15f);
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			BigWaveNum = new List<int> { 5, 8 };
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.Crocodile,
					ZombieType.Ghost,
					ZombieType.Crocodile,
					ZombieType.StarveZombie,
					ZombieType.SlimeZombie,
					ZombieType.SwampGargantuar,
					ZombieType.SwampGargantuarBlueEye
				},
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.StoolZombie,
					ZombieType.Ghost,
					ZombieType.Crocodile,
					ZombieType.StarveZombie,
					ZombieType.SlimeZombie,
					ZombieType.SwampGargantuar,
					ZombieType.SwampGargantuarBlueEye
				}
			};
			if (IsEasy)
			{
				LvNormalSunNum = 250;
				Weights = new List<List<int>>
				{
					new List<int> { 0, 1, 2, 4, 6, 18, 8, 12, 22 },
					new List<int> { 1, 1, 3, 4, 6, 16, 10, 14, 22 }
				};
			}
			else
			{
				LvNormalSunNum = 100;
				Weights = new List<List<int>>
				{
					new List<int> { 1, 2, 2, 4, 8, 20, 14, 26, 36 },
					new List<int> { 2, 2, 3, 4, 8, 18, 12, 18, 36 }
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagBucketSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal
				};
			}
		}
	}
	private void LV20025()
	{
		StartTime = 960;
		LoadMapTypes = new List<MapType>
		{
			MapType.FrontSwamp,
			MapType.BackSwamp
		};
		LoadWeathers = new List<FutureWeather>
		{
			new FutureWeather(WeatherType.Rain, 5, 0),
			new FutureWeather(WeatherType.Thunder, 10, 275)
		};
		if (!OnlyInfo)
		{
			dayBgm = BgmType.SwampDay;
			nightBgm = BgmType.SwampNight;
			GiveMoneyBag(1500);
			WaterZombieNum = 4;
			WaterZombie = new List<ZombieType>
			{
				ZombieType.SwampNormal,
				ZombieType.SwampBucket,
				ZombieType.StoolZombie
			};
			SetupTime = new Vector2(13f, 15f);
			BigWaveFixedZombie = new List<ZombieType>
			{
				ZombieType.FlagSwampZombie,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal,
				ZombieType.SwampNormal
			};
			BigWaveNum = new List<int> { 5, 8, 11 };
			ZombieTypes = new List<List<ZombieType>>
			{
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.SwampDoorAndStool,
					ZombieType.Crocodile,
					ZombieType.SwampDoor,
					ZombieType.Ghost,
					ZombieType.StarveZombie,
					ZombieType.SlimeZombie,
					ZombieType.SwampGargantuar,
					ZombieType.SwampGargantuarBlueEye
				},
				new List<ZombieType>
				{
					ZombieType.SwampNormal,
					ZombieType.SwampBucket,
					ZombieType.SwampDoor,
					ZombieType.SwampDoorAndBucket,
					ZombieType.StoolZombie,
					ZombieType.Ghost,
					ZombieType.StarveZombie,
					ZombieType.SlimeZombie,
					ZombieType.Crocodile,
					ZombieType.SwampGargantuar,
					ZombieType.SwampGargantuarBlueEye
				}
			};
			if (IsEasy)
			{
				LvNormalSunNum = 700;
				Weights = new List<List<int>>
				{
					new List<int>
					{
						0, 1, 2, 4, 6, 12, 8, 16, 20, 16,
						18, 34
					},
					new List<int>
					{
						1, 1, 3, 4, 6, 12, 8, 12, 18, 16,
						24, 32
					}
				};
			}
			else
			{
				LvNormalSunNum = 500;
				Weights = new List<List<int>>
				{
					new List<int>
					{
						2, 2, 4, 4, 12, 20, 14, 18, 24, 26,
						24, 40
					},
					new List<int>
					{
						1, 2, 3, 4, 10, 18, 14, 16, 26, 26,
						34, 48
					}
				};
				BigWaveFixedZombie = new List<ZombieType>
				{
					ZombieType.FlagBucketSwampZombie,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal,
					ZombieType.SwampNormal
				};
			}
		}
	}
}
