#!/usr/bin/env python3
"""Rebuild the exact serialized connection-form ownership report from level0 YAML."""
from __future__ import annotations

import csv
import re
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SCENE = ROOT / "Assets/Scenes/GameplayUI.unity"
OUTPUT = ROOT / "AuditReports/58-multiplayer-connection-forms-bindings.csv"
SERVICE_OUTPUT = ROOT / "AuditReports/59-multiplayer-connection-service-bindings.csv"


def script_guid(path: str) -> str:
    meta = (ROOT / (path + ".meta")).read_text(encoding="utf-8")
    match = re.search(r"(?m)^guid: ([0-9a-f]{32})$", meta)
    if not match:
        raise ValueError(f"Missing stable script GUID: {path}")
    return match.group(1)


def component_blocks(text: str) -> list[tuple[str, str]]:
    return [(match.group(1), match.group(0)) for match in
            re.finditer(r"(?ms)^--- !u!114 &(\d+)\n.*?(?=^--- !u!|\Z)", text)]


def component_for_guid(blocks: list[tuple[str, str]], guid: str, label: str) -> tuple[str, str]:
    matches = [(file_id, block) for file_id, block in blocks
               if re.search(rf"(?m)^  m_Script: \{{fileID: 11500000, guid: {guid}, type: 3\}}$", block)]
    if len(matches) != 1:
        raise ValueError(f"Expected exactly one {label} component, found {len(matches)}")
    return matches[0]


def reference(block: str, field: str) -> int:
    match = re.search(rf"(?m)^  {re.escape(field)}: \{{fileID: (\d+)\}}$", block)
    if not match:
        raise ValueError(f"Missing serialized field {field}")
    return int(match.group(1))


def main() -> None:
    text = SCENE.read_text(encoding="utf-8")
    blocks = component_blocks(text)
    manager_id, manager = component_for_guid(
        blocks, script_guid("Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerUI.cs"), "MultiplayerUI")
    forms_id, forms = component_for_guid(
        blocks, script_guid("Assets/Scripts/05_UI/MultiplayerConnectionFormsAdapter.cs"), "MultiplayerConnectionFormsAdapter")
    service_id, service = component_for_guid(
        blocks, script_guid("Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerSessionService.cs"), "MultiplayerSessionService")
    feedback_id, _ = component_for_guid(
        blocks, script_guid("Assets/Scripts/05_UI/MultiplayerConnectionFeedbackAdapter.cs"), "MultiplayerConnectionFeedbackAdapter")
    code_adapter_id, _ = component_for_guid(
        blocks, script_guid("Assets/Scripts/05_UI/MultiplayerCodePresentationAdapter.cs"), "MultiplayerCodePresentationAdapter")
    ui_manager_id, ui_manager = component_for_guid(
        blocks, script_guid("Assets/Scripts/00_Core/UIManager.cs"), "UIManager")

    if manager_id != "196579827":
        raise ValueError(f"MultiplayerUI identity changed: expected 196579827, got {manager_id}")
    if reference(manager, "connectionFormsComponent") != int(forms_id):
        raise ValueError("MultiplayerUI is not bound to the forms adapter")
    if reference(manager, "sessionServiceComponent") != int(service_id):
        raise ValueError("MultiplayerUI is not bound to the session service")
    if reference(manager, "connectionFeedbackComponent") != int(feedback_id):
        raise ValueError("MultiplayerUI is not bound to the connection feedback adapter")
    if re.search(r"(?m)^  codePresentationComponent:", manager):
        raise ValueError("MultiplayerUI still serializes the code presentation provider instead of using UIManager's cached Canvas provider")
    if ui_manager_id != "5764" or re.search(r"(?m)^  LogPanel:", ui_manager):
        raise ValueError("UIManager still serializes the inactive LogPanel view instead of composing its interface provider")

    canvas = re.search(r"(?ms)^--- !u!1 &914\n.*?(?=^--- !u!|\Z)", text)
    if not canvas:
        raise ValueError("Canvas GameObject 914 is missing")
    presenter_specs = (
        ("localHostPresenter", "LocalHostConnectionFormPresenter", "Assets/Scripts/05_UI/LocalHostConnectionFormPresenter.cs", (
            ("root", 160702175, "GameObject"),
            ("addressInput", 2118488488, "TMP_InputField"),
            ("portInput", 1339219824, "TMP_InputField"),
            ("passwordInput", 1570423566, "TMP_InputField"),
        )),
        ("localJoinPresenter", "LocalJoinConnectionFormPresenter", "Assets/Scripts/05_UI/LocalJoinConnectionFormPresenter.cs", (
            ("root", 1451, "GameObject"),
            ("addressInput", 1994178970, "TMP_InputField"),
            ("portInput", 1855897975, "TMP_InputField"),
            ("passwordInput", 112486459, "TMP_InputField"),
        )),
        ("relayHostPresenter", "RelayHostConnectionFormPresenter", "Assets/Scripts/05_UI/RelayHostConnectionFormPresenter.cs", (
            ("root", 1910760105, "GameObject"),
            ("passwordInput", 1100387161, "TMP_InputField"),
        )),
        ("relayJoinPresenter", "RelayJoinConnectionFormPresenter", "Assets/Scripts/05_UI/RelayJoinConnectionFormPresenter.cs", (
            ("root", 1450873265, "GameObject"),
            ("codeInput", 1303685558, "TMP_InputField"),
            ("passwordInput", 705957819, "TMP_InputField"),
        )),
    )
    presenters = {}
    for adapter_field, presenter_name, script_path, _ in presenter_specs:
        presenter_id, presenter_block = component_for_guid(blocks, script_guid(script_path), presenter_name)
        if reference(forms, adapter_field) != int(presenter_id):
            raise ValueError(f"Forms coordinator is not bound to {presenter_name}")
        if not re.search(r"(?m)^  m_GameObject: \{fileID: 914\}$", presenter_block):
            raise ValueError(f"{presenter_name} must be attached to active Canvas GameObject 914")
        if not re.search(r"(?m)^  m_Enabled: 1$", presenter_block):
            raise ValueError(f"{presenter_name} must be enabled")
        if not re.search(rf"(?m)^  - component: \{{fileID: {presenter_id}\}}$", canvas.group(0)):
            raise ValueError(f"{presenter_name} component {presenter_id} is not attached to Canvas 914")
        presenters[adapter_field] = (presenter_id, presenter_block, presenter_name)

    if len({value[0] for value in presenters.values()}) != 4:
        raise ValueError("Four connection form presenter component fileIDs must be unique")
    for component_id in (forms_id, service_id, feedback_id, code_adapter_id, *(value[0] for value in presenters.values())):
        if not re.search(rf"(?m)^  - component: \{{fileID: {component_id}\}}$", canvas.group(0)):
            raise ValueError(f"Connection adapter {component_id} is not attached to Canvas 914")

    legacy_fields = ("hostCanvas", "joinCanvas", "relayHostCanvas", "relayJoinCanvas", "hostIPInput",
                     "hostPortInput", "hostPasswordInput", "joinIPInput", "joinPortInput", "joinPasswordInput",
                     "relayHostPasswordInput", "relayJoinCodeInput", "relayJoinPasswordInput", "defaultPort",
                     "relayMaxConnections")
    if any(re.search(rf"(?m)^  {field}:", manager) for field in legacy_fields):
        raise ValueError("MultiplayerUI still serializes connection-form ownership")

    rows = []
    for adapter_field, presenter_name, _, fields in presenter_specs:
        presenter_id, presenter_block, _ = presenters[adapter_field]
        for field, expected, target_type in fields:
            actual = reference(presenter_block, field)
            if actual != expected:
                raise ValueError(f"{presenter_name}.{field} target changed: expected {expected}, got {actual}")
            rows.append({"owner_component": presenter_name, "owner_file_id": presenter_id,
                         "property_path": f"{presenter_name}.{field}", "target_file_id": str(actual),
                         "target_type": target_type, "contract": "IMultiplayerConnectionForms via coordinator"})
        if reference(presenter_block, "statusText") != 0:
            raise ValueError(f"{presenter_name}.statusText must remain unassigned until a designed status view exists")
        rows.append({"owner_component": presenter_name, "owner_file_id": presenter_id,
                     "property_path": f"{presenter_name}.statusText", "target_file_id": "0",
                     "target_type": "unassigned optional TMP_Text", "contract": "IMultiplayerConnectionForms via coordinator"})

    default_port = re.search(r"(?m)^  defaultPort: (\d+)$", forms)
    if not default_port or int(default_port.group(1)) != 7777:
        raise ValueError("Connection forms default port must remain 7777")
    relay_capacity = re.search(r"(?m)^  relayMaxConnections: (\d+)$", service)
    service_source = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerSessionService.cs").read_text(encoding="utf-8")
    relay_default = re.search(r"private int relayMaxConnections = (\d+);", service_source)
    relay_capacity_value = int(relay_capacity.group(1)) if relay_capacity else int(relay_default.group(1)) if relay_default else 0
    if not 1 <= relay_capacity_value <= 100:
        raise ValueError("MultiplayerSessionService relayMaxConnections must remain within 1..100")

    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    with OUTPUT.open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=["owner_component", "owner_file_id", "property_path",
                                                    "target_file_id", "target_type", "contract"])
        writer.writeheader()
        writer.writerows(rows)
    print(f"Wrote {OUTPUT.relative_to(ROOT)}: 13 presenter-owned root/input bindings, 4 intentionally null status targets.")

    service_rows = [
        {"owner_component": "MultiplayerUI", "owner_file_id": manager_id,
         "property_path": "sessionServiceComponent", "target_component": "MultiplayerSessionService",
         "target_file_id": service_id, "configuration_value": "", "contract": "IMultiplayerSessionService"},
        {"owner_component": "MultiplayerUI", "owner_file_id": manager_id,
         "property_path": "connectionFeedbackComponent", "target_component": "MultiplayerConnectionFeedbackAdapter",
         "target_file_id": feedback_id, "configuration_value": "", "contract": "IMultiplayerConnectionFeedback"},
        {"owner_component": "MultiplayerUI", "owner_file_id": manager_id,
         "property_path": "codePresentationProvider", "target_component": "UIManager cached Canvas provider",
         "target_file_id": "196579832", "configuration_value": "resolved during UIManager.Awake", "contract": "IMultiplayerCodePresentation"},
        {"owner_component": "UIManager", "owner_file_id": ui_manager_id,
         "property_path": "logPanelPresentationOwner", "target_component": "UIManager cached Canvas provider",
         "target_file_id": "", "configuration_value": "resolved during UIManager.Awake, including inactive descendants", "contract": "ILogPanelPresentation"},
        {"owner_component": "MultiplayerSessionService", "owner_file_id": service_id,
         "property_path": "relayMaxConnections", "target_component": "serialized Relay capacity",
         "target_file_id": "", "configuration_value": str(relay_capacity_value),
         "contract": "int range 1..100 (scene override or component default)"},
    ]
    with SERVICE_OUTPUT.open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=["owner_component", "owner_file_id", "property_path",
                                                    "target_component", "target_file_id", "configuration_value", "contract"])
        writer.writeheader()
        writer.writerows(service_rows)
    print(f"Wrote {SERVICE_OUTPUT.relative_to(ROOT)}: {len(service_rows)} scene-owned service/presentation bindings.")


if __name__ == "__main__":
    main()
