#!/usr/bin/env python3
"""Guard the filesystem-only Windows legacy storage migration service."""
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]
GAME_MANAGER = ROOT / "Assets/Scripts/00_Core/GameManager.cs"
PROFILE_STORAGE = ROOT / "Assets/Scripts/00_Core/ProfileStorageService.cs"
MIGRATOR = ROOT / "Assets/Scripts/00_Core/LegacyWindowsStorageMigrator.cs"
RUNNER = ROOT / "Assets/Editor/ProjectAuditRunner.cs"
ACL_TEST = ROOT / "Tools/test_windows_storage_acl.ps1"
INTERRUPTION_TEST = ROOT / "Tools/test_windows_storage_interruption.ps1"
PLAYER_INTERRUPTION_TEST = ROOT / "Tools/test_windows_player_storage_interruption.ps1"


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
        cls.game_manager = (
            GAME_MANAGER.read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/00_Core/GameManager.Startup.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/00_Core/GameManager.CustomContent.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/00_Core/GameManager.Profile.cs").read_text(encoding="utf-8")
        )
        cls.profile_storage = PROFILE_STORAGE.read_text(encoding="utf-8")
        cls.migrator = MIGRATOR.read_text(encoding="utf-8")
        cls.runner = RUNNER.read_text(encoding="utf-8")

    def test_windows_player_uses_persistent_storage_for_saves_and_custom_content(self):
        self.assertIn("Application.platform == RuntimePlatform.WindowsPlayer", self.game_manager)
        save_root = self.game_manager[self.game_manager.index("private string SaveRootPath"):self.game_manager.index("private string GetCustomContentPath")]
        custom_root = method_body(self.game_manager, "private string GetCustomContentPath(")
        self.assertIn("IsMobilePlatform || IsWindowsPlayer", save_root)
        self.assertIn("Application.persistentDataPath", save_root)
        self.assertIn("IsMobilePlatform || IsWindowsPlayer", custom_root)
        self.assertIn("Application.persistentDataPath", custom_root)

    def test_game_manager_delegates_copy_first_migration_to_filesystem_service(self):
        wrapper = method_body(self.game_manager, "private void MigrateLegacyWindowsStorage(")
        migration = method_body(self.migrator, "public static MigrationResult Migrate(")
        self.assertIn("LegacyWindowsStorageMigrator.Migrate", wrapper)
        self.assertIn('Path.Combine(legacyRoot, "saves")', migration)
        self.assertIn('Path.Combine(legacyRoot, "custom")', migration)
        self.assertIn("CopyDirectory(", migration)
        self.assertIn("Original files were retained", self.migrator)
        self.assertNotIn("Directory.Delete", self.migrator)

    def test_conflicting_legacy_files_are_preserved_without_overwriting_destination(self):
        body = method_body(self.migrator, "private static void CopyFilePreservingConflicts(")
        self.assertIn("FilesAreIdentical(source, destination)", body)
        self.assertIn('destination + ".legacy-conflict"', body)
        self.assertIn("CopyFileAtomically(source, conflictCopy)", body)
        self.assertIn("RecordConflict", body)
        self.assertNotIn("File.Delete", body)
        self.assertNotIn("File.Replace", body)

    def test_legacy_file_copy_is_verified_and_uses_unique_same_volume_temp(self):
        body = method_body(self.migrator, "private static void CopyFileAtomically(")
        self.assertIn('".legacy-migration-"', body)
        self.assertIn('".tmp"', body)
        self.assertIn("Guid.NewGuid()", body)
        self.assertIn("FileMode.CreateNew", body)
        self.assertIn("output.Flush(true)", body)
        self.assertLess(body.index("FilesAreIdentical(source, temporaryPath)"), body.index("File.Move(temporaryPath, destination)"))
        self.assertIn("FilesAreIdentical(source, destination)", body)

    def test_legacy_last_profile_path_is_mapped_to_migrated_profile(self):
        body = method_body(self.game_manager, "private string ResolveSavedProfilePath(")
        self.assertIn("ProfileStorageService.ResolveSavedProfilePath(", body)
        self.assertIn("GetLegacyWindowsInstallRoot()", body)
        resolver = method_body(self.profile_storage, "public static string ResolveSavedProfilePath(")
        self.assertIn("IsValidProfileDirectory(savedPath, saveRoot)", resolver)
        self.assertIn("Path.GetFileName(fullPath)", resolver)
        self.assertIn('Path.Combine(legacyInstallRoot, "saves")', resolver)
        self.assertIn("IsValidProfileDirectory(migratedProfile, saveRoot)", resolver)

    def test_startup_migrates_before_selecting_the_new_save_root(self):
        awake = method_body(self.game_manager, "private void Awake()")
        self.assertLess(awake.index("MigrateLegacyWindowsStorage();"), awake.index("SavePath = SaveRootPath;"))

    def test_migration_refuses_reparse_points_and_serializes_multiple_processes(self):
        copy_directory = method_body(self.migrator, "private static bool CopyDirectory(")
        self.assertIn("IsReparsePoint(sourceDirectory)", copy_directory)
        self.assertIn("IsReparsePoint(destinationDirectory)", copy_directory)
        self.assertIn("IsReparsePoint(sourceFile)", copy_directory)
        self.assertIn("FileAttributes.ReparsePoint", self.migrator)
        ancestor_check = method_body(self.migrator, "private static string FindReparsePointInPath(")
        self.assertIn("Directory.GetParent(current)", ancestor_check)
        self.assertIn("File.GetAttributes(current)", ancestor_check)
        conflict_copy = method_body(self.migrator, "private static void CopyFilePreservingConflicts(")
        self.assertIn("IsReparsePoint(destination)", conflict_copy)
        self.assertIn("legacy directory junction/symlink", copy_directory)
        self.assertIn("destination junction/symlink", copy_directory)
        migration = method_body(self.migrator, "public static MigrationResult Migrate(")
        self.assertIn("FindReparsePointInPath(legacyRoot)", migration)
        self.assertIn("FindReparsePointInPath(persistentRoot)", migration)
        self.assertIn('".legacy-migration.lock"', migration)
        self.assertIn("FileShare.None", migration)

    def test_incomplete_migration_blocks_profile_startup_and_is_retryable(self):
        migration = method_body(self.migrator, "public static MigrationResult Migrate(")
        startup = method_body(self.game_manager, "private IEnumerator InitializeStartup()")
        self.assertIn("legacy-migration-incomplete.txt", migration)
        self.assertIn("legacy-migration-complete.txt", migration)
        self.assertIn("if (File.Exists(incompleteMarker))", migration)
        self.assertIn("if (!legacyStorageMigrationReady)", startup)
        self.assertLess(startup.index("if (!legacyStorageMigrationReady)"), startup.index("LoadSetting()"))

    def test_conflict_manifest_deduplicates_existing_source_destination_pairs(self):
        body = method_body(self.migrator, "private static bool RecordConflict(")
        self.assertIn("File.ReadAllLines(manifest)", body)
        self.assertIn("EndsWith(suffix, StringComparison.OrdinalIgnoreCase)", body)
        self.assertIn("return true", body)
        self.assertIn("return false", body)

    def test_persistent_root_is_checked_and_markers_are_consistent(self):
        migration = method_body(self.migrator, "public static MigrationResult Migrate(")
        self.assertLess(migration.index("FindReparsePointInPath(persistentRoot)"), migration.index("Directory.CreateDirectory(persistentRoot)"))
        self.assertIn("FindReparsePointInPath(legacyRoot)", migration)
        self.assertIn("File.Delete(completeMarker)", migration)
        self.assertIn("File.Delete(incompleteMarker)", migration)

    def test_editor_executes_real_filesystem_migration_edge_cases(self):
        body = method_body(self.runner, "private static void AuditWindowsStorageMigrationService(")
        for case in (
            "copy verifies saves/custom and preserves source",
            "conflicts are preserved and manifest is idempotent",
            "incomplete migration can retry to complete without losing source",
            "interrupted orphan temp is retained while retry uses unique temp",
            "exclusive lock prevents concurrent migration",
            "directory junction is rejected without following target",
            "legacy root ancestor junction is rejected before copying",
            "persistent root ancestor junction is rejected before creating destination",
        ):
            with self.subTest(case=case):
                self.assertIn(case, body)
        self.assertIn("mklink /J", body)
        self.assertIn("windowsMigrationTestFailures > 0", self.runner)

    def test_windows_acl_probe_checks_read_and_write_denials_without_losing_sources(self):
        source = ACL_TEST.read_text(encoding="utf-8")
        self.assertIn("Set-DenyRule $legacySaves 'RX'", source)
        self.assertIn("Set-DenyRule $persistentWriteDenied 'W'", source)
        self.assertIn("legacy-migration-incomplete.txt", source)
        self.assertIn("readSourcePreserved", source)
        self.assertIn("writeSourcePreserved", source)
        self.assertIn("Remove-DenyRule", source)
        self.assertIn("$env:ProgramFiles", source)
        self.assertIn("Program Files legacy install data migrates", source)

    def test_process_interruption_harness_kills_before_atomic_rename_and_retries(self):
        source = INTERRUPTION_TEST.read_text(encoding="utf-8")
        self.assertIn("Stop-Process -Id $child.Id -Force", source)
        self.assertIn("CopyFileAtomically final rename", source)
        self.assertIn("legacy-migration-complete.txt", source)
        self.assertIn("legacy-migration-incomplete.txt", source)
        self.assertIn("Retry migration result", source)
        self.assertIn("orphan temp survived", source)

    def test_real_player_interruption_harness_uses_isolated_identity_and_verifies_recovery(self):
        source = PLAYER_INTERRUPTION_TEST.read_text(encoding="utf-8")
        self.assertIn("[string]$CompanyName", source)
        self.assertIn("[string]$ProductName", source)
        self.assertIn("globalgamemanagers", source)
        self.assertIn("AppData\\LocalLow", source)
        self.assertIn("$env:ProgramFiles", source)
        self.assertIn("Stop-Process -Id $firstProcess.Id -Force", source)
        self.assertIn("Stop-Process -Id $secondProcess.Id -Force", source)
        self.assertIn("legacy-migration-complete.txt", source)
        self.assertIn("legacy-migration-incomplete.txt", source)
        self.assertIn("Get-FileHash", source)
        self.assertIn("interruptedTemporary", source)
        self.assertIn("$success -and", source)


if __name__ == "__main__":
    unittest.main()
