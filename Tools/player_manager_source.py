"""Read PlayerManager as one compiled partial component for source contracts."""

from pathlib import Path


def read_player_manager_source(root: Path) -> str:
    directory = root / "Assets/Scripts/03_Multiplayer"
    main = directory / "PlayerManager.cs"
    partials = sorted(directory.glob("PlayerManager.*.cs"))
    return "\n".join(path.read_text(encoding="utf-8") for path in [main, *partials])
