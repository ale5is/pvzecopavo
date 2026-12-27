"""Load the complete PlantCard partial type for source-contract tests."""
from pathlib import Path


def read_plant_card_source(root: Path) -> str:
    ui = root / "Assets/Scripts/05_UI"
    paths = [ui / "PlantCard.cs", *sorted(ui.glob("PlantCard.*.cs"))]
    return "\n".join(path.read_text(encoding="utf-8") for path in paths if path.is_file())
