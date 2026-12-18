#!/usr/bin/env python3
"""Remove only the legacy UIManager.LogPanel YAML field from GameplayUI."""
from pathlib import Path
import os
import re

ROOT = Path(__file__).resolve().parents[1]
SCENE = ROOT / "Assets/Scenes/GameplayUI.unity"
UI_MANAGER_GUID = "8fee9c72e836bc0b2aee6c80f9b602fb"
LOG_PANEL_GUID = "1bd136189776b9d1842cf49e812010a9"


def block(data: bytes, class_id: int, file_id: int) -> tuple[int, int, bytes]:
    pattern = re.compile(rb"(?ms)^--- !u!" + str(class_id).encode() + rb" &" + str(file_id).encode() + rb"\r?\n.*?(?=^--- !u!|\Z)")
    matches = list(pattern.finditer(data))
    if len(matches) != 1:
        raise ValueError(f"Expected one YAML block {class_id}/{file_id}, found {len(matches)}")
    match = matches[0]
    return match.start(), match.end(), match.group(0)


def migrate() -> bool:
    data = SCENE.read_bytes()
    start, end, manager = block(data, 114, 5764)
    if f"guid: {UI_MANAGER_GUID}, type: 3}}".encode() not in manager or b"m_GameObject: {fileID: 914}" not in manager:
        raise ValueError("Component 5764 is no longer UIManager on Canvas fileID 914")

    field = re.compile(rb"(?m)^  LogPanel: \{fileID: 6016\}\r?$" )
    matches = list(field.finditer(manager))
    if len(matches) > 1:
        raise ValueError("UIManager has duplicate legacy LogPanel fields")
    if matches:
        manager = field.sub(b"", manager, count=1)
        updated = data[:start] + manager + data[end:]
        temporary = SCENE.with_suffix(SCENE.suffix + ".log-panel-registry.tmp")
        temporary.write_bytes(updated)
        if temporary.read_bytes() != updated:
            raise IOError("Temporary scene bytes failed verification")
        os.replace(temporary, SCENE)
        data = SCENE.read_bytes()

    _, _, manager = block(data, 114, 5764)
    _, _, panel = block(data, 114, 6016)
    _, _, button = block(data, 114, 1554633400)
    if b"LogPanel:" in manager:
        raise ValueError("Legacy UIManager.LogPanel field remains")
    if f"guid: {LOG_PANEL_GUID}, type: 3}}".encode() not in panel:
        raise ValueError("LogPanel component identity changed")
    for binding in (b"logText: {fileID: 2092101504}", b"ButtonText: {fileID: 1297773574}", b"Button: {fileID: 1554633400}"):
        if binding not in panel:
            raise ValueError(f"Original LogPanel binding missing: {binding.decode()}")
    if b"m_Target: {fileID: 6016}" not in button or b"m_MethodName: Confirm" not in button:
        raise ValueError("Persistent Confirm Button event changed")
    return bool(matches)


if __name__ == "__main__":
    changed = migrate()
    print("Removed legacy UIManager.LogPanel YAML field; preserved the inactive view and persistent Confirm event." if changed
          else "UIManager.LogPanel YAML field already absent; scene bindings verified.")
