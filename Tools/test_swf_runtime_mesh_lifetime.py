#!/usr/bin/env python3
"""Guard ownership and cleanup of generated FTRuntime frame meshes."""
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Assets/Scripts/07_Framework/FTRuntime/SwfClipAsset.cs"
RUNNER = ROOT / "Assets/Editor/ProjectAuditRunner.cs"


class SwfRuntimeMeshLifetimeTests(unittest.TestCase):
    def test_cached_mesh_is_released_when_its_scriptable_asset_is_destroyed(self):
        source = SOURCE.read_text(encoding="utf-8")
        self.assertIn("public void ReleaseCachedMesh()", source)
        release_start = source.index("public void ReleaseCachedMesh()")
        release_end = source.index("public Frame()", release_start)
        release = source[release_start:release_end]
        self.assertIn("Object.Destroy(_cachedMesh)", release)
        self.assertIn("Object.DestroyImmediate(_cachedMesh)", release)
        self.assertIn("_cachedMesh = null;", release)

        destroy_start = source.index("private void OnDestroy()")
        destroy = source[destroy_start:]
        self.assertIn("foreach (Sequence sequence in Sequences)", destroy)
        self.assertIn("foreach (Frame frame in sequence.Frames)", destroy)
        self.assertIn("frame?.ReleaseCachedMesh();", destroy)

    def test_unity_editor_audit_exercises_actual_mesh_destruction(self):
        runner = RUNNER.read_text(encoding="utf-8")
        self.assertIn("AuditSwfRuntimeMeshCleanup();", runner)
        self.assertIn("frame.CachedMesh", runner)
        self.assertIn("DestroyImmediate(asset)", runner)
        self.assertIn("generated frame mesh", runner)


if __name__ == "__main__":
    unittest.main()
