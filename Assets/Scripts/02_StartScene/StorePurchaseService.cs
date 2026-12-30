using System;
using SaveClass;

namespace StartScene
{
    /// <summary>Applies the inventory grant for a store item after payment has been committed.</summary>
    public static class StorePurchaseService
    {
        public static bool TryApplyGrant(UserSave save, GoodsType type, Action<PlantType> addNewPlant)
        {
            if (save == null)
                return false;

            if (save.SpItems == null)
                save.SpItems = new System.Collections.Generic.List<SpItem>();
            if (save.UnlockedPlants == null)
                save.UnlockedPlants = new System.Collections.Generic.List<PlantType>();

            switch (type)
            {
                case GoodsType.CardSlot:
                    save.SpItems.Add(SpItem.StoreCardSlot);
                    return true;
                case GoodsType.PoolCleaner:
                    save.SpItems.Add(SpItem.PoolCleaner);
                    return true;
                case GoodsType.Rack:
                    save.SpItems.Add(SpItem.Rack);
                    save.SpItems.Add(SpItem.Rack);
                    save.SpItems.Add(SpItem.Rack);
                    return true;
                case GoodsType.RoofCleaner:
                    save.SpItems.Add(SpItem.RoofCleaner);
                    return true;
                case GoodsType.GatlingPea:
                    return AddPlant(addNewPlant, PlantType.GatlingPea);
                case GoodsType.TwinSunflower:
                    return AddPlant(addNewPlant, PlantType.TwinSunflower);
                case GoodsType.GloomShroom:
                    return AddPlant(addNewPlant, PlantType.GloomShroom);
                case GoodsType.Cattail:
                    return AddPlant(addNewPlant, PlantType.Cattail);
                case GoodsType.SpikeRock:
                    return AddPlant(addNewPlant, PlantType.SpikeRock);
                case GoodsType.GoldMagnet:
                    return AddPlant(addNewPlant, PlantType.GoldMagnet);
                case GoodsType.WinterMelon:
                    return AddPlant(addNewPlant, PlantType.Wintermelonpult);
                case GoodsType.CobCannon:
                    return AddPlant(addNewPlant, PlantType.CobCannon);
                case GoodsType.Imitater:
                    return AddPlant(addNewPlant, PlantType.Imitater);
                case GoodsType.FirstAidNut:
                    save.SpItems.Add(SpItem.FirstAidNut);
                    return true;
                case GoodsType.SnowRepeater:
                    return AddPlant(addNewPlant, PlantType.SnowRepeater);
                case GoodsType.Glowstarfruit:
                    return AddPlant(addNewPlant, PlantType.Glowstarfruit);
                case GoodsType.RottenImitater:
                    return AddPlant(addNewPlant, PlantType.RottenImitater);
                case GoodsType.MeltTorch:
                    return AddPlant(addNewPlant, PlantType.MeltTorch);
                default:
                    return false;
            }
        }

        private static bool AddPlant(Action<PlantType> addNewPlant, PlantType plant)
        {
            if (addNewPlant == null)
                return false;
            addNewPlant(plant);
            return true;
        }
    }
}
