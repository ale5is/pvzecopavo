"""Load the complete SkyManager partial type for source-contract tests."""
from pathlib import Path


def read_sky_manager_source(root: Path) -> str:
    world = root / "Assets/Scripts/01_Gameplay/World"
    paths = [world / "SkyManager.cs", *sorted(world.glob("SkyManager.*.cs"))]
    return "\n".join(path.read_text(encoding="utf-8") for path in paths if path.is_file())
