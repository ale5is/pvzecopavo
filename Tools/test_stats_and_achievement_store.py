import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
GAME_MANAGER = (
    (ROOT / "Assets/Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
    + (ROOT / "Assets/Scripts/00_Core/GameManager.Startup.cs").read_text(encoding="utf-8")
    + (ROOT / "Assets/Scripts/00_Core/GameManager.Profile.cs").read_text(encoding="utf-8")
)
STORE = (ROOT / "Assets/Scripts/00_Core/StatsAndAchievementStore.cs").read_text(encoding="utf-8")
EDITOR_TEST = (ROOT / "Assets/Editor/StatsAndAchievementStoreMigration.cs").read_text(encoding="utf-8")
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


class StatsAndAchievementStoreTests(unittest.TestCase):
    def test_store_imports_system_for_legacy_marker_timestamp(self):
        self.assertIn("using System;", STORE.splitlines()[:6])

    def test_store_is_independent_of_gameplay_and_presentation_singletons(self):
        self.assertIn("public static class StatsAndAchievementStore", STORE)
        for forbidden in (
            "GameManager.Instance", "UIManager.Instance", "AcvmentManager.Instance",
            "StatsRecorder.", "MonoBehaviour", "SceneManager.",
        ):
            with self.subTest(forbidden=forbidden):
                self.assertNotIn(forbidden, STORE)

    def test_load_checks_canonical_backup_and_both_legacy_candidates_in_order(self):
        body = method_body(STORE, "public static StatsAndAcvSave Load(")
        candidates = (
            "canonicalFile,",
            'canonicalFile + ".bak",',
            "legacyFile,",
            'legacyFile + ".bak"',
        )
        candidates_start = body.index("string[] candidates")
        candidates_end = body.index("if (preferUpdatedLegacyMain)", candidates_start)
        candidate_block = body[candidates_start:candidates_end]
        positions = [candidate_block.index(candidate) for candidate in candidates]
        self.assertEqual(sorted(positions), positions)
        self.assertIn("stats.OtherStats == null || stats.OtherStats.Count == 0", body)
        self.assertIn("stats.OverAcvNum == null || stats.OverAcvNum.Count == 0", body)
        self.assertIn("if (i > 0 || preferUpdatedLegacyMain || preferUpdatedLegacyBackup)", body)
        self.assertIn("bool savedCanonical = Save(", body)
        self.assertIn('"Migrated statistics and achievements"', body)
        self.assertIn("if (savedCanonical && (i > 0 || preferUpdatedLegacyMain || preferUpdatedLegacyBackup))", body)
        self.assertIn("File.Exists(legacyBackupMigrationMarker)", body)
        self.assertIn("TryReadV2Marker(\n                legacyBackupMigrationMarker", body)
        marker_reader = method_body(STORE, "private static bool TryReadV2Marker(")
        self.assertIn("markerFile + \".bak\"", marker_reader)
        legacy_marker_reader = method_body(STORE, "private static bool TryReadLegacyMarkerTimestamp(")
        self.assertIn("markerFile + \".bak\"", legacy_marker_reader)
        self.assertIn("Could not verify legacy statistics snapshot", body)
        self.assertIn("!string.Equals(currentLegacyHash, migratedLegacyHash", body)
        self.assertIn("string.Equals(migratedLegacyHash, migratedCanonicalHash", body)
        self.assertIn("if (preferUpdatedLegacyMain)", body)
        self.assertIn("legacyBackupChanged", body)
        self.assertIn("bool legacyChanged = false;", body)
        self.assertIn("bool legacyBackupChanged = false;", body)
        self.assertIn("legacyChanged = legacyHashAvailable", body)
        self.assertIn("legacyBackupChanged = legacyBackupHashAvailable", body)
        self.assertIn("candidates = legacyChanged", body)
        self.assertIn("!allowLegacyMainFallback && !legacyChanged", body)
        self.assertIn("!preferUpdatedLegacyBackup && !legacyBackupChanged", body)
        fallback_start = body.index("else if (allowLegacyMainFallback)")
        fallback_end = body.index("else if (legacyChanged && legacyBackupChanged)", fallback_start)
        fallback_block = body[fallback_start:fallback_end]
        fallback_candidates = (
            "canonicalFile,",
            'canonicalFile + ".bak",',
            "legacyFile,",
            'legacyFile + ".bak"',
        )
        fallback_positions = [fallback_block.index(candidate) for candidate in fallback_candidates]
        self.assertEqual(sorted(fallback_positions), fallback_positions)
        self.assertIn("currentLegacyBackupHash", body)
        self.assertIn("if (preferUpdatedLegacyMain && preferUpdatedLegacyBackup)", body)
        self.assertIn("out string validMarkerPath", STORE)
        self.assertIn("validMarkerPath = candidates[i]", marker_reader)
        self.assertIn("legacyBackupTime > legacyMainTime", body)
        self.assertIn("allowLegacyMainFallback = true", body)
        self.assertIn("(isLegacyBackupCandidate && !preferUpdatedLegacyBackup && !legacyBackupChanged)", body)
        self.assertIn("(isLegacyMainCandidate && skipLegacyMain)", body)
        self.assertIn('BuildV2Marker(ComputeFileHash(legacyFile), ComputeFileHash(canonicalFile))', body)
        self.assertIn('File.Delete(legacyFile + ".bak")', body)

    def test_store_uses_managed_profile_validation_encryption_and_shared_writer(self):
        load = method_body(STORE, "public static StatsAndAcvSave Load(")
        save = method_body(STORE, "public static bool Save(")
        self.assertIn("ProfileStorageService.IsValidProfileDirectory(profileDirectory, saveRoot)", load)
        self.assertIn("ProfileStorageService.IsValidProfileDirectory(profileDirectory, saveRoot)", save)
        self.assertIn("ProfileStorageService.Decrypt(File.ReadAllText(candidate), keyChars)", load)
        self.assertIn("ProfileStorageService.Encrypt(JsonUtility.ToJson(stats), keyChars)", save)
        self.assertIn("ProfileStorageService.TryWriteFile", save)
        self.assertIn("BuildV2Marker(legacyHash, ComputeFileHash(file))", save)
        self.assertIn("ProfileStorageService.TryWriteFile(", save)
        self.assertIn("File.Exists(marker + \".bak\")", save)
        self.assertIn("canonicalStillMatchesMarker", save)
        self.assertIn("if (canonicalStillMatchesMarker)", save)
        self.assertIn("TryWriteMigrationMarker(", save)
        marker_writer = method_body(STORE, "private static bool TryWriteMigrationMarker(")
        self.assertIn("validMarkerPath", marker_writer)
        self.assertIn("File.Copy(validMarkerPath, markerFile, true)", marker_writer)

    def test_game_manager_retains_profile_and_achievement_orchestration_facades(self):
        load = method_body(GAME_MANAGER, "private void LoadStatsAndAchievements(")
        save = method_body(GAME_MANAGER, "public void SaveSAInfo(")
        invalid_path = load.index("if (!IsValidProfileDirectory(lastSavePath))")
        store_load = load.index("StatsAndAchievementStore.Load(lastSavePath, SavePath, keyChars)")
        ensure_capacity = load.index("StatsRecorder.EnsureStatsCapacity()")
        load_achievements = load.index("AcvmentManager.Instance.LoadAcvSave()")
        award = load.index("AcvmentManager.Instance.GetAchievement(")
        self.assertLess(invalid_path, store_load)
        self.assertLess(ensure_capacity, store_load)
        self.assertLess(load_achievements, award)
        self.assertIn("StatsAndAchievementStore.Save(lastSavePath, SavePath, StatsAcvSave, keyChars)", save)

    def test_editor_validator_covers_recovery_and_is_registered(self):
        for case in (
            "Canonical statistics save failed.",
            "Backup statistics recovery failed.",
            "Corrupt canonical and backup did not fall back to legacy statistics.",
            "Legacy statistics filename recovery failed.",
            "Legacy statistics backup recovery failed.",
            "Legacy backup migration marker was not written before cleanup.",
            "Marker-protected legacy statistics backup resurrected stale values after canonical corruption.",
            "Legacy migration marker did not store both legacy and canonical content hashes.",
            "Marker-backup recovery did not preserve the matching legacy snapshot.",
            "New legacy backup created by a downgraded app was ignored by marker v2.",
            "A corrupt newer marker hid a valid older marker backup from downgrade recovery.",
            "Valid marker backup was not restored before replacing the corrupt primary.",
            "A stale legacy backup matching the migration baseline overrode a changed legacy main file.",
            "A changed legacy backup with a marker timestamp tie was ignored.",
            "Legacy main did not win an equal-timestamp tie when both legacy candidates changed.",
            "A strictly newer changed legacy backup did not win when both legacy candidates changed.",
            "A corrupt preferred legacy backup prevented fallback to the changed valid legacy main file.",
            "A changed legacy backup was not recovered when the legacy main file was missing.",
            "Canonical save with only a migration-marker backup failed.",
            "Save discarded the migration baseline when only the marker backup existed.",
            "Statistics written by an older version were ignored after upgrading again.",
            "Upgrade did not migrate newer legacy statistics back to the canonical file.",
            "Newer legacy backup written by an older version was ignored during marker upgrade.",
            "Older legacy main file won over a newer legacy backup after downgrade.",
            "Empty canonical statistics did not fall back to the populated backup.",
            "All-empty statistics candidates did not return an empty save.",
            "Statistics store wrote outside the managed profile root.",
            "Statistics store accepted a null save object.",
        ):
            with self.subTest(case=case):
                self.assertIn(case, EDITOR_TEST)
        self.assertIn("StatsAndAchievementStoreMigration.ValidateCurrentProject();", RUNNER)


if __name__ == "__main__":
    unittest.main()
