"""Reads the complete ChatInput partial type for source-level contract tests."""
from pathlib import Path


def read_chat_input_source(root: Path) -> str:
    files = (
        "Assets/Scripts/03_Multiplayer/ChatInput.cs",
        "Assets/Scripts/03_Multiplayer/ChatInput.GameplayCommands.cs",
        "Assets/Scripts/03_Multiplayer/ChatInput.MultiplayerCommands.cs",
    )
    return "\n".join((root / relative).read_text(encoding="utf-8") for relative in files)
