using System.Collections.Generic;
using SaveClass;
using SocketSave;
using UnityEngine;
using UnityEngine.Events;

public partial class LV
{
	private void LV12001()
	{
		CardNum = 0;
		LvNormalSunNum = 0;
		LvName = "破罐者";
		StartTime = 0;
		CurrLVType = LVType.VaseBreaker;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (!OnlyInfo)
		{
			GiveTrophy();
			PlantVaseNum = 2;
			ZombieVaseNum = 2;
			VaseBreakerVase = new List<List<List<VaseType>>>
			{
				new List<List<VaseType>>
				{
					new List<VaseType>
					{
						new VaseType(4, ZombieType.BucketZombie),
						new VaseType(5, PlantType.RepeaterReverse),
						new VaseType(6, PlantType.WallNut),
						new VaseType(7, PlantType.Squash)
					},
					new List<VaseType>
					{
						new VaseType(4, ZombieType.JackboxZombie),
						new VaseType(5, ZombieType.Gargantuar),
						new VaseType(6, PlantType.RepeaterReverse),
						new VaseType(7, ZombieType.BucketZombie)
					},
					new List<VaseType>
					{
						new VaseType(4, ZombieType.Gargantuar),
						new VaseType(5, PlantType.SnowPea),
						new VaseType(6, PlantType.Squash),
						new VaseType(7, PlantType.RepeaterReverse)
					},
					new List<VaseType>
					{
						new VaseType(4, ZombieType.NormalZombie),
						new VaseType(5, PlantType.RepeaterReverse),
						new VaseType(6, ZombieType.Polevaulter),
						new VaseType(7, PlantType.ThreePeater)
					},
					new List<VaseType>
					{
						new VaseType(4, ZombieType.JackboxZombie),
						new VaseType(5, PlantType.RepeaterReverse),
						new VaseType(6, PlantType.SnowPea),
						new VaseType(7, PlantType.Squash)
					}
				}
			};
		}
	}
	private void LV12002()
	{
		CardNum = 0;
		LvNormalSunNum = 150;
		LvName = "我是僵尸";
		StartTime = 0;
		CurrLVType = LVType.IZombie;
		CurrSeedBankType = SeedBankType.MoonBank;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (!OnlyInfo)
		{
			GiveTrophy();
			FixedCard = new List<CardType>
			{
				new CardType(ZombieType.NormalZombie),
				new CardType(ZombieType.BucketZombie),
				new CardType(ZombieType.FootballZombie)
			};
			StartPlants = new List<List<List<PlantType>>>
			{
				new List<List<PlantType>>
				{
					new List<PlantType>
					{
						PlantType.Squash,
						PlantType.SnowPea,
						PlantType.PeaShooter,
						PlantType.PeaShooter
					},
					new List<PlantType>
					{
						PlantType.PeaShooter,
						PlantType.SunFlower,
						PlantType.SunFlower,
						PlantType.SunFlower
					},
					new List<PlantType>
					{
						PlantType.SunFlower,
						PlantType.SunFlower,
						PlantType.PeaShooter,
						PlantType.SunFlower
					},
					new List<PlantType>
					{
						PlantType.GatlingPea,
						PlantType.PeaShooter,
						PlantType.SnowPea,
						PlantType.SunFlower
					},
					new List<PlantType>
					{
						PlantType.SunFlower,
						PlantType.Squash,
						PlantType.SunFlower,
						PlantType.Squash
					}
				}
			};
		}
	}
	private void LV12003()
	{
		CardNum = 0;
		LvNormalSunNum = 0;
		LvName = "连锁反应";
		StartTime = 0;
		CurrLVType = LVType.VaseBreaker;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (!OnlyInfo)
		{
			GiveTrophy();
			PlantVaseNum = 2;
			ZombieVaseNum = 2;
			VaseBreakerVase = new List<List<List<VaseType>>>
			{
				new List<List<VaseType>>
				{
					new List<VaseType>
					{
						new VaseType(2, ZombieType.PogoZombie),
						new VaseType(3, PlantType.PuffShroom),
						new VaseType(4, PlantType.RepeaterReverse),
						new VaseType(5, ZombieType.JackboxZombie),
						new VaseType(6, PlantType.Tallnut),
						new VaseType(7, PlantType.RepeaterReverse),
						new VaseType(8, PlantType.PuffShroom)
					},
					new List<VaseType>
					{
						new VaseType(2, PlantType.PuffShroom),
						new VaseType(3, ZombieType.NormalZombie),
						new VaseType(4, PlantType.Tallnut),
						new VaseType(5, PlantType.PuffShroom),
						new VaseType(6, PlantType.Squash),
						new VaseType(7, PlantType.RepeaterReverse),
						new VaseType(8, ZombieType.PogoZombie)
					},
					new List<VaseType>
					{
						new VaseType(2, ZombieType.JackboxZombie),
						new VaseType(3, ZombieType.JackboxZombie),
						new VaseType(4, PlantType.Squash),
						new VaseType(5, ZombieType.PogoZombie),
						new VaseType(6, PlantType.Squash),
						new VaseType(7, ZombieType.JackboxZombie),
						new VaseType(8, PlantType.PuffShroom)
					},
					new List<VaseType>
					{
						new VaseType(2, PlantType.PuffShroom),
						new VaseType(3, PlantType.PuffShroom),
						new VaseType(4, PlantType.Squash),
						new VaseType(5, ZombieType.NormalZombie),
						new VaseType(6, ZombieType.NormalZombie),
						new VaseType(7, ZombieType.JackboxZombie),
						new VaseType(8, ZombieType.PogoZombie)
					},
					new List<VaseType>
					{
						new VaseType(2, PlantType.Tallnut),
						new VaseType(3, PlantType.Squash),
						new VaseType(4, ZombieType.JackboxZombie),
						new VaseType(5, ZombieType.NormalZombie),
						new VaseType(6, ZombieType.JackboxZombie),
						new VaseType(7, PlantType.RepeaterReverse),
						new VaseType(8, ZombieType.JackboxZombie)
					}
				}
			};
		}
	}
	private void LV12004()
	{
		CardNum = 0;
		LvNormalSunNum = 150;
		LvName = "力拔山河";
		StartTime = 0;
		CurrLVType = LVType.IZombie;
		CurrSeedBankType = SeedBankType.MoonBank;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (!OnlyInfo)
		{
			GiveTrophy();
			FixedCard = new List<CardType>
			{
				new CardType(ZombieType.NormalZombie),
				new CardType(ZombieType.Polevaulter),
				new CardType(ZombieType.BucketZombie),
				new CardType(ZombieType.Gargantuar)
			};
			StartPlants = new List<List<List<PlantType>>>
			{
				new List<List<PlantType>>
				{
					new List<PlantType>
					{
						PlantType.Squash,
						PlantType.Spike,
						PlantType.Torchwood,
						PlantType.SunFlower,
						PlantType.Spike
					},
					new List<PlantType>
					{
						PlantType.SunFlower,
						PlantType.SunFlower,
						PlantType.Spike,
						PlantType.SunFlower,
						PlantType.Garlic
					},
					new List<PlantType>
					{
						PlantType.PeaShooter,
						PlantType.PeaShooter,
						PlantType.PeaShooter,
						PlantType.SnowPea,
						PlantType.PeaShooter
					},
					new List<PlantType>
					{
						PlantType.SunFlower,
						PlantType.Cornpult,
						PlantType.SunFlower,
						PlantType.SunFlower,
						PlantType.Garlic
					},
					new List<PlantType>
					{
						PlantType.PeaShooter,
						PlantType.SunFlower,
						PlantType.Cornpult,
						PlantType.Torchwood,
						PlantType.Squash
					}
				}
			};
		}
	}
	private void LV12005()
	{
		CardNum = 0;
		LvNormalSunNum = 0;
		LvName = "破坏之王";
		StartTime = 0;
		CurrLVType = LVType.VaseBreaker;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (!OnlyInfo)
		{
			GiveTrophy();
			PlantVaseNum = 2;
			ZombieVaseNum = 2;
			VaseBreakerVase = new List<List<List<VaseType>>>
			{
				new List<List<VaseType>>
				{
					new List<VaseType>
					{
						new VaseType(2, PlantType.RepeaterReverse),
						new VaseType(3, ZombieType.NormalZombie),
						new VaseType(4, PlantType.RepeaterReverse),
						new VaseType(5, PlantType.ThreePeater),
						new VaseType(6, PlantType.RepeaterReverse),
						new VaseType(7, ZombieType.BucketZombie),
						new VaseType(8, PlantType.RepeaterReverse)
					},
					new List<VaseType>
					{
						new VaseType(2, ZombieType.Gargantuar),
						new VaseType(3, PlantType.SnowPea),
						new VaseType(4, PlantType.RepeaterReverse),
						new VaseType(5, ZombieType.NormalZombie),
						new VaseType(6, ZombieType.NormalZombie),
						new VaseType(7, PlantType.ThreePeater),
						new VaseType(8, ZombieType.BucketZombie)
					},
					new List<VaseType>
					{
						new VaseType(2, PlantType.Squash),
						new VaseType(3, PlantType.Squash),
						new VaseType(4, ZombieType.NormalZombie),
						new VaseType(5, PlantType.SnowPea),
						new VaseType(6, PlantType.PotatoMine),
						new VaseType(7, PlantType.Plantern),
						new VaseType(8, PlantType.Squash)
					},
					new List<VaseType>
					{
						new VaseType(2, PlantType.RepeaterReverse),
						new VaseType(3, PlantType.PeaShooter),
						new VaseType(4, PlantType.Squash),
						new VaseType(5, ZombieType.BucketZombie),
						new VaseType(6, ZombieType.NormalZombie),
						new VaseType(7, ZombieType.Gargantuar),
						new VaseType(8, ZombieType.NormalZombie)
					},
					new List<VaseType>
					{
						new VaseType(2, ZombieType.NormalZombie),
						new VaseType(3, PlantType.WallNut),
						new VaseType(4, ZombieType.JackboxZombie),
						new VaseType(5, ZombieType.BucketZombie),
						new VaseType(6, ZombieType.NormalZombie),
						new VaseType(7, ZombieType.BucketZombie),
						new VaseType(8, PlantType.Squash)
					}
				}
			};
		}
	}
	private void LV12006()
	{
		CardNum = 0;
		LvNormalSunNum = 150;
		LvName = "地雷区";
		StartTime = 0;
		CurrLVType = LVType.IZombie;
		CurrSeedBankType = SeedBankType.MoonBank;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (!OnlyInfo)
		{
			GiveTrophy();
			FixedCard = new List<CardType>
			{
				new CardType(ZombieType.NormalZombie),
				new CardType(ZombieType.Polevaulter)
			};
			StartPlants = new List<List<List<PlantType>>>
			{
				new List<List<PlantType>>
				{
					new List<PlantType>
					{
						PlantType.SunFlower,
						PlantType.SunFlower,
						PlantType.PotatoMine,
						PlantType.SunFlower,
						PlantType.Chomper
					},
					new List<PlantType>
					{
						PlantType.SunFlower,
						PlantType.Chomper,
						PlantType.PotatoMine,
						PlantType.SunFlower,
						PlantType.PotatoMine
					},
					new List<PlantType>
					{
						PlantType.SunFlower,
						PlantType.Chomper,
						PlantType.Chomper,
						PlantType.PotatoMine,
						PlantType.SunFlower
					},
					new List<PlantType>
					{
						PlantType.PotatoMine,
						PlantType.Chomper,
						PlantType.PotatoMine,
						PlantType.PotatoMine,
						PlantType.PotatoMine
					},
					new List<PlantType>
					{
						PlantType.Chomper,
						PlantType.Chomper,
						PlantType.Chomper,
						PlantType.PotatoMine,
						PlantType.SunFlower
					}
				}
			};
		}
	}
	private void LV12007()
	{
		CardNum = 0;
		LvNormalSunNum = 0;
		LvName = "水族罐";
		StartTime = 0;
		CurrLVType = LVType.VaseBreaker;
		LoadMapTypes = new List<MapType> { MapType.BackYard };
		if (!OnlyInfo)
		{
			GiveTrophy();
			PlantVaseNum = 2;
			ZombieVaseNum = 2;
			VaseBreakerVase = new List<List<List<VaseType>>>
			{
				new List<List<VaseType>>
				{
					new List<VaseType>
					{
						new VaseType(4, PlantType.Jalapeno),
						new VaseType(5, ZombieType.JackboxZombie),
						new VaseType(6, PlantType.Tallnut),
						new VaseType(7, PlantType.RepeaterReverse),
						new VaseType(8, PlantType.Lilypad)
					},
					new List<VaseType>
					{
						new VaseType(4, PlantType.Tallnut),
						new VaseType(5, PlantType.Lilypad),
						new VaseType(6, PlantType.Squash),
						new VaseType(7, PlantType.RepeaterReverse),
						new VaseType(8, ZombieType.Polevaulter)
					},
					new List<VaseType>
					{
						new VaseType(4, PlantType.Lilypad),
						new VaseType(5, ZombieType.Polevaulter),
						new VaseType(6, PlantType.Squash),
						new VaseType(7, ZombieType.Gargantuar),
						new VaseType(8, PlantType.RepeaterReverse)
					},
					new List<VaseType>
					{
						new VaseType(4, PlantType.Squash),
						new VaseType(5, ZombieType.NormalZombie),
						new VaseType(6, ZombieType.NormalZombie),
						new VaseType(7, ZombieType.JackboxZombie),
						new VaseType(8, ZombieType.Polevaulter)
					},
					new List<VaseType>
					{
						new VaseType(4, ZombieType.JackboxZombie),
						new VaseType(5, ZombieType.BucketZombie),
						new VaseType(6, PlantType.Lilypad),
						new VaseType(7, PlantType.RepeaterReverse),
						new VaseType(8, ZombieType.JacksonZombie)
					},
					new List<VaseType>
					{
						new VaseType(4, ZombieType.NormalZombie),
						new VaseType(5, ZombieType.BucketZombie),
						new VaseType(6, ZombieType.JackboxZombie),
						new VaseType(7, PlantType.RepeaterReverse),
						new VaseType(8, PlantType.Lilypad)
					}
				}
			};
		}
	}
	private void LV12008()
	{
		CardNum = 0;
		LvNormalSunNum = 150;
		LvName = "飞檐走壁";
		StartTime = 0;
		CurrLVType = LVType.IZombie;
		CurrSeedBankType = SeedBankType.MoonBank;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (!OnlyInfo)
		{
			GiveTrophy();
			FixedCard = new List<CardType>
			{
				new CardType(ZombieType.NormalZombie),
				new CardType(ZombieType.ConeZombie),
				new CardType(ZombieType.BucketZombie),
				new CardType(ZombieType.BungiZombie),
				new CardType(ZombieType.DiggerZombie),
				new CardType(ZombieType.LadderZombie)
			};
			StartPlants = new List<List<List<PlantType>>>
			{
				new List<List<PlantType>>
				{
					new List<PlantType>
					{
						PlantType.SunFlower,
						PlantType.SunFlower,
						PlantType.Squash,
						PlantType.Squash,
						PlantType.PeaShooter
					},
					new List<PlantType>
					{
						PlantType.PotatoMine,
						PlantType.PeaShooter,
						PlantType.WallNut,
						PlantType.PeaShooter,
						PlantType.WallNut
					},
					new List<PlantType>
					{
						PlantType.PeaShooter,
						PlantType.SunFlower,
						PlantType.PotatoMine,
						PlantType.Magnetshroom,
						PlantType.SunFlower
					},
					new List<PlantType>
					{
						PlantType.SunFlower,
						PlantType.Magnetshroom,
						PlantType.WallNut,
						PlantType.PeaShooter,
						PlantType.PeaShooter
					},
					new List<PlantType>
					{
						PlantType.SunFlower,
						PlantType.SunFlower,
						PlantType.SunFlower,
						PlantType.PeaShooter,
						PlantType.PeaShooter
					}
				}
			};
		}
	}
	private void LV12009()
	{
		CardNum = 0;
		LvNormalSunNum = 0;
		LvName = "屋顶罐";
		StartTime = 0;
		CurrLVType = LVType.VaseBreaker;
		LoadMapTypes = new List<MapType> { MapType.Roof };
		if (!OnlyInfo)
		{
			GiveTrophy();
			PlantVaseNum = 2;
			ZombieVaseNum = 2;
			VaseBreakerVase = new List<List<List<VaseType>>>
			{
				new List<List<VaseType>>
				{
					new List<VaseType>
					{
						new VaseType(4, ZombieType.BucketZombie),
						new VaseType(5, PlantType.Cabbagepult),
						new VaseType(6, PlantType.WallNut),
						new VaseType(7, PlantType.Squash),
						new VaseType(8, PlantType.Squash)
					},
					new List<VaseType>
					{
						new VaseType(4, ZombieType.NormalZombie),
						new VaseType(5, ZombieType.Gargantuar),
						new VaseType(6, ZombieType.CatapultZombie),
						new VaseType(7, ZombieType.BucketZombie),
						new VaseType(8, PlantType.Pot)
					},
					new List<VaseType>
					{
						new VaseType(4, ZombieType.Gargantuar),
						new VaseType(5, PlantType.Cornpult),
						new VaseType(6, PlantType.Squash),
						new VaseType(7, PlantType.Pot),
						new VaseType(8, PlantType.Pot)
					},
					new List<VaseType>
					{
						new VaseType(4, ZombieType.NormalZombie),
						new VaseType(5, PlantType.Cabbagepult),
						new VaseType(6, ZombieType.Polevaulter),
						new VaseType(7, PlantType.Jalapeno),
						new VaseType(8, PlantType.Pot)
					},
					new List<VaseType>
					{
						new VaseType(4, PlantType.Melonpult),
						new VaseType(5, PlantType.Melonpult),
						new VaseType(6, PlantType.WallNut),
						new VaseType(7, PlantType.Squash),
						new VaseType(8, PlantType.Melonpult)
					}
				}
			};
		}
	}
	private void LV12010()
	{
		CardNum = 0;
		LvNormalSunNum = 150;
		LvName = "大混战";
		StartTime = 0;
		CurrLVType = LVType.IZombie;
		CurrSeedBankType = SeedBankType.MoonBank;
		LoadMapTypes = new List<MapType> { MapType.FrontYard };
		if (!OnlyInfo)
		{
			GiveTrophy();
			FixedCard = new List<CardType>
			{
				new CardType(ZombieType.NormalZombie),
				new CardType(ZombieType.ConeZombie),
				new CardType(ZombieType.Polevaulter),
				new CardType(ZombieType.BucketZombie),
				new CardType(ZombieType.BungiZombie),
				new CardType(ZombieType.DiggerZombie),
				new CardType(ZombieType.LadderZombie),
				new CardType(ZombieType.FootballZombie)
			};
			StartPlants = new List<List<List<PlantType>>>
			{
				new List<List<PlantType>>
				{
					new List<PlantType>
					{
						PlantType.PotatoMine,
						PlantType.SunFlower,
						PlantType.PotatoMine,
						PlantType.SunFlower,
						PlantType.PotatoMine,
						PlantType.PotatoMine
					},
					new List<PlantType>
					{
						PlantType.ThreePeater,
						PlantType.SunFlower,
						PlantType.SunFlower,
						PlantType.SnowPea,
						PlantType.SplitPea,
						PlantType.Tallnut
					},
					new List<PlantType>
					{
						PlantType.Chomper,
						PlantType.Chomper,
						PlantType.SunFlower,
						PlantType.Squash,
						PlantType.Chomper,
						PlantType.SunFlower
					},
					new List<PlantType>
					{
						PlantType.SunFlower,
						PlantType.PeaShooter,
						PlantType.PeaShooter,
						PlantType.PeaShooter,
						PlantType.SunFlower,
						PlantType.Torchwood
					},
					new List<PlantType>
					{
						PlantType.Magnetshroom,
						PlantType.SplitPea,
						PlantType.SunFlower,
						PlantType.Starfruit,
						PlantType.FumeShroom,
						PlantType.ScaredyShroom
					}
				}
			};
		}
	}
}
