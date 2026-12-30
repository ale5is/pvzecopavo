"""Read MapManager as its compiled partial type for source-level guards."""

from pathlib import Path


def read_map_manager_source(root: Path) -> str:
    world = root / "Assets/Scripts/01_Gameplay/World"
    main = world / "MapManager.cs"
    partials = sorted(world.glob("MapManager.*.cs"))
    return "\n".join(path.read_text(encoding="utf-8") for path in [main, *partials])
