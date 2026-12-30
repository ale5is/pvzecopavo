import argparse
import os
import pathlib
import re
import sys
import tempfile


ROOT = pathlib.Path(__file__).resolve().parents[1]
SCENE_PATH = ROOT / "Assets/Scenes/GameplayUI.unity"
CONTROLLER_GUID = "fa9da8a3430b7746b0801902efaaf87a"
TEXT_GUID = "5f7201a12d95ffc409449d95f23cf332"
ADAPTER_GUID = "d382d91c2a9d4b89906f80dea027d56f"
CONTROLLER_ID = 5801
GAME_OBJECT_ID = 954
TEXT_ID = 5802
ADAPTER_ID = 196580120


def yaml_blocks(text, class_id):
    pattern = re.compile(r"(?ms)^--- !u!%s &(\d+)\r?\n.*?(?=^--- !u!|\Z)" % class_id)
    return list(pattern.finditer(text))


def find_yaml_block(text, class_id, file_id):
    for match in yaml_blocks(text, class_id):
        if int(match.group(1)) == file_id:
            return match.group(0)
    raise ValueError("missing YAML block %s/%s" % (class_id, file_id))


def validate_text(text):
    if text.count("guid: " + ADAPTER_GUID) != 1:
        raise ValueError("GameplayUI must contain exactly one FpsDisplay adapter script reference")
    controller = find_yaml_block(text, 114, CONTROLLER_ID)
    image_text = find_yaml_block(text, 114, TEXT_ID)
    adapter = find_yaml_block(text, 114, ADAPTER_ID)
    owner = find_yaml_block(text, 1, GAME_OBJECT_ID)
    if "guid: " + CONTROLLER_GUID not in controller or "m_GameObject: {fileID: %d}" % GAME_OBJECT_ID not in controller:
        raise ValueError("FpsDisplay controller identity changed")
    if "guid: " + TEXT_GUID not in image_text or "m_GameObject: {fileID: %d}" % GAME_OBJECT_ID not in image_text:
        raise ValueError("FrameDisplay Text component identity changed")
    if "guid: " + ADAPTER_GUID not in adapter or "m_GameObject: {fileID: %d}" % GAME_OBJECT_ID not in adapter:
        raise ValueError("FpsDisplay adapter identity changed")
    if owner.count("  - component: {fileID: %d}" % ADAPTER_ID) != 1:
        raise ValueError("FrameDisplay must reference its view adapter exactly once")
    if "  - component: {fileID: %d}" % CONTROLLER_ID not in owner or "  - component: {fileID: %d}" % TEXT_ID not in owner:
        raise ValueError("FrameDisplay lost its original controller or Text component")
    all_file_ids = [int(match.group(1)) for match in re.finditer(r"(?m)^--- !u!\d+ &(\d+)", text)]
    if len(all_file_ids) != len(set(all_file_ids)):
        raise ValueError("GameplayUI contains duplicate YAML fileIDs")
    return True


def make_adapter_block(newline):
    lines = [
        "--- !u!114 &%d" % ADAPTER_ID,
        "MonoBehaviour:",
        "  m_ObjectHideFlags: 0",
        "  m_CorrespondingSourceObject: {fileID: 0}",
        "  m_PrefabInstance: {fileID: 0}",
        "  m_PrefabAsset: {fileID: 0}",
        "  m_GameObject: {fileID: %d}" % GAME_OBJECT_ID,
        "  m_Enabled: 1",
        "  m_EditorHideFlags: 0",
        "  m_Script: {fileID: 11500000, guid: %s, type: 3}" % ADAPTER_GUID,
        "  m_Name:",
        "  m_EditorClassIdentifier:",
    ]
    return newline.join(lines) + newline


def migrate_text(text):
    try:
        validate_text(text)
        return text
    except ValueError:
        pass

    controller = find_yaml_block(text, 114, CONTROLLER_ID)
    if "guid: " + CONTROLLER_GUID not in controller:
        raise ValueError("FpsDisplay controller GUID does not match the expected script")
    owner = find_yaml_block(text, 1, GAME_OBJECT_ID)
    if "guid: " + ADAPTER_GUID in text:
        raise ValueError("partial FpsDisplay adapter migration detected")

    existing_ids = {int(match.group(1)) for match in re.finditer(r"(?m)^--- !u!\d+ &(\d+)", text)}
    if ADAPTER_ID in existing_ids:
        raise ValueError("reserved FpsDisplay adapter fileID is already in use")

    newline = "\r\n" if "\r\n" in text else "\n"
    controller_reference = "  - component: {fileID: %d}" % CONTROLLER_ID
    if owner.count(controller_reference) != 1:
        raise ValueError("FrameDisplay must reference its FpsDisplay controller exactly once")
    owner_updated = owner.replace(
        controller_reference,
        controller_reference + newline + "  - component: {fileID: %d}" % ADAPTER_ID,
        1,
    )
    text = text.replace(owner, owner_updated, 1)

    scene_roots = "--- !u!1660057539 &9223372036854775807"
    if scene_roots not in text:
        raise ValueError("could not find GameplayUI SceneRoots block")
    text = text.replace(scene_roots, make_adapter_block(newline) + scene_roots, 1)
    validate_text(text)
    return text


def write_scene_atomic(data):
    temporary = None
    try:
        with tempfile.NamedTemporaryFile(
            mode="wb",
            dir=str(SCENE_PATH.parent),
            prefix=SCENE_PATH.name + ".",
            suffix=".fps-display.tmp",
            delete=False,
        ) as stream:
            temporary = pathlib.Path(stream.name)
            stream.write(data)
            stream.flush()
            os.fsync(stream.fileno())

        if temporary.read_bytes() != data:
            raise IOError("Temporary GameplayUI bytes failed verification")
        os.replace(str(temporary), str(SCENE_PATH))
        if SCENE_PATH.read_bytes() != data:
            raise IOError("Replaced GameplayUI bytes failed verification")
    finally:
        if temporary is not None and temporary.exists():
            temporary.unlink()


def main(argv=None):
    parser = argparse.ArgumentParser(description="Add the same-object Text view adapter to FpsDisplay.")
    parser.add_argument("--apply", action="store_true", help="write the deterministic scene migration")
    args = parser.parse_args(argv)
    raw = SCENE_PATH.read_bytes()
    has_bom = raw.startswith(b"\xef\xbb\xbf")
    text = raw.decode("utf-8-sig")
    try:
        if args.apply:
            migrated = migrate_text(text)
            if migrated != text:
                encoded = (b"\xef\xbb\xbf" if has_bom else b"") + migrated.encode("utf-8")
                write_scene_atomic(encoded)
            validate_text(migrated)
            print("Applied/verified FpsDisplay adapter %d on FrameDisplay GameObject %d." % (ADAPTER_ID, GAME_OBJECT_ID))
        else:
            validate_text(text)
            print("PASS: FpsDisplay and its Text view adapter preserve their original identities.")
    except (OSError, ValueError) as error:
        print("FpsDisplay migration failed: " + str(error), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
