#!/usr/bin/env python3
"""Remove only the legacy UIManager.ConfirmPanel YAML field from GameplayUI."""
from pathlib import Path
import os
import re

ROOT = Path(__file__).resolve().parents[1]
SCENE = ROOT / "Assets/Scenes/GameplayUI.unity"
UI_MANAGER_GUID = "8fee9c72e836bc0b2aee6c80f9b602fb"
CONFIRM_PANEL_GUID = "14045d1d488a417617e3e4249cc3ab7c"
CONFIRM_PANEL_VIEW_GUID = "1b2d4f6a8c0e4397b5d1f3a5260c8e74"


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

    field = re.compile(rb"(?m)^  ConfirmPanel: \{fileID: 5344\}\r?$")
    matches = list(field.finditer(manager))
    if len(matches) > 1:
        raise ValueError("UIManager has duplicate legacy ConfirmPanel fields")
    if matches:
        manager = field.sub(b"", manager, count=1)
        updated = data[:start] + manager + data[end:]
        temporary = SCENE.with_suffix(SCENE.suffix + ".confirm-panel-registry.tmp")
        try:
            temporary.write_bytes(updated)
            if temporary.read_bytes() != updated:
                raise IOError("Temporary scene bytes failed verification")
            os.replace(temporary, SCENE)
        finally:
            if temporary.exists():
                temporary.unlink()
        data = SCENE.read_bytes()

    _, _, manager = block(data, 114, 5764)
    _, _, panel = block(data, 114, 5344)
    _, _, panel_view = block(data, 114, 196579843)
    _, _, confirm_button = block(data, 114, 604086571)
    _, _, cancel_button = block(data, 114, 1386838706)
    _, _, inactive_object = block(data, 1, 498)
    if b"ConfirmPanel:" in manager:
        raise ValueError("Legacy UIManager.ConfirmPanel field remains")
    if f"guid: {CONFIRM_PANEL_GUID}, type: 3}}".encode() not in panel or b"m_GameObject: {fileID: 498}" not in panel:
        raise ValueError("ConfirmPanel component identity changed")
    if any(re.search(rb"(?m)^  " + name + rb":", panel) for name in (b"TitleText", b"ContentText", b"WarnText", b"focusOn")):
        raise ValueError("ConfirmPanel controller still serializes removed view/runtime fields")
    if (b"- component: {fileID: 196579843}" not in inactive_object or
            f"guid: {CONFIRM_PANEL_VIEW_GUID}, type: 3}}".encode() not in panel_view or
            b"m_GameObject: {fileID: 498}" not in panel_view or
            b"titleText: {fileID: 1359486280}" not in panel_view or
            b"contentText: {fileID: 142026205}" not in panel_view or
            b"warnText: {fileID: 286437799}" not in panel_view):
        raise ValueError("ConfirmPanel view adapter or its three original text references changed")
    if b"m_IsActive: 0" not in inactive_object or b"ConfirmPanel" not in inactive_object:
        raise ValueError("Original inactive ConfirmPanel GameObject 498 changed")
    for button, method in ((confirm_button, b"Confirm"), (cancel_button, b"Cancel")):
        if b"m_Target: {fileID: 5344}" not in button or b"m_MethodName: " + method not in button:
            raise ValueError(f"Persistent ConfirmPanel {method.decode()} button event changed")
    return bool(matches)


if __name__ == "__main__":
    changed = migrate()
    print("Removed legacy UIManager.ConfirmPanel YAML field; preserved the inactive view and both persistent button events." if changed
          else "UIManager.ConfirmPanel YAML field already absent; scene bindings verified.")
