from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
EDITOR = ROOT / "Assets" / "Editor"


def method_body(source: str, method_name: str) -> str:
    match = re.search(r"public\s+static\s+void\s+" + re.escape(method_name) + r"\s*\(\)", source)
    if match is None:
        raise AssertionError(f"Missing public static method {method_name}()")
    opening = source.find("{", match.end())
    if opening < 0:
        raise AssertionError(f"Missing method body for {method_name}()")
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening:index + 1]
    raise AssertionError(f"Unterminated method body for {method_name}()")


class ProjectAuditValidatorsReadOnlyTests(unittest.TestCase):
    def test_project_audit_scene_validators_never_save_open_scenes(self):
        runner = (EDITOR / "ProjectAuditRunner.cs").read_text(encoding="utf-8")
        names = re.findall(r"Pavo\.EditorAudit\.(\w+)\.ValidateCurrentProject\(\);", runner)
        self.assertTrue(names, "ProjectAuditRunner must expose its registered scene validators")
        for name in names:
            with self.subTest(validator=name):
                source = (EDITOR / f"{name}.cs").read_text(encoding="utf-8")
                body = method_body(source, "ValidateCurrentProject")
                self.assertNotIn("EditorSceneManager.SaveScene(", body)

    def test_unity_scene_assets_are_kept_lf_on_windows(self):
        attributes = (ROOT / ".gitattributes").read_text(encoding="utf-8")
        self.assertIn("*.unity text eol=lf", attributes.splitlines())


if __name__ == "__main__":
    unittest.main()
