"""Read OnlineSeedBank as one compiled partial component for source contracts."""

from pathlib import Path


def read_online_seed_bank_source(root: Path) -> str:
    directory = root / "Assets/Scripts/03_Multiplayer"
    main = directory / "OnlineSeedBank.cs"
    partials = sorted(directory.glob("OnlineSeedBank.*.cs"))
    return "\n".join(path.read_text(encoding="utf-8") for path in [main, *partials])
