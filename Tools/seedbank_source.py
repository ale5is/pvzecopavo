"""Load the complete SeedBank partial type for source-contract tests."""
from pathlib import Path

def read_seed_bank_source(root: Path) -> str:
    ui = root / "Assets/Scripts/05_UI"
    paths = [ui / "SeedBank.cs", *sorted(ui.glob("SeedBank.*.cs"))]
    return "\n".join(path.read_text(encoding="utf-8") for path in paths if path.is_file())
