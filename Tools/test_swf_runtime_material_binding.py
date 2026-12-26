#!/usr/bin/env python3
"""Guard the FlashTools baked-frame mesh/material binding contract."""
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Assets/Scripts/07_Framework/FTRuntime/SwfClip.cs"


class SwfRuntimeMaterialBindingTests(unittest.TestCase):
    def test_baked_frame_assigns_its_materials_and_clears_them_without_frame(self):
        source = SOURCE.read_text(encoding="utf-8")
        start = source.index("internal void Internal_UpdateMesh()")
        opening = source.index("{", start)
        depth = 0
        closing = -1
        for index in range(opening, len(source)):
            if source[index] == "{":
                depth += 1
            elif source[index] == "}":
                depth -= 1
                if depth == 0:
                    closing = index
                    break
        self.assertGreater(closing, opening, "Internal_UpdateMesh body is incomplete")
        body = source[opening:closing + 1]

        self.assertIn(
            "_meshFilter.sharedMesh = currentBakedFrame.CachedMesh;",
            body,
        )
        self.assertIn(
            "_meshRenderer.sharedMaterials = currentBakedFrame.Materials ?? Array.Empty<Material>();",
            body,
        )
        self.assertIn("_meshFilter.sharedMesh = null;", body)
        self.assertIn("_meshRenderer.sharedMaterials = Array.Empty<Material>();", body)


if __name__ == "__main__":
    unittest.main()
