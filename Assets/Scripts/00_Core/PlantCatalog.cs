using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Plant type eligibility, prefab mappings and display names.</summary>
public static class PlantCatalog
{
	public static List<PlantType> CreateRandomPool()
	{
		List<PlantType> types = new List<PlantType>((PlantType[])Enum.GetValues(typeof(PlantType)));
		types.Remove(PlantType.Nope);
		types.Remove(PlantType.Hepatica);
		types.Remove(PlantType.MoonTombStone);
		return types;
	}

	public static bool IsZombiePlant(PlantType type)
	{
		return type == PlantType.MoonTombStone;
	}

	public static GameObject GetPrefab(GameConf config, PlantType type)
	{
		if (config == null)
			return null;
		return type switch
		{
			PlantType.SunFlower => config.SunFlower,
			PlantType.PeaShooter => config.PeaShooter,
			PlantType.Cherry => config.Cherry,
			PlantType.WallNut => config.WallNut,
			PlantType.Tallnut => config.Tallnut,
			PlantType.Lilypad => config.Lilypad,
			PlantType.Spike => config.Spike,
			PlantType.Repeater => config.Repeater,
			PlantType.Torchwood => config.Torchwood,
			PlantType.Jalapeno => config.Jalapeno,
			PlantType.Chomper => config.Chomper,
			PlantType.SnowPea => config.SnowpeaShooter,
			PlantType.PotatoMine => config.PotatoMine,
			PlantType.Squash => config.Squash,
			PlantType.Tanglekelp => config.Tanglekelp,
			PlantType.ThreePeater => config.ThreePeater,
			PlantType.PuffShroom => config.PuffShroom,
			PlantType.SunShroom => config.SunShroom,
			PlantType.FumeShroom => config.FumeShroom,
			PlantType.Gravebuster => config.Gravebuster,
			PlantType.HypnoShroom => config.HypnoShroom,
			PlantType.ScaredyShroom => config.ScaredyShroom,
			PlantType.IceShroom => config.IceShroom,
			PlantType.DoomShroom => config.DoomShroom,
			PlantType.Blover => config.Blover,
			PlantType.SeaShroom => config.SeaShroom,
			PlantType.Pot => config.Pot,
			PlantType.Plantern => config.Plantern,
			PlantType.GatlingPea => config.GatlingPea,
			PlantType.TwinSunflower => config.TwinSunflower,
			PlantType.SpikeRock => config.SpikeRock,
			PlantType.Marigold => config.Marigold,
			PlantType.SplitPea => config.SplitPea,
			PlantType.Cabbagepult => config.Cabbagepult,
			PlantType.Cornpult => config.Cornpult,
			PlantType.Melonpult => config.Melonpult,
			PlantType.Wintermelonpult => config.Wintermelonpult,
			PlantType.GloomShroom => config.GloomShroom,
			PlantType.Magnetshroom => config.Magnetshroom,
			PlantType.GoldMagnet => config.GoldMagnet,
			PlantType.Coffeebean => config.Coffeebean,
			PlantType.Pumpkin => config.Pumpkin,
			PlantType.Cactus => config.Cactus,
			PlantType.Starfruit => config.Starfruit,
			PlantType.Umbrellaleaf => config.Umbrellaleaf,
			PlantType.Garlic => config.Garlic,
			PlantType.Cattail => config.Cattail,
			PlantType.CobCannon => config.CobCannon,
			PlantType.Mint => config.Mint,
			PlantType.Heronsbill => config.Heronsbill,
			PlantType.SnowRepeater => config.SnowRepeater,
			PlantType.Hepatica => config.Hepatica,
			PlantType.Imitater => config.Imitater,
			PlantType.Clematis => config.Clematis,
			PlantType.Glowstarfruit => config.Glowstarfruit,
			PlantType.RottenImitater => config.RottenImitater,
			PlantType.ExplodeNut => config.WallNut,
			PlantType.HugeNut => config.WallNut,
			PlantType.RepeaterReverse => config.Repeater,
			PlantType.MeltTorch => config.MeltTorch,
			PlantType.JellyShroom => config.JellyShroom,
			PlantType.MoonTombStone => config.MoonTombStone,
			_ => null,
		};
	}

	public static string GetName(PlantType plantType)
	{
		string result = "???";
		switch (plantType)
		{
		case PlantType.SunFlower:
			result = "向日葵";
			break;
		case PlantType.PeaShooter:
			result = "豌豆射手";
			break;
		case PlantType.WallNut:
			result = "坚果墙";
			break;
		case PlantType.Cherry:
			result = "樱桃炸弹";
			break;
		case PlantType.Tallnut:
			result = "高坚果";
			break;
		case PlantType.Lilypad:
			result = "睡莲";
			break;
		case PlantType.Spike:
			result = "地刺";
			break;
		case PlantType.Repeater:
			result = "双发射手";
			break;
		case PlantType.Torchwood:
			result = "火炬树桩";
			break;
		case PlantType.Jalapeno:
			result = "火爆辣椒";
			break;
		case PlantType.SnowPea:
			result = "寒冰射手";
			break;
		case PlantType.PotatoMine:
			result = "土豆雷";
			break;
		case PlantType.Squash:
			result = "窝瓜";
			break;
		case PlantType.Chomper:
			result = "大嘴花";
			break;
		case PlantType.Tanglekelp:
			result = "缠绕海草";
			break;
		case PlantType.ThreePeater:
			result = "三线射手";
			break;
		case PlantType.PuffShroom:
			result = "小喷菇";
			break;
		case PlantType.SunShroom:
			result = "阳光菇";
			break;
		case PlantType.FumeShroom:
			result = "大喷菇";
			break;
		case PlantType.Gravebuster:
			result = "墓碑吞噬者";
			break;
		case PlantType.HypnoShroom:
			result = "魅惑菇";
			break;
		case PlantType.ScaredyShroom:
			result = "胆小菇";
			break;
		case PlantType.IceShroom:
			result = "寒冰菇";
			break;
		case PlantType.DoomShroom:
			result = "毁灭菇";
			break;
		case PlantType.Blover:
			result = "三叶草";
			break;
		case PlantType.SeaShroom:
			result = "海兵菇";
			break;
		case PlantType.Pot:
			result = "花盆";
			break;
		case PlantType.Plantern:
			result = "路灯花";
			break;
		case PlantType.GatlingPea:
			result = "机枪射手";
			break;
		case PlantType.TwinSunflower:
			result = "双子向日葵";
			break;
		case PlantType.SpikeRock:
			result = "地刺王";
			break;
		case PlantType.Marigold:
			result = "金盏花";
			break;
		case PlantType.SplitPea:
			result = "裂荚射手";
			break;
		case PlantType.Cabbagepult:
			result = "卷心菜投手";
			break;
		case PlantType.Cornpult:
			result = "玉米投手";
			break;
		case PlantType.Melonpult:
			result = "西瓜投手";
			break;
		case PlantType.Wintermelonpult:
			result = "冰瓜投手";
			break;
		case PlantType.GloomShroom:
			result = "忧郁菇";
			break;
		case PlantType.Magnetshroom:
			result = "磁力菇";
			break;
		case PlantType.GoldMagnet:
			result = "吸金磁";
			break;
		case PlantType.Coffeebean:
			result = "咖啡豆";
			break;
		case PlantType.Pumpkin:
			result = "南瓜头";
			break;
		case PlantType.Cactus:
			result = "仙人掌";
			break;
		case PlantType.Starfruit:
			result = "杨桃";
			break;
		case PlantType.Umbrellaleaf:
			result = "叶子保护伞";
			break;
		case PlantType.Garlic:
			result = "大蒜";
			break;
		case PlantType.Cattail:
			result = "猫尾草";
			break;
		case PlantType.CobCannon:
			result = "玉米加农炮";
			break;
		case PlantType.Mint:
			result = "薄荷";
			break;
		case PlantType.Heronsbill:
			result = "太阳花";
			break;
		case PlantType.SnowRepeater:
			result = "极冻射手";
			break;
		case PlantType.Hepatica:
			result = "雪割草";
			break;
		case PlantType.Imitater:
			result = "模仿者";
			break;
		case PlantType.MoonTombStone:
			result = "月光墓碑";
			break;
		case PlantType.Clematis:
			result = "铁线莲";
			break;
		case PlantType.Glowstarfruit:
			result = "荧光杨桃";
			break;
		case PlantType.RottenImitater:
			result = "腐烂模仿者";
			break;
		case PlantType.ExplodeNut:
			result = "爆炸坚果";
			break;
		case PlantType.HugeNut:
			result = "巨型坚果";
			break;
		case PlantType.RepeaterReverse:
			result = "反向双发射手";
			break;
		case PlantType.MeltTorch:
			result = "熔融树桩";
			break;
		case PlantType.JellyShroom:
			result = "冻冻菇";
			break;
		}
		return result;
	}

}
