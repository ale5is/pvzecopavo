#!/usr/bin/env python3
"""Remove only UIManager's legacy OverPanel field from GameplayUI."""
from pathlib import Path
import os
import re

ROOT = Path(__file__).resolve().parents[1]
SCENE = ROOT / "Assets/Scenes/GameplayUI.unity"
UI_MANAGER_GUID = "8fee9c72e836bc0b2aee6c80f9b602fb"
OVER_PANEL_GUID = "adf203b908f2a2b8bbd8ef2b36c064f0"
ANIMATOR_GUID = "d77e7adfd89260f4ba90683c6faf5571"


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

    field = re.compile(rb"(?m)^  OverPanel: \{fileID: 6199\}\r?$")
    matches = list(field.finditer(manager))
    if len(matches) > 1:
        raise ValueError("UIManager has duplicate legacy OverPanel fields")
    if matches:
        manager = field.sub(b"", manager, count=1)
        updated = data[:start] + manager + data[end:]
        temporary = SCENE.with_suffix(SCENE.suffix + ".over-panel-registry.tmp")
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
    _, _, panel = block(data, 114, 6199)
    _, _, animator = block(data, 95, 2295)
    _, _, canvas_renderer = block(data, 222, 3751)
    _, _, image = block(data, 114, 4452)
    _, _, image_object = block(data, 1, 898)
    _, _, black_panel = block(data, 114, 4146)
    _, _, black_panel_object = block(data, 1, 457)
    _, _, panel_object = block(data, 1, 1372)
    if b"OverPanel:" in manager:
        raise ValueError("Legacy UIManager.OverPanel field remains")
    if f"guid: {OVER_PANEL_GUID}, type: 3}}".encode() not in panel or b"m_GameObject: {fileID: 1372}" not in panel:
        raise ValueError("OverPanel component 6199 identity changed")
    if f"guid: {ANIMATOR_GUID}, type: 2}}".encode() not in animator or b"m_GameObject: {fileID: 1372}" not in animator:
        raise ValueError("OverPanel Animator 2295 identity/controller changed")
    if b"m_GameObject: {fileID: 1372}" not in canvas_renderer:
        raise ValueError("OverPanel CanvasRenderer 3751 identity changed")
    if (b"m_GameObject: {fileID: 898}" not in image or
            b"guid: fe87c0e1cc204ed48ad3b37840f39efc, type: 3}" not in image or
            b"guid: 7f557398425f1e147bd28bd517eca774, type: 2}" not in image or
            b"m_Name: Image" not in image_object or b"- component: {fileID: 4452}" not in image_object or
            b"m_GameObject: {fileID: 457}" not in black_panel or
            b"guid: fe87c0e1cc204ed48ad3b37840f39efc, type: 3}" not in black_panel or
            b"guid: 46eff2bfa5ff457479bd977946ae1287, type: 2}" not in black_panel or
            b"m_Name: BlackPanel" not in black_panel_object):
        raise ValueError("Animated child Image GameObject 898/component 4452 identity changed")
    for component in (b"- component: {fileID: 6199}", b"- component: {fileID: 3751}", b"- component: {fileID: 2295}"):
        if component not in panel_object:
            raise ValueError(f"Original OverPanel GameObject component missing: {component.decode()}")
    if b"m_Name: OverPanel" not in panel_object or b"m_IsActive: 0" not in panel_object:
        raise ValueError("Original inactive OverPanel GameObject 1372 changed")
    return bool(matches)


if __name__ == "__main__":
    changed = migrate()
    print("Removed legacy UIManager.OverPanel YAML field; preserved the original inactive view, Animator and Image." if changed
          else "UIManager.OverPanel YAML field already absent; original scene identities verified.")
