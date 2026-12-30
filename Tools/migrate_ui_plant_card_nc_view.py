import argparse
import os
import pathlib
import re
import sys
import tempfile


ROOT = pathlib.Path(__file__).resolve().parents[1]
SCENE_PATH = ROOT / "Assets/Scenes/GameplayUI.unity"
CONTROLLER_GUID = "9b65038fc415d893e0795e6792e1a6ab"
ADAPTER_GUID = "59b72e7d859f4ed9b39c0e993294d336"
BASE_ADAPTER_FILE_ID = 196580000
EXPECTED_INSTANCES = 120
EXPECTED_OWNER_SPRITES = {
    583: "3c2b8ee5fc0293149824d588b03825a4",
    1017: "5a34f962a8e220445beaf62ca494e986",
    1089: "8f0ca6207fff3d547818057a1d60a970",
}


def yaml_blocks(text, class_id):
    pattern = re.compile(
        r"(?ms)^--- !u!%s &(\d+)\r?\n.*?(?=^--- !u!|\Z)" % class_id
    )
    return list(pattern.finditer(text))


def block_game_object_id(block):
    match = re.search(r"(?m)^  m_GameObject: \{fileID: (\d+)\}", block)
    if match is None:
        raise ValueError("component block has no m_GameObject reference")
    return int(match.group(1))


def find_yaml_block(text, class_id, file_id):
    for match in yaml_blocks(text, class_id):
        if int(match.group(1)) == file_id:
            return match.group(0)
    raise ValueError("missing YAML block %s/%s" % (class_id, file_id))


def controller_records(text):
    records = []
    for match in yaml_blocks(text, 114):
        block = match.group(0)
        if "guid: " + CONTROLLER_GUID not in block:
            continue
        records.append(
            {
                "controller_id": int(match.group(1)),
                "game_object_id": block_game_object_id(block),
                "block": block,
            }
        )
    return sorted(records, key=lambda record: record["controller_id"])


def adapter_records(text):
    records = []
    for match in yaml_blocks(text, 114):
        block = match.group(0)
        if ADAPTER_GUID and "guid: " + ADAPTER_GUID in block:
            records.append(
                {
                    "adapter_id": int(match.group(1)),
                    "game_object_id": block_game_object_id(block),
                    "block": block,
                }
            )
    return sorted(records, key=lambda record: record["adapter_id"])


def validate_text(text):
    controllers = controller_records(text)
    adapters = adapter_records(text)
    if len(controllers) != EXPECTED_INSTANCES or len(adapters) != EXPECTED_INSTANCES:
        raise ValueError(
            "expected %d controllers and adapters; found %d and %d"
            % (EXPECTED_INSTANCES, len(controllers), len(adapters))
        )
    if len({record["game_object_id"] for record in controllers}) != EXPECTED_INSTANCES:
        raise ValueError("UIPlantCardNC controllers must each have a distinct owner GameObject")

    all_file_ids = [int(match.group(1)) for match in re.finditer(r"(?m)^--- !u!\d+ &(\d+)", text)]
    if len(all_file_ids) != len(set(all_file_ids)):
        raise ValueError("scene contains duplicate YAML fileIDs")

    nonzero_owner_sprites = {}
    for index, record in enumerate(controllers):
        expected_adapter_id = BASE_ADAPTER_FILE_ID + index
        if re.search(r"(?m)^  (?:cardImage|needText):", record["block"]):
            raise ValueError("controller %d still serializes legacy view fields" % record["controller_id"])

        owner_sprite = re.search(
            r"(?m)^  OwnerSprite: \{fileID: 21300000, guid: ([0-9a-f]{32}), type: 2\}",
            record["block"],
        )
        if owner_sprite:
            nonzero_owner_sprites[record["game_object_id"]] = owner_sprite.group(1)

        adapter = adapters[index]
        if adapter["adapter_id"] != expected_adapter_id or adapter["game_object_id"] != record["game_object_id"]:
            raise ValueError("adapter/controller identity mismatch at sorted index %d" % index)
        if "guid: " + ADAPTER_GUID not in adapter["block"]:
            raise ValueError("adapter %d has the wrong script GUID" % expected_adapter_id)

        owner = find_yaml_block(text, 1, record["game_object_id"])
        component_reference = "  - component: {fileID: %d}" % expected_adapter_id
        if owner.count(component_reference) != 1:
            raise ValueError("owner %d is missing adapter %d" % (record["game_object_id"], expected_adapter_id))

    if nonzero_owner_sprites != EXPECTED_OWNER_SPRITES:
        raise ValueError("OwnerSprite serialized references changed: %r" % nonzero_owner_sprites)
    return controllers, adapters


def make_adapter_block(adapter_id, game_object_id, newline):
    lines = [
        "--- !u!114 &%d" % adapter_id,
        "MonoBehaviour:",
        "  m_ObjectHideFlags: 0",
        "  m_CorrespondingSourceObject: {fileID: 0}",
        "  m_PrefabInstance: {fileID: 0}",
        "  m_PrefabAsset: {fileID: 0}",
        "  m_GameObject: {fileID: %d}" % game_object_id,
        "  m_Enabled: 1",
        "  m_EditorHideFlags: 0",
        "  m_Script: {fileID: 11500000, guid: %s, type: 3}" % ADAPTER_GUID,
        "  m_Name:",
        "  m_EditorClassIdentifier:",
    ]
    return newline.join(lines) + newline


def migrate_text(text):
    controllers = controller_records(text)
    adapters = adapter_records(text)
    if len(controllers) != EXPECTED_INSTANCES:
        raise ValueError("expected %d UIPlantCardNC controllers, found %d" % (EXPECTED_INSTANCES, len(controllers)))
    if adapters:
        validate_text(text)
        return text

    newline = "\r\n" if "\r\n" in text else "\n"
    existing_ids = {int(match.group(1)) for match in re.finditer(r"(?m)^--- !u!\d+ &(\d+)", text)}
    adapter_ids = {BASE_ADAPTER_FILE_ID + index for index in range(EXPECTED_INSTANCES)}
    if existing_ids.intersection(adapter_ids):
        raise ValueError("reserved UIPlantCardNC adapter fileID range is already in use")

    owner_updates = {}
    adapter_blocks = []
    for index, record in enumerate(controllers):
        controller_id = record["controller_id"]
        game_object_id = record["game_object_id"]
        adapter_id = BASE_ADAPTER_FILE_ID + index
        block = record["block"]
        for field in ("cardImage", "needText"):
            field_match = re.search(r"(?m)^  %s: \{fileID: 0\}\r?$" % field, block)
            if field_match is None:
                raise ValueError("controller %d has a non-null or missing %s field" % (controller_id, field))
        block = re.sub(r"(?m)^  (?:cardImage|needText): \{fileID: 0\}\r?\n", "", block)
        text = text.replace(record["block"], block, 1)

        owner = find_yaml_block(text, 1, game_object_id)
        if "  - component: {fileID: %d}" % adapter_id in owner:
            raise ValueError("owner %d already references adapter %d" % (game_object_id, adapter_id))
        controller_reference = "  - component: {fileID: %d}" % controller_id
        if controller_reference not in owner:
            raise ValueError("owner %d does not reference controller %d" % (game_object_id, controller_id))
        owner_updated = owner.replace(
            controller_reference,
            controller_reference + newline + "  - component: {fileID: %d}" % adapter_id,
            1,
        )
        owner_updates[game_object_id] = owner_updated
        adapter_blocks.append(make_adapter_block(adapter_id, game_object_id, newline))

    for game_object_id, owner_updated in owner_updates.items():
        owner_original = find_yaml_block(text, 1, game_object_id)
        text = text.replace(owner_original, owner_updated, 1)

    scene_roots = "--- !u!1660057539 &9223372036854775807"
    if scene_roots not in text:
        raise ValueError("could not find GameplayUI SceneRoots block")
    text = text.replace(scene_roots, "".join(adapter_blocks) + scene_roots, 1)
    validate_text(text)
    return text


def write_scene_atomic(data):
    temporary = None
    try:
        with tempfile.NamedTemporaryFile(
            mode="wb",
            dir=str(SCENE_PATH.parent),
            prefix=SCENE_PATH.name + ".",
            suffix=".ui-plant-card-nc.tmp",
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
    parser = argparse.ArgumentParser(description="Add same-object view adapters to all UIPlantCardNC scene instances.")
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
            print("Applied/verified %d UIPlantCardNC view adapters; preserved %d OwnerSprite references." % (EXPECTED_INSTANCES, len(EXPECTED_OWNER_SPRITES)))
        else:
            validate_text(text)
            print("PASS: %d UIPlantCardNC controllers and view adapters are consistent." % EXPECTED_INSTANCES)
    except (OSError, ValueError) as error:
        print("UIPlantCardNC migration failed: " + str(error), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
