"""Load the complete CreatePanel partial type for source-contract tests."""
from pathlib import Path


def read_create_panel_source(root: Path) -> str:
    ui = root / "Assets/Scripts/05_UI"
    paths = [ui / "CreatePanel.cs", *sorted(ui.glob("CreatePanel.*.cs"))]
    return "\n".join(path.read_text(encoding="utf-8") for path in paths if path.is_file())
