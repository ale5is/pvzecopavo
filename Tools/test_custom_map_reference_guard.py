import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SOURCE = (
    (ROOT / "Assets/Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
    + (ROOT / "Assets/Scripts/00_Core/GameManager.CustomContent.cs").read_text(encoding="utf-8")
)
PANEL = (ROOT / "Assets/Scripts/01_Gameplay/World/CustomMapPanel.cs").read_text(encoding="utf-8")
STORE = (ROOT / "Assets/Scripts/00_Core/CustomContentStore.cs").read_text(encoding="utf-8")


def method_body(signature, source=SOURCE):
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class CustomMapReferenceGuardTests(unittest.TestCase):
    def test_legacy_custom_level_with_null_map_file_list_is_conservatively_referenced(self):
        body = method_body("public static bool TryFindMapReference(", STORE)
        self.assertIn("if (level == null)", body)
        self.assertIn("if (level.mapTypes == null)", body)
        self.assertIn('"a custom level with unknown map slots"', body)
        self.assertNotIn("level.customMapFiles == null", body)
        self.assertIn("level.customMapFiles != null &&", body)
        self.assertIn("slot < level.customMapFiles.Count", body)
        self.assertIn("string.IsNullOrWhiteSpace(referencedFile)", body)
        self.assertIn("referencingLevel = string.IsNullOrWhiteSpace(level.LvName)", body)

    def test_map_deletion_is_blocked_when_any_custom_level_reference_is_unresolved(self):
        body = method_body("public bool DeleteCustomMapFile(CustomMapSave map, out string reason)")
        self.assertIn("if (!TryGetCustomMapReference(map, out string referencingLevel))", body)
        self.assertIn("custom-level references could not be verified", body)
        self.assertIn("if (!string.IsNullOrEmpty(referencingLevel))", body)
        self.assertIn("return false;", body)
        self.assertIn("DeleteManagedCustomContentFile(", body)
        self.assertIn("reason = referencingLevel;", body)

    def test_map_panel_uses_one_guarded_delete_operation_without_a_preflight_scan(self):
        start = PANEL.index("private void DeleteConfirm(CustomMapSave target)")
        end = PANEL.index("public bool SaveCurrMap()", start)
        body = PANEL[start:end]
        self.assertIn("DeleteCustomMapFile(target, out string reason)", body)
        self.assertNotIn("GetCustomMapReference(target)", body)
        self.assertIn("No se pudieron comprobar los niveles personalizados", body)
        self.assertIn("todavía utiliza este mapa", body)

    def test_only_custom_yard_slots_are_considered_for_custom_map_references(self):
        body = method_body("public static bool TryFindMapReference(", STORE)
        self.assertIn("if (level.mapTypes[slot] != MapType.CustomYard)", body)
        self.assertIn("Path.GetFileName(level.customMapFiles[slot])", body)
        self.assertIn("StringComparison.OrdinalIgnoreCase", body)

    def test_reference_scan_fails_closed_on_enumeration_or_corrupt_level_files(self):
        body = method_body("public static List<CustomLevelSave> LoadLevels(", STORE)
        self.assertIn("loadComplete = false;", body)
        self.assertIn("if (!parsed || level == null)", body)
        self.assertIn("loadComplete = false;", body)
        self.assertIn("if (!loadComplete || levels == null)", method_body("public static bool TryFindMapReference(", STORE))


if __name__ == "__main__":
    unittest.main()
