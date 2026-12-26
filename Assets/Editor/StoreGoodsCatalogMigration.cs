using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SaveClass;
using StartScene;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class StoreGoodsCatalogMigration
    {
        private const string ScenePath = "Assets/Scenes/FrontendCatalog.unity";
        private const string StoreGoodsGuid = "e73a5750d63eacf181d180fba565a0f4";

        public static void ValidateCurrentProject()
        {
            string sceneYaml = File.ReadAllText(ScenePath);
            int componentReferences = CountOccurrences(sceneYaml, "guid: " + StoreGoodsGuid + ", type: 3}");
            if (componentReferences != 18)
                throw new InvalidOperationException("FrontendCatalog must retain all 18 StoreGoods component bindings.");

            string controllerSource = File.ReadAllText("Assets/Scripts/02_StartScene/StoreGoods.cs");
            int initStart = controllerSource.IndexOf("public void InitGoods()", StringComparison.Ordinal);
            int initEnd = controllerSource.IndexOf("private void OnMouseEnter()", initStart, StringComparison.Ordinal);
            if (initStart < 0 || initEnd < 0)
                throw new InvalidOperationException("StoreGoods.InitGoods boundaries could not be resolved.");
            string initBody = controllerSource.Substring(initStart, initEnd - initStart);
            if (initBody.Contains("switch (Type)") || !initBody.Contains("StoreCatalog.GetOffer(Type, save)"))
                throw new InvalidOperationException("StoreGoods must delegate offer pricing and ownership to StoreCatalog.");

            int[] expectedPrices = { 2500, 1000, 200, 3000, 5000, 5000, 7500, 15000, 7500,
                7500, 15000, 20000, 30000, 8000, 10000, 15000, 60000, 45000 };
            GoodsType[] goods = (GoodsType[])Enum.GetValues(typeof(GoodsType));
            if (goods.Length != expectedPrices.Length)
                throw new InvalidOperationException("GoodsType count changed without updating StoreCatalog coverage.");

            UserSave save = new UserSave();
            for (int i = 0; i < goods.Length; i++)
            {
                StoreOffer offer = StoreCatalog.GetOffer(goods[i], save);
                if (offer.Price != expectedPrices[i] || offer.IsSoldOut || string.IsNullOrEmpty(offer.Description))
                    throw new InvalidOperationException("StoreCatalog offer mismatch for " + goods[i] + ".");
            }

            ValidateCardSlotTiers(save);
            ValidateOwnedItemFlags(save);
            ValidatePurchaseGrants();

            StoreOffer invalid = StoreCatalog.GetOffer((GoodsType)(-1), save);
            if (invalid.Price != 0 || !invalid.IsSoldOut)
                throw new InvalidOperationException("Unknown store goods must be unavailable and sold out.");

            Debug.Log("[StoreGoodsCatalogMigration] PASS: all 18 offers, price tiers, ownership flags and scene bindings are preserved.");
        }

        private static void ValidateCardSlotTiers(UserSave save)
        {
            int[] prices = { 2500, 5000, 20000, 60000, 100000, 160000, 160000 };
            for (int count = 0; count < prices.Length; count++)
            {
                save.SpItems.Clear();
                for (int i = 0; i < count; i++)
                    save.SpItems.Add(SpItem.StoreCardSlot);
                StoreOffer offer = StoreCatalog.GetOffer(GoodsType.CardSlot, save);
                if (offer.Price != prices[count] || offer.IsSoldOut != (count > 5))
                    throw new InvalidOperationException("CardSlot tier/limit changed at owned count " + count + ".");
            }
        }

        private static void ValidateOwnedItemFlags(UserSave save)
        {
            var specialItems = new Dictionary<GoodsType, SpItem>
            {
                { GoodsType.PoolCleaner, SpItem.PoolCleaner },
                { GoodsType.Rack, SpItem.Rack },
                { GoodsType.RoofCleaner, SpItem.RoofCleaner },
                { GoodsType.FirstAidNut, SpItem.FirstAidNut }
            };
            foreach (KeyValuePair<GoodsType, SpItem> item in specialItems)
            {
                save.SpItems.Clear();
                save.SpItems.Add(item.Value);
                if (!StoreCatalog.GetOffer(item.Key, save).IsSoldOut)
                    throw new InvalidOperationException("Store item ownership flag changed for " + item.Key + ".");
            }

            var plants = new Dictionary<GoodsType, PlantType>
            {
                { GoodsType.GatlingPea, PlantType.GatlingPea },
                { GoodsType.TwinSunflower, PlantType.TwinSunflower },
                { GoodsType.GloomShroom, PlantType.GloomShroom },
                { GoodsType.Cattail, PlantType.Cattail },
                { GoodsType.SpikeRock, PlantType.SpikeRock },
                { GoodsType.GoldMagnet, PlantType.GoldMagnet },
                { GoodsType.WinterMelon, PlantType.Wintermelonpult },
                { GoodsType.CobCannon, PlantType.CobCannon },
                { GoodsType.Imitater, PlantType.Imitater },
                { GoodsType.RottenImitater, PlantType.RottenImitater },
                { GoodsType.SnowRepeater, PlantType.SnowRepeater },
                { GoodsType.Glowstarfruit, PlantType.Glowstarfruit },
                { GoodsType.MeltTorch, PlantType.MeltTorch }
            };
            foreach (KeyValuePair<GoodsType, PlantType> plant in plants)
            {
                save.UnlockedPlants.Clear();
                save.UnlockedPlants.Add(plant.Value);
                if (!StoreCatalog.GetOffer(plant.Key, save).IsSoldOut)
                    throw new InvalidOperationException("Plant unlock flag changed for " + plant.Key + ".");
            }
        }

        private static void ValidatePurchaseGrants()
        {
            UserSave save = new UserSave();
            var grantedPlants = new System.Collections.Generic.List<PlantType>();
            Action<PlantType> addPlant = plant =>
            {
                grantedPlants.Add(plant);
                save.UnlockedPlants.Add(plant);
            };

            GoodsType[] specialGoods =
            {
                GoodsType.CardSlot, GoodsType.PoolCleaner, GoodsType.Rack,
                GoodsType.RoofCleaner, GoodsType.FirstAidNut
            };
            SpItem[] specialItems =
            {
                SpItem.StoreCardSlot, SpItem.PoolCleaner, SpItem.Rack,
                SpItem.RoofCleaner, SpItem.FirstAidNut
            };
            for (int i = 0; i < specialGoods.Length; i++)
            {
                save.SpItems.Clear();
                if (!StorePurchaseService.TryApplyGrant(save, specialGoods[i], addPlant))
                    throw new InvalidOperationException("Store special-item grant failed for " + specialGoods[i] + ".");
                int expectedCount = specialGoods[i] == GoodsType.Rack ? 3 : 1;
                if (save.SpItems.Count != expectedCount)
                    throw new InvalidOperationException("Store special-item quantity changed for " + specialGoods[i] + ".");
                for (int j = 0; j < save.SpItems.Count; j++)
                {
                    if (save.SpItems[j] != specialItems[i])
                        throw new InvalidOperationException("Store special-item identity changed for " + specialGoods[i] + ".");
                }
            }

            var plants = new Dictionary<GoodsType, PlantType>
            {
                { GoodsType.GatlingPea, PlantType.GatlingPea },
                { GoodsType.TwinSunflower, PlantType.TwinSunflower },
                { GoodsType.GloomShroom, PlantType.GloomShroom },
                { GoodsType.Cattail, PlantType.Cattail },
                { GoodsType.SpikeRock, PlantType.SpikeRock },
                { GoodsType.GoldMagnet, PlantType.GoldMagnet },
                { GoodsType.WinterMelon, PlantType.Wintermelonpult },
                { GoodsType.CobCannon, PlantType.CobCannon },
                { GoodsType.Imitater, PlantType.Imitater },
                { GoodsType.SnowRepeater, PlantType.SnowRepeater },
                { GoodsType.Glowstarfruit, PlantType.Glowstarfruit },
                { GoodsType.RottenImitater, PlantType.RottenImitater },
                { GoodsType.MeltTorch, PlantType.MeltTorch }
            };
            foreach (KeyValuePair<GoodsType, PlantType> plant in plants)
            {
                int before = grantedPlants.Count;
                if (!StorePurchaseService.TryApplyGrant(save, plant.Key, addPlant) ||
                    grantedPlants.Count != before + 1 || grantedPlants[grantedPlants.Count - 1] != plant.Value)
                    throw new InvalidOperationException("Store plant grant mapping changed for " + plant.Key + ".");
            }

            if (StorePurchaseService.TryApplyGrant(save, (GoodsType)(-1), addPlant) ||
                StorePurchaseService.TryApplyGrant(null, GoodsType.GatlingPea, addPlant) ||
                StorePurchaseService.TryApplyGrant(save, GoodsType.GatlingPea, null))
                throw new InvalidOperationException("Invalid store grants must fail without side effects.");
        }

        private static int CountOccurrences(string source, string value)
        {
            int count = 0;
            int index = 0;
            while ((index = source.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += value.Length;
            }
            return count;
        }
    }
}
