import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
GAME_MANAGER = (
    (ROOT / "Assets/Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
    + (ROOT / "Assets/Scripts/00_Core/GameManager.Profile.cs").read_text(encoding="utf-8")
)
SERVICE = (ROOT / "Assets/Scripts/00_Core/ProfileStorageService.cs").read_text(encoding="utf-8")
EDITOR_TEST = (ROOT / "Assets/Editor/ProfileStorageServiceMigration.cs").read_text(encoding="utf-8")
RUNNER = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")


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


class ProfileStorageServiceTests(unittest.TestCase):
    def test_game_manager_keeps_compatible_profile_facades(self):
        wrappers = (
            ("private bool TryWriteSaveFile(", "ProfileStorageService.TryWriteFile(path, contents, context)"),
            ("public bool SaveUserProfile(", "ProfileStorageService.SaveUserProfile(save, profileDirectory, SavePath, keyChars)"),
            ("public bool TryReadUserProfile(", "ProfileStorageService.TryReadUserProfile(profileDirectory, SavePath, keyChars, out save)"),
            ("public static string Encrypt(", "ProfileStorageService.Encrypt(data, keyChars)"),
            ("public static string Decrypt(", "ProfileStorageService.Decrypt(data, keyChars)"),
            ("private bool IsValidProfileDirectory(", "ProfileStorageService.IsValidProfileDirectory(path, SavePath)"),
        )
        for signature, delegate in wrappers:
            with self.subTest(signature=signature):
                self.assertIn(delegate, method_body(GAME_MANAGER, signature))
        self.assertIn("public const string PlayerSaveFileName = ProfileStorageService.PlayerSaveFileName;", GAME_MANAGER)

    def test_storage_service_has_no_scene_ui_or_singleton_dependency(self):
        for forbidden in (
            "GameManager.Instance", "UIManager.Instance", "SeedBank.Instance",
            "SkyManager.Instance", "CameraControl.Instance", "MonoBehaviour",
        ):
            with self.subTest(forbidden=forbidden):
                self.assertNotIn(forbidden, SERVICE)

    def test_atomic_writer_preserves_replace_fallback_and_recovery_contract(self):
        body = method_body(SERVICE, "public static bool TryWriteFile(")
        for token in ("File.Replace", "File.Copy", "File.Delete", "File.Move", 'path + ".tmp"', 'path + ".bak"'):
            with self.subTest(token=token):
                self.assertIn(token, body)
        self.assertLess(body.index("File.WriteAllText(temporaryPath"), body.index("File.Replace("))

    def test_profile_validation_is_restricted_to_a_direct_managed_child(self):
        body = method_body(SERVICE, "public static bool IsValidProfileDirectory(")
        self.assertIn("Path.GetDirectoryName(profilePath)", body)
        self.assertIn("normalizedRoot", body)
        self.assertIn("Directory.Exists(profilePath)", body)
        self.assertIn("StringComparison.OrdinalIgnoreCase", body)

    def test_saved_profile_path_resolution_is_owned_by_storage_service(self):
        wrapper = method_body(GAME_MANAGER, "private string ResolveSavedProfilePath(")
        self.assertIn("ProfileStorageService.ResolveSavedProfilePath(", wrapper)
        resolver = method_body(SERVICE, "public static string ResolveSavedProfilePath(")
        self.assertIn("IsValidProfileDirectory(savedPath, saveRoot)", resolver)
        self.assertIn('Path.Combine(legacyInstallRoot, "saves")', resolver)
        self.assertIn("StringComparison.OrdinalIgnoreCase", resolver)
        self.assertIn("Path.GetFileName(fullPath)", resolver)
        self.assertIn("IsValidProfileDirectory(migratedProfile, saveRoot)", resolver)

    def test_profile_recovery_checks_canonical_backup_and_legacy_names(self):
        body = method_body(SERVICE, "public static bool TryReadUserProfile(")
        self.assertIn("canonicalFile + \".bak\"", body)
        self.assertIn("legacyFile", body)
        self.assertIn("legacyFile + \".bak\"", body)
        self.assertIn("SaveUserProfile(parsed, profileDirectory, saveRoot, keyChars)", body)
        self.assertIn("string.IsNullOrWhiteSpace(parsed.playerName)", body)

    def test_editor_runs_real_temp_filesystem_integration_cases(self):
        for case in (
            "Canonical profile save failed.",
            "Backup profile recovery failed.",
            "Legacy profile filename recovery failed.",
            "Profile storage accepted a directory outside the managed save root.",
            "Profile encryption/decryption round-trip failed.",
            "Legacy Windows profile path did not map to the migrated save root.",
            "Legacy Windows profile resolver accepted a path outside the legacy saves root.",
        ):
            with self.subTest(case=case):
                self.assertIn(case, EDITOR_TEST)
        self.assertIn("ProfileStorageServiceMigration.ValidateCurrentProject();", RUNNER)


if __name__ == "__main__":
    unittest.main()
