import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
STORE = (ROOT / "Assets/Scripts/00_Core/CustomContentStore.cs").read_text(encoding="utf-8")
GAME_MANAGER = (ROOT / "Assets/Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")


def method_body(source, signature):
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


class CustomContentStoreTests(unittest.TestCase):
    def test_managed_file_validation_requires_exact_category_parent_and_config_extension(self):
        body = method_body(STORE, "public static bool IsManagedFile(")
        self.assertIn("Path.GetFullPath(categoryDirectory)", body)
        self.assertIn("Path.GetFullPath(file)", body)
        self.assertIn("Path.GetDirectoryName(fullPath)", body)
        self.assertIn("string.Equals(", body)
        self.assertIn('Path.GetExtension(fullPath), ".config"', body)
        self.assertIn("StringComparison.OrdinalIgnoreCase", body)

    def test_custom_map_and_level_saves_use_existing_encryption_and_durable_writer(self):
        for signature, variable, directory in (
            ("public static bool SaveMap(", "map", "mapsDirectory"),
            ("public static bool SaveLevel(", "level", "levelsDirectory"),
        ):
            body = method_body(STORE, signature)
            self.assertIn(f"{variable} != null", body)
            self.assertIn(f"IsManagedFile({variable}.SavePath, {directory})", body)
            self.assertIn("ProfileStorageService.Encrypt(JsonUtility.ToJson(", body)
            self.assertIn("ProfileStorageService.TryWriteFile", body)

    def test_deletion_preserves_backup_first_canonical_last_order(self):
        body = method_body(STORE, "public static bool DeleteManagedFile(")
        candidates = ('file + ".bak"', 'legacyFile + ".bak"', "legacyFile,", "file }")
        positions = [body.index(item) for item in candidates]
        self.assertEqual(sorted(positions), positions)
        self.assertIn("if (File.Exists(candidates[i]))", body)
        self.assertIn("File.Delete(candidates[i])", body)

    def test_game_manager_keeps_root_selection_and_compatibility_facades(self):
        root = method_body(GAME_MANAGER, "private string GetCustomContentPath(string category)")
        self.assertIn("Application.persistentDataPath", root)
        self.assertIn('Path.Combine(root, "custom", category)', root)
        self.assertIn('CustomContentStore.SaveMap(map, GetCustomContentPath("maps"), keyChars)', GAME_MANAGER)
        self.assertIn('CustomContentStore.SaveLevel(level, GetCustomContentPath("levels"), keyChars)', GAME_MANAGER)
        self.assertIn("CustomContentStore.DeleteManagedFile(", GAME_MANAGER)


if __name__ == "__main__":
    unittest.main()
