import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
STORE = (ROOT / "Assets/Scripts/00_Core/CustomContentStore.cs").read_text(encoding="utf-8")
GAME_MANAGER = (
    (ROOT / "Assets/Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
    + (ROOT / "Assets/Scripts/00_Core/GameManager.CustomContent.cs").read_text(encoding="utf-8")
)
EDITOR_TEST = (ROOT / "Assets/Editor/CustomContentStoreMigration.cs").read_text(encoding="utf-8")
RUNNER = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")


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
        self.assertIn("HasReparsePointInPath(fullPath, true)", body)

    def test_loaders_reject_symlink_and_out_of_directory_candidates(self):
        body = method_body(STORE, "private static bool IsSafeCandidateFile(")
        self.assertIn("Path.GetFullPath(categoryDirectory)", body)
        self.assertIn("Path.GetFullPath(file)", body)
        self.assertIn("HasReparsePointInPath(fullPath, true)", body)
        self.assertIn('name.EndsWith(".config.bak"', body)
        self.assertIn("name.EndsWith(legacyExtension + \".bak\"", body)
        for signature in (
            "public static List<CustomMapSave> LoadMaps(",
            "public static List<CustomLevelSave> LoadLevels(",
        ):
            self.assertIn("IsSafeCandidateFile(file,", method_body(STORE, signature))
        map_loader = method_body(STORE, "public static List<CustomMapSave> LoadMaps(")
        self.assertIn("out bool loadComplete", STORE)
        self.assertIn("loadComplete = false;", map_loader)
        self.assertIn("if (maps.Count == 0 && createDefault && loadComplete)", map_loader)
        level_loader = method_body(STORE, "public static List<CustomLevelSave> LoadLevels(")
        self.assertIn("if (!IsSafeCandidateFile(file, levelsDirectory, legacyExtension))", level_loader)
        self.assertIn("loadComplete = false;", level_loader)
        self.assertIn("if (levels.Count == 0 && createDefault && loadComplete", level_loader)
        self.assertIn("HasReparsePointInPath(fullPath, true)", body)
        path_guard = method_body(STORE, "private static bool HasReparsePointInPath(")
        self.assertIn("FileAttributes.ReparsePoint", path_guard)
        self.assertIn("Path.GetDirectoryName(current)", path_guard)
        entry_guard = method_body(STORE, "private static bool HasDirectoryEntry(")
        self.assertIn("!Directory.Exists(directory))", entry_guard)
        self.assertIn("return false;", entry_guard)

    def test_custom_map_and_level_saves_use_existing_encryption_and_durable_writer(self):
        for signature, variable, directory in (
            ("public static bool SaveMap(", "map", "mapsDirectory"),
            ("public static bool SaveLevel(", "level", "levelsDirectory"),
        ):
            body = method_body(STORE, signature)
            self.assertIn(f"{variable} != null", body)
            self.assertIn(f"IsManagedWriteTarget({variable}.SavePath, {directory})", body)
            self.assertIn("ProfileStorageService.Encrypt(JsonUtility.ToJson(", body)
            self.assertIn("ProfileStorageService.TryWriteFile", body)

    def test_deletion_preserves_backup_first_canonical_last_order(self):
        body = method_body(STORE, "public static bool DeleteManagedFile(")
        candidates = ('file + ".bak"', 'legacyFile + ".bak"', "legacyFile,", "file }")
        positions = [body.index(item) for item in candidates]
        self.assertEqual(sorted(positions), positions)
        self.assertIn("if (File.Exists(candidates[i]))", body)
        self.assertIn("File.Delete(candidates[i])", body)

    def test_default_map_and_level_keep_existing_defaults_and_unique_legacy_suffixes(self):
        map_body = method_body(STORE, "public static bool CreateDefaultMap(")
        self.assertGreaterEqual(map_body.count("HasReparsePointInPath(mapsDirectory, false)"), 2)
        self.assertIn('MapBrief = "Un nuevo mapa personalizado"', map_body)
        self.assertIn("MapType.CustomYard", map_body)
        self.assertIn("VerticalNum = 5", map_body)
        self.assertIn("HorizontalNum = 9", map_body)
        self.assertIn("i < 45", map_body)
        self.assertIn("TileType.Grass", map_body)
        level_body = method_body(STORE, "public static bool CreateDefaultLevel(")
        self.assertGreaterEqual(level_body.count("HasReparsePointInPath(levelsDirectory, false)"), 2)
        self.assertIn('LvBrief = "Un nuevo nivel personalizado"', level_body)
        self.assertIn("LVType.Normal", level_body)
        self.assertIn("MapSeries.Yard", level_body)
        self.assertIn("MapType.FrontYard", level_body)
        self.assertIn("customMapFiles = new List<string> { string.Empty }", level_body)
        unique = method_body(STORE, "private static string GetUniquePath(")
        for suffix in ('name + ".config"', 'name + ".config.bak"', 'name + legacyExtension', 'name + legacyExtension + ".bak"'):
            self.assertIn(suffix, unique)
        self.assertIn("Path.GetFileNameWithoutExtension(path)", map_body)
        self.assertIn("Path.GetFileNameWithoutExtension(path)", level_body)
        self.assertIn("Directory.Exists(Path.Combine(directory, name + \".config.bak\"))", unique)
        self.assertIn("Directory.Exists(Path.Combine(directory, name + legacyExtension + \".bak\"))", unique)

    def test_loaders_keep_canonical_backup_legacy_recovery_order_and_model_normalization(self):
        for signature, model, key_field in (
            ("public static List<CustomMapSave> LoadMaps(", "CustomMapSave", "map.tileTypes"),
            ("public static List<CustomLevelSave> LoadLevels(", "CustomLevelSave", "level.mapTypes"),
        ):
            body = method_body(STORE, signature)
            ordered = (
                'Directory.GetFiles(' + ("mapsDirectory" if model == "CustomMapSave" else "levelsDirectory") + ', "*.config")',
                '"*.config.bak"',
                '"*" + legacyExtension',
                '"*" + legacyExtension + ".bak"',
            )
            positions = [body.index(item) for item in ordered]
            self.assertEqual(sorted(positions), positions)
            self.assertIn(f"MyTool.TryParseJson<{model}>", body)
            self.assertIn(f"{key_field} == null", body)
            self.assertIn("Path.ChangeExtension(source, \".config\")", body)
            self.assertIn("SavePath = canonical", body)

    def test_level_loader_exposes_incomplete_scan_for_fail_closed_reference_checks(self):
        body = method_body(STORE, "public static List<CustomLevelSave> LoadLevels(")
        self.assertIn("out bool loadComplete)", STORE)
        self.assertIn("loadComplete = false;", body)
        self.assertIn("if (!parsed || level == null)", body)
        self.assertIn("catch (Exception exception)", body)

    def test_editor_filesystem_validator_is_registered_and_isolated(self):
        self.assertIn("CustomContentStoreMigration.ValidateCurrentProject();", RUNNER)
        self.assertIn("Path.GetTempPath()", EDITOR_TEST)
        self.assertIn("Path.Combine(root, \"outside\")", EDITOR_TEST)
        self.assertIn("CustomContentStore.IsManagedFile(", EDITOR_TEST)
        self.assertIn("CustomContentStore.DeleteManagedFile(", EDITOR_TEST)
        self.assertIn("CreateJunction(levelsJunction, externalLevels)", EDITOR_TEST)
        self.assertIn("CustomContentStore.TryFindMapReference(", EDITOR_TEST)
        self.assertIn("Custom-level directory junction was treated as a complete scan.", EDITOR_TEST)
        self.assertIn("Custom-map directory junction was treated as a complete scan.", EDITOR_TEST)
        self.assertIn("Default map creation wrote through a directory junction.", EDITOR_TEST)
        self.assertIn("Default level creation wrote through a directory junction.", EDITOR_TEST)
        self.assertIn("dangling directory junction", EDITOR_TEST)
        self.assertIn("Default map creation recreated a dangling junction target", EDITOR_TEST)
        self.assertIn("Default level creation recreated a dangling junction target", EDITOR_TEST)
        self.assertIn("Map loader recreated a dangling junction target", EDITOR_TEST)
        self.assertIn("Level loader recreated a dangling junction target", EDITOR_TEST)
        self.assertIn("RemoveJunction(danglingJunction)", EDITOR_TEST)
        cleanup = method_body(EDITOR_TEST, "private static void RemoveJunction(")
        self.assertIn("process.ExitCode != 0", cleanup)
        self.assertIn("HasPathEntry(linkPath)", cleanup)
        self.assertIn("CreateFileSymlink(sidecarTempLink, sidecarTarget)", EDITOR_TEST)
        self.assertIn("CreateFileSymlink(sidecarBackupLink, sidecarTarget)", EDITOR_TEST)
        self.assertIn("Custom-map save followed a pre-existing temporary-file symlink", EDITOR_TEST)
        self.assertIn("Custom-map save accepted a pre-existing backup-file symlink", EDITOR_TEST)
        write_guard = method_body(STORE, "private static bool IsManagedWriteTarget(")
        self.assertIn('file + ".tmp"', write_guard)
        self.assertIn('file + ".bak"', write_guard)
        for collision in (
            '"newmap1.config"', '"newmap2.config.bak"',
            '"newmap3" + FixedInfo.FileExtension',
            '"newmap4" + FixedInfo.FileExtension + ".bak"',
            '"newlv1.config"', '"newlv2.config.bak"',
            '"newlv3" + FixedInfo.FileExtension',
            '"newlv4" + FixedInfo.FileExtension + ".bak"',
        ):
            self.assertIn(collision, EDITOR_TEST)
        self.assertIn("Directory.Delete(root, true)", EDITOR_TEST)
        self.assertIn("never touches the project's custom-content folder", EDITOR_TEST)

    def test_game_manager_keeps_root_selection_and_compatibility_facades(self):
        root = method_body(GAME_MANAGER, "private string GetCustomContentPath(string category)")
        self.assertIn("Application.persistentDataPath", root)
        self.assertIn('Path.Combine(root, "custom", category)', root)
        self.assertIn('CustomContentStore.SaveMap(map, GetCustomContentPath("maps"), keyChars)', GAME_MANAGER)
        self.assertIn('CustomContentStore.SaveLevel(level, GetCustomContentPath("levels"), keyChars)', GAME_MANAGER)
        self.assertIn("CustomContentStore.DeleteManagedFile(", GAME_MANAGER)
        self.assertNotIn("IsManagedCustomContentFile", GAME_MANAGER)


if __name__ == "__main__":
    unittest.main()
