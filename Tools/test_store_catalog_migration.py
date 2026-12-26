#!/usr/bin/env python3
"""Guards extraction of store offer rules from the StoreGoods MonoBehaviour."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class StoreCatalogMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.catalog = (ASSETS / "Scripts/02_StartScene/StoreCatalog.cs").read_text(encoding="utf-8")
        cls.controller = (ASSETS / "Scripts/02_StartScene/StoreGoods.cs").read_text(encoding="utf-8")
        cls.goods_enum = (ASSETS / "Scripts/02_StartScene/GoodsType.cs").read_text(encoding="utf-8")
        cls.editor = (ASSETS / "Editor/StoreGoodsCatalogMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_all_goods_enum_values_have_one_catalog_case(self):
        enum_values = re.findall(r"^\s*(\w+)\s*=\s*\d+\s*,?$", self.goods_enum, re.M)
        cases = re.findall(r"case GoodsType\.(\w+):", self.catalog)
        self.assertEqual(18, len(enum_values))
        self.assertEqual(set(enum_values), set(cases))
        self.assertEqual(18, len(set(cases)))

    def test_prices_and_owned_inventory_sources_are_preserved(self):
        expected = {
            "CardSlot": 2500, "PoolCleaner": 1000, "Rack": 200, "RoofCleaner": 3000,
            "GatlingPea": 5000, "TwinSunflower": 5000, "GloomShroom": 7500,
            "Cattail": 15000, "SpikeRock": 7500, "GoldMagnet": 7500,
            "WinterMelon": 15000, "CobCannon": 20000, "Imitater": 30000,
            "RottenImitater": 60000, "FirstAidNut": 8000, "SnowRepeater": 10000,
            "Glowstarfruit": 15000, "MeltTorch": 45000,
        }
        for goods, price in expected.items():
            with self.subTest(goods=goods):
                match = re.search(rf"case GoodsType\.{goods}:(.*?)(?=case GoodsType\.|default:)", self.catalog, re.S)
                self.assertIsNotNone(match)
                if goods == "CardSlot":
                    self.assertIn("ownedSlots = Count(save.SpItems, SpItem.StoreCardSlot)", match.group(1))
                else:
                    self.assertIn(f"return new StoreOffer({price},", match.group(1))
        self.assertIn("ownedSlots > 5", self.catalog)
        self.assertIn("Contains(save.SpItems, SpItem.PoolCleaner)", self.catalog)
        self.assertIn("Contains(save.SpItems, SpItem.Rack)", self.catalog)
        self.assertIn("Contains(save.SpItems, SpItem.RoofCleaner)", self.catalog)
        self.assertIn("Contains(save.SpItems, SpItem.FirstAidNut)", self.catalog)
        self.assertIn("Contains(save.UnlockedPlants, PlantType.Wintermelonpult)", self.catalog)
        self.assertIn("Contains(save.UnlockedPlants, PlantType.RottenImitater)", self.catalog)

    def test_controller_delegates_offer_rules_but_keeps_purchase_side_effects(self):
        self.assertIn("StoreCatalog.GetOffer(Type, save)", self.controller)
        init_body = self.controller.split("public void InitGoods()", 1)[1].split("private void OnMouseEnter()", 1)[0]
        self.assertNotIn("switch (Type)", init_body)
        self.assertNotIn("switch (Type)", self.controller)
        self.assertIn("StorePurchaseService.TryApplyGrant(save, Type, GameManager.Instance.AddNewPlant)", self.controller)
        self.assertLess(self.controller.index("PlayerManager.Instance.Money -= Price"), self.controller.index("StorePurchaseService.TryApplyGrant"))
        self.assertIn("PlayerManager.Instance.Money -= Price", self.controller)
        self.assertIn("GameManager.Instance.AddNewPlant", self.controller)
        self.assertIn("StatsRecorder.AddStatsNum(StatsEnum.SpendMoney, Price)", self.controller)
        self.assertIn("GameManager.Instance.SaveUserInfo()", self.controller)
        self.assertIn("GameManager.Instance.SaveSAInfo()", self.controller)

    def test_editor_audit_checks_real_offer_behavior_and_scene_bindings(self):
        self.assertIn("expectedPrices", self.editor)
        self.assertIn("ValidateCardSlotTiers(save)", self.editor)
        self.assertIn("ValidateOwnedItemFlags(save)", self.editor)
        self.assertIn("ValidatePurchaseGrants()", self.editor)
        self.assertIn("Store special-item quantity changed", self.editor)
        self.assertIn("Store plant grant mapping changed", self.editor)
        self.assertIn("componentReferences != 18", self.editor)
        self.assertIn("StoreGoodsCatalogMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
