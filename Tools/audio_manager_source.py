"""Read AudioManager as one compiled partial type for source-level guards."""

from pathlib import Path


def read_audio_manager_source(root: Path) -> str:
    core = root / "Assets/Scripts/00_Core"
    main = core / "AudioManager.cs"
    partials = sorted(core.glob("AudioManager.*.cs"))
    return "\n".join(path.read_text(encoding="utf-8") for path in [main, *partials])
