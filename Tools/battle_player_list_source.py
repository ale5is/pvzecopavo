"""Read BattlePlayerList as its compiled partial type for source-level guards."""

from pathlib import Path


def read_battle_player_list_source(root: Path) -> str:
    multiplayer = root / "Assets/Scripts/03_Multiplayer"
    main = multiplayer / "BattlePlayerList.cs"
    partials = sorted(multiplayer.glob("BattlePlayerList.*.cs"))
    return "\n".join(path.read_text(encoding="utf-8") for path in [main, *partials])
