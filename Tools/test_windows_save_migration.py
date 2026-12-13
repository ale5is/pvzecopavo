#!/usr/bin/env python3
"""Guard the Windows protected-install save migration contract."""
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]
GAME_MANAGER = ROOT / "Assets/Scripts/00_Core/GameManager.cs"


def method_body(source: str, signature: str) -> str:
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
    raise AssertionError(f"Unclosed method body: {signature}")


class WindowsSaveMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source = GAME_MANAGER.read_text(encoding="utf-8")

    def test_windows_player_uses_persistent_storage_for_saves_and_custom_content(self):
        self.assertIn("Application.platform == RuntimePlatform.WindowsPlayer", self.source)
        save_root = self.source[self.source.index("private string SaveRootPath"):self.source.index("private string GetCustomContentPath")]
        custom_root = method_body(self.source, "private string GetCustomContentPath(")
        self.assertIn("IsMobilePlatform || IsWindowsPlayer", save_root)
        self.assertIn("Application.persistentDataPath", save_root)
        self.assertIn("IsMobilePlatform || IsWindowsPlayer", custom_root)
        self.assertIn("Application.persistentDataPath", custom_root)

    def test_migration_copies_legacy_roots_without_deleting_originals(self):
        body = method_body(self.source, "private void MigrateLegacyWindowsStorage()")
        self.assertIn("if (!IsWindowsPlayer)", body)
        self.assertIn('string legacySaves = Path.Combine(legacyRoot, "saves")', body)
        self.assertIn('string legacyCustom = Path.Combine(legacyRoot, "custom")', body)
        self.assertIn("CopyLegacyDirectoryPreservingConflicts", body)
        self.assertNotRegex(body, r"File\.Delete\((?:source|legacy)")
        self.assertNotIn("Directory.Delete", body)
        self.assertIn("Copy, never move or delete", body)

    def test_conflicting_legacy_files_are_preserved_without_overwriting_destination(self):
        body = method_body(self.source, "private void CopyLegacyFilePreservingConflicts(")
        self.assertIn("FilesAreIdentical(source, destination)", body)
        self.assertIn('destination + ".legacy-conflict"', body)
        self.assertIn("CopyLegacyFileAtomically(source, conflictCopy)", body)
        self.assertIn("RecordLegacyMigrationConflict", body)
        self.assertNotIn("File.Delete", body)
        self.assertNotIn("File.Replace", body)

    def test_legacy_file_copy_is_verified_and_atomically_renamed_from_same_volume_temp(self):
        body = method_body(self.source, "private void CopyLegacyFileAtomically(")
        self.assertIn('".legacy-migration-"', body)
        self.assertIn('".tmp"', body)
        self.assertIn("Guid.NewGuid()", body)
        self.assertIn("FileMode.CreateNew", body)
        self.assertIn("output.Flush(true)", body)
        self.assertLess(body.index("FilesAreIdentical(source, temporaryPath)"), body.index("File.Move(temporaryPath, destination)"))
        self.assertIn("FilesAreIdentical(source, destination)", body)

    def test_legacy_last_profile_path_is_mapped_to_migrated_profile(self):
        body = method_body(self.source, "private string ResolveSavedProfilePath(")
        self.assertIn("IsValidProfileDirectory(savedPath)", body)
        self.assertIn("GetLegacyWindowsInstallRoot()", body)
        self.assertIn("Path.GetFileName(fullPath)", body)
        self.assertIn("Path.Combine(SavePath", body)
        self.assertIn("IsValidProfileDirectory(migratedProfile)", body)

    def test_startup_migrates_before_selecting_the_new_save_root(self):
        awake = method_body(self.source, "private void Awake()")
        self.assertLess(awake.index("MigrateLegacyWindowsStorage();"), awake.index("SavePath = SaveRootPath;"))

    def test_migration_refuses_reparse_points_and_serializes_multiple_processes(self):
        copy_directory = method_body(self.source, "private bool CopyLegacyDirectoryPreservingConflicts(")
        self.assertIn("FileAttributes.ReparsePoint", copy_directory)
        self.assertIn("Refusing to follow a legacy file symlink", copy_directory)
        self.assertIn("Refusing to follow a legacy directory junction/symlink", copy_directory)
        self.assertIn("Refusing to migrate into a destination junction/symlink", copy_directory)
        migration = method_body(self.source, "private void MigrateLegacyWindowsStorage()")
        self.assertIn('".legacy-migration.lock"', migration)
        self.assertIn("FileShare.None", migration)

    def test_incomplete_migration_blocks_profile_startup(self):
        migration = method_body(self.source, "private void MigrateLegacyWindowsStorage()")
        startup = method_body(self.source, "private IEnumerator InitializeStartup()")
        self.assertIn("legacyStorageMigrationReady = false", migration)
        self.assertIn("legacy-migration-incomplete.txt", migration)
        self.assertIn("if (!legacyStorageMigrationReady)", startup)
        self.assertLess(startup.index("if (!legacyStorageMigrationReady)"), startup.index("LoadSetting()"))

    def test_conflict_manifest_deduplicates_existing_source_destination_pairs(self):
        body = method_body(self.source, "private bool RecordLegacyMigrationConflict(")
        self.assertIn("File.ReadAllLines(manifest)", body)
        self.assertIn("EndsWith(suffix, StringComparison.OrdinalIgnoreCase)", body)
        self.assertIn("return true", body)
        self.assertIn("return false", body)

    def test_persistent_root_is_checked_and_migration_completion_is_recorded(self):
        migration = method_body(self.source, "private void MigrateLegacyWindowsStorage()")
        self.assertIn("File.GetAttributes(persistentRoot)", migration)
        self.assertIn("legacy-migration-complete.txt", migration)
        self.assertIn("legacy-migration-incomplete.txt", migration)
        self.assertIn("File.Delete(completedMarker)", migration)


if __name__ == "__main__":
    unittest.main()
