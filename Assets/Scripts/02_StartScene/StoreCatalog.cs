using System.Collections.Generic;
using SaveClass;

namespace StartScene
{
    /// <summary>Pure store offer rules. It reads profile inventory but never mutates saves or Unity objects.</summary>
    public static class StoreCatalog
    {
        public static StoreOffer GetOffer(GoodsType type, UserSave save)
        {
            if (save == null)
                return new StoreOffer(0, string.Empty, true);

            switch (type)
            {
                case GoodsType.CardSlot:
                {
                    int ownedSlots = Count(save.SpItems, SpItem.StoreCardSlot);
                    int price = 160000;
                    if (ownedSlots == 0) price = 2500;
                    else if (ownedSlots == 1) price = 5000;
                    else if (ownedSlots == 2) price = 20000;
                    else if (ownedSlots == 3) price = 60000;
                    else if (ownedSlots == 4) price = 100000;
                    return new StoreOffer(price, "增加卡片槽数，让你\n每关可选更多的植物！", ownedSlots > 5);
                }
                case GoodsType.PoolCleaner:
                    return new StoreOffer(1000, "这辆池塘清洁车,能用来\n提高池塘的防御等级！", Contains(save.SpItems, SpItem.PoolCleaner));
                case GoodsType.Rack:
                    return new StoreOffer(200, "这把干草叉能击倒最快碰\n到它的那只僵尸!一次性购买3把！", Contains(save.SpItems, SpItem.Rack));
                case GoodsType.RoofCleaner:
                    return new StoreOffer(3000, "这辆屋顶推车，能加强屋顶\n的防御等级！", Contains(save.SpItems, SpItem.RoofCleaner));
                case GoodsType.GatlingPea:
                    return new StoreOffer(5000, "让你的双发射手变成机枪\n射手！机枪射手一次能够\n射出6颗豌豆！", Contains(save.UnlockedPlants, PlantType.GatlingPea));
                case GoodsType.TwinSunflower:
                    return new StoreOffer(5000, "让你的向日葵变成双胞\n向日葵！双胞向日葵提供的\n阳光是向日葵的2倍！", Contains(save.UnlockedPlants, PlantType.TwinSunflower));
                case GoodsType.GloomShroom:
                    return new StoreOffer(7500, "让你的大喷菇变成忧郁菇！\n忧郁菇能在小范围内\n做迅速的攻击！", Contains(save.UnlockedPlants, PlantType.GloomShroom));
                case GoodsType.Cattail:
                    return new StoreOffer(15000, "让你的莲叶变成猫尾草！\n猫尾草能够攻击任一路线上的\n僵尸，而且能打下气球僵尸！", Contains(save.UnlockedPlants, PlantType.Cattail));
                case GoodsType.SpikeRock:
                    return new StoreOffer(7500, "让你的地刺变成钢地刺！\n钢地刺有着2倍的\n攻击力且非常耐用！", Contains(save.UnlockedPlants, PlantType.SpikeRock));
                case GoodsType.GoldMagnet:
                    return new StoreOffer(7500, "让你的磁力菇变成吸金磁！\n吸金磁可以全方位吸取\n更多金属防具并且\n可以收集金币和钻石！", Contains(save.UnlockedPlants, PlantType.GoldMagnet));
                case GoodsType.WinterMelon:
                    return new StoreOffer(15000, "让你的西瓜投手变成冰瓜投手！\n冰瓜投手有高攻击力的同时\n可以让被击中的僵尸慢下来！", Contains(save.UnlockedPlants, PlantType.Wintermelonpult));
                case GoodsType.CobCannon:
                    return new StoreOffer(20000, "让你的玉米投手变成玉米加农炮！\n点击一个玉米加农炮\n发动致命攻击！", Contains(save.UnlockedPlants, PlantType.CobCannon));
                case GoodsType.Imitater:
                    return new StoreOffer(30000, "变身茄子让你在游戏中\n同时拥有两个相同的植物！", Contains(save.UnlockedPlants, PlantType.Imitater));
                case GoodsType.RottenImitater:
                    return new StoreOffer(60000, "腐烂模仿者会随机变成\n一个植物或者是僵尸！", Contains(save.UnlockedPlants, PlantType.RottenImitater));
                case GoodsType.FirstAidNut:
                    return new StoreOffer(8000, "坚果愈合术可以让你受伤的\n坚果焕然一新，\n对其他防御植物一样有效！", Contains(save.SpItems, SpItem.FirstAidNut));
                case GoodsType.SnowRepeater:
                    return new StoreOffer(10000, "让你的寒冰射手变成极冻射手！\n极冻射手拥有\n超强的僵尸控制能力！", Contains(save.UnlockedPlants, PlantType.SnowRepeater));
                case GoodsType.Glowstarfruit:
                    return new StoreOffer(15000, "让你的杨桃变成荧光杨桃！\n荧光杨桃拥有\n强大的控制与输出能力！", Contains(save.UnlockedPlants, PlantType.Glowstarfruit));
                case GoodsType.MeltTorch:
                    return new StoreOffer(45000, "让你的火炬树桩变成熔融树桩！\n熔融树桩可将豌豆变为\n超级强大的熔融豌豆！", Contains(save.UnlockedPlants, PlantType.MeltTorch));
                default:
                    return new StoreOffer(0, string.Empty, true);
            }
        }

        private static int Count<T>(List<T> values, T item)
        {
            if (values == null)
                return 0;
            int count = 0;
            for (int i = 0; i < values.Count; i++)
            {
                if (EqualityComparer<T>.Default.Equals(values[i], item))
                    count++;
            }
            return count;
        }

        private static bool Contains<T>(List<T> values, T item)
        {
            return values != null && values.Contains(item);
        }
    }

    public struct StoreOffer
    {
        public int Price { get; }
        public string Description { get; }
        public bool IsSoldOut { get; }

        public StoreOffer(int price, string description, bool isSoldOut)
        {
            Price = price;
            Description = description;
            IsSoldOut = isSoldOut;
        }
    }
}
