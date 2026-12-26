using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Zombie type weights, display names and eligibility rules used by gameplay and UI.</summary>
public static class ZombieCatalog
{
	public static List<ZombieType> CreateRottenPool()
	{
		List<ZombieType> types = new List<ZombieType>((ZombieType[])Enum.GetValues(typeof(ZombieType)));
		types.Remove(ZombieType.Nope);
		types.Remove(ZombieType.PvPTarget);
		types.Remove(ZombieType.IZombieBrain);
		types.Remove(ZombieType.SwampGargantuarBlueEyeNoCro);
		types.Remove(ZombieType.SwampGargantuarNoCro);
		types.Remove(ZombieType.GargantuarHelmetRedeye);
		types.Remove(ZombieType.TubeBucketZombie);
		types.Remove(ZombieType.TubeConeZombie);
		types.Remove(ZombieType.TubeDoorZombie);
		types.Remove(ZombieType.BobsledZombieHelmetSled);
		types.Remove(ZombieType.BobsledZombieSled);
		types.Remove(ZombieType.BungiZombie);
		types.Remove(ZombieType.FlagBucketSwampZombie);
		return types;
	}

	public static bool IsGargantuar(ZombieType type)
	{
		switch (type)
		{
			case ZombieType.GargantuarInjured:
			case ZombieType.Gargantuar:
			case ZombieType.GargantuarHelmet:
			case ZombieType.GargantuarRedeye:
			case ZombieType.GargantuarHelmetRedeye:
			case ZombieType.SwampGargantuarBlueEye:
			case ZombieType.SwampGargantuar:
			case ZombieType.SwampGargantuarNoCro:
			case ZombieType.SwampGargantuarBlueEyeNoCro:
				return true;
			default:
				return false;
		}
	}

	public static int GetWeight(ZombieType type)
	{
		return type switch
		{
			ZombieType.NormalZombie => 1,
			ZombieType.ConeZombie => 2,
			ZombieType.BucketZombie => 4,
			ZombieType.DoorZombie => 4,
			ZombieType.DoorAndCone => 5,
			ZombieType.DoorAndBucket => 6,
			ZombieType.Polevaulter => 2,
			ZombieType.PaperZombie => 2,
			ZombieType.JacksonZombie => 5,
			ZombieType.DancerZombie => 1,
			ZombieType.FootballZombie => 5,
			ZombieType.BlackFootball => 6,
			ZombieType.Zomboni => 5,
			ZombieType.JackboxZombie => 4,
			ZombieType.BalloonZombie => 3,
			ZombieType.DiggerZombie => 3,
			ZombieType.PogoZombie => 4,
			ZombieType.BungiZombie => 4,
			ZombieType.HeavyBungiZombie => 6,
			ZombieType.CatapultZombie => 5,
			ZombieType.RockCatapultZombie => 7,
			ZombieType.RoadrollerZombie => 10,
			ZombieType.Gargantuar => 9,
			ZombieType.GargantuarHelmet => 14,
			ZombieType.GargantuarRedeye => 12,
			ZombieType.GargantuarHelmetRedeye => 19,
			ZombieType.GargantuarInjured => 5,
			ZombieType.ImpZpmbie => 1,
			ZombieType.LadderZombie => 4,
			ZombieType.Yeti => 4,
			ZombieType.DolphinriderZombie => 3,
			ZombieType.SnorkleZombie => 2,
			ZombieType.SnorkleZombieHelmet => 5,
			ZombieType.BobsledZombie => 1,
			ZombieType.BobsledZombieHelmet => 4,
			ZombieType.BobsledZombieSled => 7,
			ZombieType.BobsledZombieHelmetSled => 12,
			ZombieType.DiscoZombie => 3,
			ZombieType.BackupZombie => 1,
			ZombieType.TubeZombie => 2,
			ZombieType.TubeConeZombie => 3,
			ZombieType.TubeBucketZombie => 5,
			ZombieType.TubeDoorZombie => 5,
			ZombieType.TubeDoorConeZombie => 6,
			ZombieType.TubeDoorBucketZombie => 7,
			ZombieType.SwampNormal => 1,
			ZombieType.StoolZombie => 2,
			ZombieType.SwampBucket => 4,
			ZombieType.SwampDoor => 3,
			ZombieType.SwampDoorAndStool => 4,
			ZombieType.SwampDoorAndBucket => 5,
			ZombieType.Ghost => 3,
			ZombieType.Crocodile => 4,
			ZombieType.StarveZombie => 5,
			ZombieType.SlimeZombie => 4,
			ZombieType.SwampGargantuar => 10,
			ZombieType.SwampGargantuarNoCro => 7,
			ZombieType.SwampGargantuarBlueEye => 15,
			ZombieType.SwampGargantuarBlueEyeNoCro => 12,
			ZombieType.PeaShooterZombie => 1,
			ZombieType.SnowpeaShooterZombie => 1,
			ZombieType.RepeaterZombie => 1,
			ZombieType.GatlingZombie => 3,
			ZombieType.TorchwoodZombie => 1,
			ZombieType.WallNutZombie => 3,
			ZombieType.TallNutZombie => 6,
			ZombieType.HyponShroomZombie => 1,
			ZombieType.IceShroomZombie => 3,
			ZombieType.DoomShroomZombie => 3,
			ZombieType.JalapenoZombie => 3,
			ZombieType.SquashZombie => 3,
			ZombieType.SnowRepeaterZombie => 4,
			ZombieType.FumeShroomZombie => 1,
			ZombieType.GloomShroomZombie => 3,
			ZombieType.StarfruitZombie => 1,
			ZombieType.SunflowerZombie => 1,
			ZombieType.BloverZombie => 3,
			ZombieType.UmbrellaZombie => 1,
			ZombieType.CabbagepultZombie => 2,
			ZombieType.CornpultZombie => 2,
			ZombieType.MelonpultZombie => 3,
			ZombieType.WinterMelonZombie => 3,
			_ => 1,
		};
	}
	public static string GetName(ZombieType zombieType)
	{
		string result = "???";
		switch (zombieType)
		{
		case ZombieType.NormalZombie:
			result = "普通僵尸";
			break;
		case ZombieType.ConeZombie:
			result = "路障僵尸";
			break;
		case ZombieType.BucketZombie:
			result = "铁桶僵尸";
			break;
		case ZombieType.DoorZombie:
			result = "铁门僵尸";
			break;
		case ZombieType.DoorAndCone:
			result = "铁门路障僵尸";
			break;
		case ZombieType.DoorAndBucket:
			result = "铁门铁桶僵尸";
			break;
		case ZombieType.Polevaulter:
			result = "撑杆僵尸";
			break;
		case ZombieType.PaperZombie:
			result = "读报僵尸";
			break;
		case ZombieType.FootballZombie:
			result = "橄榄球僵尸";
			break;
		case ZombieType.BlackFootball:
			result = "黑橄榄球僵尸";
			break;
		case ZombieType.Zomboni:
			result = "冰车僵尸";
			break;
		case ZombieType.JackboxZombie:
			result = "小丑僵尸";
			break;
		case ZombieType.BalloonZombie:
			result = "气球僵尸";
			break;
		case ZombieType.DiggerZombie:
			result = "矿工僵尸";
			break;
		case ZombieType.PogoZombie:
			result = "跳跳僵尸";
			break;
		case ZombieType.BungiZombie:
			result = "蹦极僵尸";
			break;
		case ZombieType.CatapultZombie:
			result = "投篮车僵尸";
			break;
		case ZombieType.Gargantuar:
			result = "巨人僵尸";
			break;
		case ZombieType.GargantuarHelmet:
			result = "头盔巨人僵尸";
			break;
		case ZombieType.GargantuarRedeye:
			result = "红眼巨人僵尸";
			break;
		case ZombieType.GargantuarHelmetRedeye:
			result = "头盔红眼巨人僵尸";
			break;
		case ZombieType.GargantuarInjured:
			result = "战损巨人僵尸";
			break;
		case ZombieType.ImpZpmbie:
			result = "小鬼僵尸";
			break;
		case ZombieType.LadderZombie:
			result = "梯子僵尸";
			break;
		case ZombieType.Yeti:
			result = "雪人僵尸";
			break;
		case ZombieType.SwampNormal:
			result = "沼泽普通僵尸";
			break;
		case ZombieType.StoolZombie:
			result = "凳子僵尸";
			break;
		case ZombieType.SwampBucket:
			result = "沼泽铁桶僵尸";
			break;
		case ZombieType.SwampDoor:
			result = "木门僵尸";
			break;
		case ZombieType.SwampDoorAndStool:
			result = "木门凳子僵尸";
			break;
		case ZombieType.SwampDoorAndBucket:
			result = "木门铁桶僵尸";
			break;
		case ZombieType.Ghost:
			result = "幽灵僵尸";
			break;
		case ZombieType.PvPTarget:
			result = "对战标靶";
			break;
		case ZombieType.FlagZombie:
			result = "旗帜僵尸";
			break;
		case ZombieType.FlagConeZombie:
			result = "旗帜路障僵尸";
			break;
		case ZombieType.FlagBucketZombie:
			result = "旗帜铁桶僵尸";
			break;
		case ZombieType.FlagSwampZombie:
			result = "沼泽旗帜僵尸";
			break;
		case ZombieType.FlagStoolZombie:
			result = "旗帜木凳僵尸";
			break;
		case ZombieType.FlagBucketSwampZombie:
			result = "旗帜铁桶僵尸";
			break;
		case ZombieType.Crocodile:
			result = "僵尸鳄鱼";
			break;
		case ZombieType.SwampGargantuar:
			result = "沼泽巨人僵尸";
			break;
		case ZombieType.SwampGargantuarNoCro:
			result = "沼泽巨人僵尸";
			break;
		case ZombieType.SwampGargantuarBlueEye:
			result = "蓝眼沼泽巨人僵尸";
			break;
		case ZombieType.SwampGargantuarBlueEyeNoCro:
			result = "蓝眼沼泽巨人僵尸";
			break;
		case ZombieType.JacksonZombie:
			result = "舞王僵尸";
			break;
		case ZombieType.DancerZombie:
			result = "伴舞僵尸";
			break;
		case ZombieType.DiscoZombie:
			result = "迪斯科僵尸";
			break;
		case ZombieType.BackupZombie:
			result = "舞伴僵尸";
			break;
		case ZombieType.SnorkleZombie:
			result = "潜水僵尸";
			break;
		case ZombieType.SnorkleZombieHelmet:
			result = "头盔潜水僵尸";
			break;
		case ZombieType.DolphinriderZombie:
			result = "海豚僵尸";
			break;
		case ZombieType.IZombieBrain:
			result = "我是僵尸大脑";
			break;
		case ZombieType.BobsledZombie:
			result = "雪橇车僵尸";
			break;
		case ZombieType.BobsledZombieHelmet:
			result = "头盔雪橇车僵尸";
			break;
		case ZombieType.BobsledZombieSled:
			result = "雪橇车僵尸";
			break;
		case ZombieType.BobsledZombieHelmetSled:
			result = "头盔雪橇车僵尸";
			break;
		case ZombieType.TubeZombie:
			result = "鸭子泳圈僵尸";
			break;
		case ZombieType.TubeConeZombie:
			result = "泳圈路障僵尸";
			break;
		case ZombieType.TubeBucketZombie:
			result = "泳圈铁桶僵尸";
			break;
		case ZombieType.TubeDoorZombie:
			result = "泳圈铁门僵尸";
			break;
		case ZombieType.TubeDoorConeZombie:
			result = "泳圈铁门路障僵尸";
			break;
		case ZombieType.TubeDoorBucketZombie:
			result = "泳圈铁门铁桶僵尸";
			break;
		case ZombieType.PeaShooterZombie:
			result = "豌豆射手僵尸";
			break;
		case ZombieType.SnowpeaShooterZombie:
			result = "寒冰射手僵尸";
			break;
		case ZombieType.RepeaterZombie:
			result = "双发射手僵尸";
			break;
		case ZombieType.GatlingZombie:
			result = "机枪射手僵尸";
			break;
		case ZombieType.TorchwoodZombie:
			result = "火炬树桩僵尸";
			break;
		case ZombieType.WallNutZombie:
			result = "坚果墙僵尸";
			break;
		case ZombieType.TallNutZombie:
			result = "高坚果僵尸";
			break;
		case ZombieType.HyponShroomZombie:
			result = "魅惑菇僵尸";
			break;
		case ZombieType.IceShroomZombie:
			result = "寒冰菇僵尸";
			break;
		case ZombieType.DoomShroomZombie:
			result = "毁灭菇僵尸";
			break;
		case ZombieType.JalapenoZombie:
			result = "火爆辣椒僵尸";
			break;
		case ZombieType.SquashZombie:
			result = "窝瓜僵尸";
			break;
		case ZombieType.SnowRepeaterZombie:
			result = "极冻射手僵尸";
			break;
		case ZombieType.FumeShroomZombie:
			result = "大喷菇僵尸";
			break;
		case ZombieType.GloomShroomZombie:
			result = "忧郁菇僵尸";
			break;
		case ZombieType.StarfruitZombie:
			result = "杨桃僵尸";
			break;
		case ZombieType.SunflowerZombie:
			result = "向日葵僵尸";
			break;
		case ZombieType.BloverZombie:
			result = "三叶草僵尸";
			break;
		case ZombieType.UmbrellaZombie:
			result = "保护伞僵尸";
			break;
		case ZombieType.CabbagepultZombie:
			result = "卷心菜投手僵尸";
			break;
		case ZombieType.CornpultZombie:
			result = "玉米投手僵尸";
			break;
		case ZombieType.MelonpultZombie:
			result = "西瓜投手僵尸";
			break;
		case ZombieType.WinterMelonZombie:
			result = "冰瓜投手僵尸";
			break;
		case ZombieType.RoadrollerZombie:
			result = "压路机僵尸";
			break;
		case ZombieType.StarveZombie:
			result = "饿殍僵尸";
			break;
		case ZombieType.RockCatapultZombie:
			result = "投石车僵尸";
			break;
		case ZombieType.HeavyBungiZombie:
			result = "重型蹦极僵尸";
			break;
		case ZombieType.SlimeZombie:
			result = "史莱姆僵尸";
			break;
		}
		return result;
	}
	public static Type GetComponentType(ZombieType type)
	{
		return type switch
		{
			ZombieType.PvPTarget => typeof(ZombieBase),
			ZombieType.IZombieBrain => typeof(ZombieBase),
			ZombieType.NormalZombie => typeof(Zombie),
			ZombieType.FlagZombie => typeof(Zombie),
            ZombieType.FlagConeZombie => typeof(Zombie),
			ZombieType.FlagBucketZombie => typeof(Zombie),
			ZombieType.TubeZombie => typeof(Zombie),
			ZombieType.TubeConeZombie => typeof(Zombie),
			ZombieType.TubeBucketZombie => typeof(Zombie),
			ZombieType.TubeDoorZombie => typeof(Zombie),
			ZombieType.TubeDoorConeZombie => typeof(Zombie),
			ZombieType.TubeDoorBucketZombie => typeof(Zombie),
			ZombieType.BobsledZombie => typeof(BobsledZombie),
			ZombieType.BobsledZombieHelmet => typeof(BobsledZombie),
			ZombieType.BobsledZombieSled => typeof(BobsledZombie),
			ZombieType.BobsledZombieHelmetSled => typeof(BobsledZombie),
			ZombieType.ImpZpmbie => typeof(ImpZombie),
			ZombieType.ConeZombie => typeof(Zombie),
			ZombieType.Polevaulter => typeof(Polevaulter),
			ZombieType.PaperZombie => typeof(PaperZombie),
			ZombieType.DiggerZombie => typeof(DiggerZombie),
			ZombieType.BalloonZombie => typeof(BalloonZombie),
			ZombieType.JacksonZombie => typeof(JacksonZombie),
			ZombieType.DancerZombie => typeof(DancerZombie),
			ZombieType.SnorkleZombie => typeof(SnorkleZombie),
			ZombieType.SnorkleZombieHelmet => typeof(SnorkleZombie),
			ZombieType.LadderZombie => typeof(LadderZombie),
			ZombieType.DolphinriderZombie => typeof(DolphinriderZombie),
			ZombieType.BucketZombie => typeof(Zombie),
			ZombieType.DoorZombie => typeof(Zombie),
			ZombieType.Yeti => typeof(Yeti),
			ZombieType.JackboxZombie => typeof(JackboxZombie),
			ZombieType.PogoZombie => typeof(PogoZombie),
			ZombieType.DoorAndCone => typeof(Zombie),
			ZombieType.FootballZombie => typeof(FootballZombie),
			ZombieType.Zomboni => typeof(Zamboni),
			ZombieType.BungiZombie => typeof(BungiZombie),
			ZombieType.HeavyBungiZombie => typeof(BungiZombie),
			ZombieType.GargantuarInjured => typeof(Gargantuar),
			ZombieType.CatapultZombie => typeof(CatapultZombie),
			ZombieType.RockCatapultZombie => typeof(CatapultZombie),
			ZombieType.RoadrollerZombie => typeof(RoadrollerZombie),
			ZombieType.DoorAndBucket => typeof(Zombie),
			ZombieType.BlackFootball => typeof(FootballZombie),
			ZombieType.Gargantuar => typeof(Gargantuar),
			ZombieType.GargantuarRedeye => typeof(Gargantuar),
			ZombieType.GargantuarHelmet => typeof(Gargantuar),
			ZombieType.GargantuarHelmetRedeye => typeof(Gargantuar),
			ZombieType.SwampNormal => typeof(SwampZombie),
			ZombieType.FlagSwampZombie => typeof(SwampZombie),
            ZombieType.FlagStoolZombie => typeof(SwampZombie),
            ZombieType.FlagBucketSwampZombie => typeof(SwampZombie),
			ZombieType.StoolZombie => typeof(SwampZombie),
			ZombieType.SwampBucket => typeof(SwampZombie),
			ZombieType.SwampDoor => typeof(SwampZombie),
			ZombieType.SwampDoorAndStool => typeof(SwampZombie),
			ZombieType.SwampDoorAndBucket => typeof(SwampZombie),
			ZombieType.Ghost => typeof(Ghost),
			ZombieType.Crocodile => typeof(Crocodile),
			ZombieType.StarveZombie => typeof(StarveZombie),
			ZombieType.SlimeZombie => typeof(SlimeZombie),
			ZombieType.SwampGargantuar => typeof(SwampGargantuar),
			ZombieType.SwampGargantuarNoCro => typeof(SwampGargantuar),
			ZombieType.SwampGargantuarBlueEye => typeof(SwampGargantuar),
			ZombieType.SwampGargantuarBlueEyeNoCro => typeof(SwampGargantuar),
			ZombieType.PeaShooterZombie => typeof(PlantZombie),
			ZombieType.SnowpeaShooterZombie => typeof(PlantZombie),
			ZombieType.TorchwoodZombie => typeof(PlantZombie),
			ZombieType.HyponShroomZombie => typeof(PlantZombie),
			ZombieType.WallNutZombie => typeof(PlantZombie),
			ZombieType.TallNutZombie => typeof(PlantZombie),
			ZombieType.RepeaterZombie => typeof(PlantZombie),
			ZombieType.GatlingZombie => typeof(PlantZombie),
			ZombieType.JalapenoZombie => typeof(PlantZombie),
			ZombieType.IceShroomZombie => typeof(PlantZombie),
			ZombieType.DoomShroomZombie => typeof(PlantZombie),
			ZombieType.SnowRepeaterZombie => typeof(PlantZombie),
			ZombieType.FumeShroomZombie => typeof(PlantZombie),
			ZombieType.GloomShroomZombie => typeof(PlantZombie),
			ZombieType.StarfruitZombie => typeof(PlantZombie),
			ZombieType.SunflowerZombie => typeof(PlantZombie),
			ZombieType.SquashZombie => typeof(PlantZombie),
			ZombieType.UmbrellaZombie => typeof(PlantZombie),
			ZombieType.MelonpultZombie => typeof(PlantZombie),
			ZombieType.WinterMelonZombie => typeof(PlantZombie),
			ZombieType.CabbagepultZombie => typeof(PlantZombie),
			_ => null
		};
	}

	public static GameObject GetPrefab(GameConf config, ZombieType type)
	{
		if (config == null)
			return null;

		return type switch
		{
			ZombieType.PvPTarget => config.PvPTarget,
			ZombieType.IZombieBrain => config.IZombieBrain,
			ZombieType.NormalZombie => config.Zombie,
			ZombieType.FlagZombie => config.Zombie,
            ZombieType.FlagConeZombie => config.Zombie,
			ZombieType.FlagBucketZombie => config.Zombie,
			ZombieType.TubeZombie => config.Zombie,
			ZombieType.TubeConeZombie => config.Zombie,
			ZombieType.TubeBucketZombie => config.Zombie,
			ZombieType.TubeDoorZombie => config.Zombie,
			ZombieType.TubeDoorConeZombie => config.Zombie,
			ZombieType.TubeDoorBucketZombie => config.Zombie,
			ZombieType.BobsledZombie => config.BobsledZombie,
			ZombieType.BobsledZombieHelmet => config.BobsledZombie,
			ZombieType.BobsledZombieSled => config.BobsledZombie,
			ZombieType.BobsledZombieHelmetSled => config.BobsledZombie,
			ZombieType.ImpZpmbie => config.ImpZombie,
			ZombieType.ConeZombie => config.Zombie,
			ZombieType.Polevaulter => config.Polevaulter,
			ZombieType.PaperZombie => config.PaperZombie,
			ZombieType.DiggerZombie => config.DiggerZombie,
			ZombieType.BalloonZombie => config.BalloonZombie,
			ZombieType.JacksonZombie => config.JacksonZombie,
			ZombieType.DancerZombie => config.DancerZombie,
			ZombieType.SnorkleZombie => config.SnorkleZombie,
			ZombieType.SnorkleZombieHelmet => config.SnorkleZombie,
			ZombieType.LadderZombie => config.LadderZombie,
			ZombieType.DolphinriderZombie => config.DolphinriderZombie,
			ZombieType.BucketZombie => config.Zombie,
			ZombieType.DoorZombie => config.Zombie,
			ZombieType.Yeti => config.Yeti,
			ZombieType.JackboxZombie => config.JackboxZombie,
			ZombieType.PogoZombie => config.PogoZombie,
			ZombieType.DoorAndCone => config.Zombie,
			ZombieType.FootballZombie => config.Zombie_Football,
			ZombieType.Zomboni => config.ZamboniZombie,
			ZombieType.BungiZombie => config.BungiZombie,
			ZombieType.HeavyBungiZombie => config.BungiZombie,
			ZombieType.GargantuarInjured => config.Gargantuar,
			ZombieType.CatapultZombie => config.CatapultZombie,
			ZombieType.RockCatapultZombie => config.CatapultZombie,
			ZombieType.RoadrollerZombie => config.RoadrollerZombie,
			ZombieType.DoorAndBucket => config.Zombie,
			ZombieType.BlackFootball => config.Zombie_BlackFootball,
			ZombieType.Gargantuar => config.Gargantuar,
			ZombieType.GargantuarRedeye => config.Gargantuar,
			ZombieType.GargantuarHelmet => config.Gargantuar,
			ZombieType.GargantuarHelmetRedeye => config.Gargantuar,
			ZombieType.SwampNormal => config.SwampZombie,
			ZombieType.FlagSwampZombie => config.SwampZombie,
            ZombieType.FlagStoolZombie => config.SwampZombie,
            ZombieType.FlagBucketSwampZombie => config.SwampZombie,
			ZombieType.StoolZombie => config.SwampZombie,
			ZombieType.SwampBucket => config.SwampZombie,
			ZombieType.SwampDoor => config.SwampZombie,
			ZombieType.SwampDoorAndStool => config.SwampZombie,
			ZombieType.SwampDoorAndBucket => config.SwampZombie,
			ZombieType.Ghost => config.GhostZombie,
			ZombieType.Crocodile => config.Crocodile,
			ZombieType.StarveZombie => config.StarveZombie,
			ZombieType.SlimeZombie => config.SlimeZombie,
			ZombieType.SwampGargantuar => config.SwampGargantuar,
			ZombieType.SwampGargantuarNoCro => config.SwampGargantuar,
			ZombieType.SwampGargantuarBlueEye => config.SwampGargantuar,
			ZombieType.SwampGargantuarBlueEyeNoCro => config.SwampGargantuar,
			ZombieType.PeaShooterZombie => config.PeaShooterZombie,
			ZombieType.SnowpeaShooterZombie => config.SnowpeaShooterZombie,
			ZombieType.TorchwoodZombie => config.TorchwoodZombie,
			ZombieType.HyponShroomZombie => config.HyponShroomZombie,
			ZombieType.WallNutZombie => config.WallnutZombie,
			ZombieType.TallNutZombie => config.TallnutZombie,
			ZombieType.RepeaterZombie => config.RepeaterZombie,
			ZombieType.GatlingZombie => config.GatlingZombie,
			ZombieType.JalapenoZombie => config.JalapenoZombie,
			ZombieType.IceShroomZombie => config.IceShroomZombie,
			ZombieType.DoomShroomZombie => config.DoomShroomZombie,
			ZombieType.SnowRepeaterZombie => config.SnowRepeaterZombie,
			ZombieType.FumeShroomZombie => config.FumeShroomZombie,
			ZombieType.GloomShroomZombie => config.GloomShroomZombie,
			ZombieType.StarfruitZombie => config.StarfruitZombie,
			ZombieType.SunflowerZombie => config.SunflowerZombie,
			ZombieType.SquashZombie => config.SquashZombie,
			ZombieType.UmbrellaZombie => config.UmbrallaZombie,
			ZombieType.MelonpultZombie => config.WaterMelonZombie,
			ZombieType.WinterMelonZombie => config.WinterMelonZombie,
			ZombieType.CabbagepultZombie => config.CabbagepultZombie,
			_ => null
		};
	}

}
