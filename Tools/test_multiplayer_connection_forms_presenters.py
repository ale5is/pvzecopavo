#!/usr/bin/env python3
"""Protect the four passive connection-form presenters and their scene contract."""
from pathlib import Path
import csv
import hashlib
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]
SCENE_PATH = ROOT / "Assets/Scenes/GameplayUI.unity"
SCENE_INDEX_PATH = ROOT / "AuditReports/43-scene-component-fileid-index.csv"
FORMS_PATH = ROOT / "Assets/Scripts/05_UI/MultiplayerConnectionFormsAdapter.cs"
MIGRATION_PATH = ROOT / "Assets/Editor/MultiplayerConnectionArchitectureMigration.cs"

PRESENTERS = {
    "localHostPresenter": {
        "class": "LocalHostConnectionFormPresenter",
        "path": "Assets/Scripts/05_UI/LocalHostConnectionFormPresenter.cs",
        "fields": {
            "root": 160702175,
            "addressInput": 2118488488,
            "portInput": 1339219824,
            "passwordInput": 1570423566,
            "statusText": 0,
        },
        "siblings": ("localJoinRoot", "relayHostRoot", "relayJoinRoot"),
    },
    "localJoinPresenter": {
        "class": "LocalJoinConnectionFormPresenter",
        "path": "Assets/Scripts/05_UI/LocalJoinConnectionFormPresenter.cs",
        "fields": {
            "root": 1451,
            "addressInput": 1994178970,
            "portInput": 1855897975,
            "passwordInput": 112486459,
            "statusText": 0,
        },
        "siblings": ("localHostRoot", "relayHostRoot", "relayJoinRoot"),
    },
    "relayHostPresenter": {
        "class": "RelayHostConnectionFormPresenter",
        "path": "Assets/Scripts/05_UI/RelayHostConnectionFormPresenter.cs",
        "fields": {
            "root": 1910760105,
            "passwordInput": 1100387161,
            "statusText": 0,
        },
        "siblings": ("localHostRoot", "localJoinRoot", "relayJoinRoot"),
    },
    "relayJoinPresenter": {
        "class": "RelayJoinConnectionFormPresenter",
        "path": "Assets/Scripts/05_UI/RelayJoinConnectionFormPresenter.cs",
        "fields": {
            "root": 1450873265,
            "codeInput": 1303685558,
            "passwordInput": 705957819,
            "statusText": 0,
        },
        "siblings": ("localHostRoot", "localJoinRoot", "relayHostRoot"),
    },
}

BUTTON_EVENTS = {
    388361120: "JoinGame",
    1029397678: "CloseJoinCanvas",
    1977520011: "JoinRelayGame",
    1286702588: "CloseRelayJoinCanvas",
    431953534: "CreateGame",
    1874130445: "CloseHostCanvas",
    1257705016: "CreateRelayGame",
    1247638896: "CloseRelayHostCanvas",
}


def yaml_block(source: str, file_id: int) -> str:
    match = re.search(
        rf"(?ms)^--- !u!\d+ &{file_id}\n.*?(?=^--- !u!|\Z)", source
    )
    if not match:
        raise AssertionError(f"Unity YAML object {file_id} is missing")
    return match.group(0)


def method_body(source: str, signature: str) -> str:
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening : index + 1]
    raise AssertionError(f"Unclosed method body: {signature}")


class MultiplayerConnectionFormsPresenterTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.scene = SCENE_PATH.read_text(encoding="utf-8")
        cls.forms = FORMS_PATH.read_text(encoding="utf-8")
        cls.migration = MIGRATION_PATH.read_text(encoding="utf-8")
        with SCENE_INDEX_PATH.open(encoding="utf-8-sig", newline="") as stream:
            cls.scene_index = [row for row in csv.DictReader(stream)
                               if row["scene_path"] == "Assets/Scenes/GameplayUI.unity"]

    def test_four_unique_passive_presenters_are_serialized_on_the_active_canvas(self):
        canvas = yaml_block(self.scene, 914)
        self.assertRegex(canvas, r"(?m)^  m_IsActive: 1$")
        component_ids = {}
        for adapter_field, contract in PRESENTERS.items():
            script_path = ROOT / contract["path"]
            meta_path = ROOT / (contract["path"] + ".meta")
            self.assertTrue(script_path.is_file(), f"Missing {contract['class']} script")
            self.assertTrue(meta_path.is_file(), f"Missing {contract['class']} metadata")
            script = script_path.read_text(encoding="utf-8")
            meta = meta_path.read_text(encoding="utf-8")
            guid = re.search(r"(?m)^guid: ([0-9a-f]{32})$", meta).group(1)
            matches = re.findall(
                rf"(?ms)^--- !u!114 &(\d+)\n(?:(?!^--- !u!).)*?"
                rf"m_GameObject: \{{fileID: 914\}}\n(?:(?!^--- !u!).)*?"
                rf"m_Script: \{{fileID: 11500000, guid: {guid}, type: 3\}}\n"
                rf"(?:(?!^--- !u!).)*?(?=^--- !u!|\Z)",
                self.scene,
            )
            self.assertEqual(1, len(matches), f"{contract['class']} must occur once on Canvas")
            component_id = int(matches[0])
            component_ids[adapter_field] = component_id
            component = yaml_block(self.scene, component_id)
            self.assertIn(f"- component: {{fileID: {component_id}}}", canvas)
            self.assertRegex(component, r"(?m)^  m_Enabled: 1$")
            self.assertRegex(component, r"(?m)^  m_GameObject: \{fileID: 914\}$")
            for field, expected_id in contract["fields"].items():
                self.assertRegex(
                    component,
                    rf"(?m)^  {field}: \{{fileID: {expected_id}\}}$",
                    f"{contract['class']}.{field} must preserve fileID {expected_id}",
                )
            self.assertIn(f"public sealed class {contract['class']} : MonoBehaviour", script)
            self.assertNotRegex(
                script,
                r"\b(Awake|OnEnable|OnDisable|Start|OnDestroy)\s*\(|\b(IEnumerator|StartCoroutine|StopCoroutine)\b|\b(AddListener|RemoveListener)\s*\(|\b(MultiplayerSessionService|IMultiplayerSessionService|OnlineNetworkServer|OnlineNetworkClient|NetworkManager|UnityWebRequest)\b",
                f"{contract['class']} must remain lifecycle-passive and network-independent",
            )
            for sibling_field in contract["siblings"]:
                self.assertNotIn(sibling_field, script)

        self.assertEqual(4, len(set(component_ids.values())), "Presenter component fileIDs must be unique")
        adapter = yaml_block(self.scene, 196579834)
        for adapter_field, component_id in component_ids.items():
            self.assertRegex(adapter, rf"(?m)^  {adapter_field}: \{{fileID: {component_id}\}}$")

    def test_adapter_is_only_the_compatibility_coordinator_and_preserves_order(self):
        for adapter_field, contract in PRESENTERS.items():
            self.assertRegex(
                self.forms,
                rf"(?m)^\s*\[SerializeField\] private {contract['class']} {adapter_field};$",
            )
        self.assertNotIn("TMP_InputField", self.forms)
        self.assertNotIn("TMP_Text", self.forms)
        self.assertIn("public int DefaultPort", self.forms)
        self.assertIn("[SerializeField] private int defaultPort = 7777;", self.forms)

        initialize = method_body(self.forms, "public void Initialize()")
        expected_initialize = (
            "localHostPresenter?.ResetInputs(DefaultPort);",
            "localJoinPresenter?.ResetInputs(DefaultPort);",
            "relayHostPresenter?.ResetInputs();",
            "relayJoinPresenter?.ResetInputs();",
            'localHostPresenter?.SetStatus("");',
            'localJoinPresenter?.SetStatus("");',
            'relayHostPresenter?.SetStatus("");',
            'relayJoinPresenter?.SetStatus("");',
            "HideAll();",
        )
        positions = [initialize.index(call) for call in expected_initialize]
        self.assertEqual(sorted(positions), positions)

        hide_all = method_body(self.forms, "private void HideAll()")
        expected_hide = (
            "localHostPresenter?.Hide();",
            "localJoinPresenter?.Hide();",
            "relayHostPresenter?.Hide();",
            "relayJoinPresenter?.Hide();",
        )
        positions = [hide_all.index(call) for call in expected_hide]
        self.assertEqual(sorted(positions), positions)

        show = method_body(self.forms, "public void Show(MultiplayerConnectionForm form)")
        self.assertLess(show.index("HideAll();"), show.index("switch (form)"))
        for call in (
            "localHostPresenter?.Show(DefaultPort)",
            "localJoinPresenter?.Show(DefaultPort)",
            "relayHostPresenter?.Show()",
            "relayJoinPresenter?.Show()",
        ):
            self.assertIn(call, show)

        hide = method_body(self.forms, "public void Hide(MultiplayerConnectionForm form)")
        for call in (
            "localHostPresenter?.Hide()", "localJoinPresenter?.Hide()",
            "relayHostPresenter?.Hide()", "relayJoinPresenter?.Hide()",
        ):
            self.assertIn(call, hide)
        self.assertIn("localHostPresenter.Read()", self.forms)
        self.assertIn("localJoinPresenter.Read()", self.forms)
        self.assertIn("relayHostPresenter.ReadPassword()", self.forms)
        self.assertIn("relayJoinPresenter.Read()", self.forms)
        self.assertIn("localHostPresenter.TryGetPort(DefaultPort, out port)", self.forms)
        self.assertIn("localJoinPresenter.TryGetPort(DefaultPort, out port)", self.forms)
        self.assertIn("localHostPresenter?.SetAddressIfEmpty(address)", self.forms)
        for call in (
            "localHostPresenter.SetStatus(message)", "localJoinPresenter.SetStatus(message)",
            "relayHostPresenter.SetStatus(message)", "relayJoinPresenter.SetStatus(message)",
        ):
            self.assertIn(call, self.forms)

    def test_original_thirteen_bindings_null_statuses_and_default_port_are_preserved(self):
        adapter = yaml_block(self.scene, 196579834)
        self.assertRegex(adapter, r"(?m)^  defaultPort: 7777$")
        for field in (
            "localHostRoot", "localHostAddressInput", "localHostPortInput", "localHostPasswordInput",
            "localJoinRoot", "localJoinAddressInput", "localJoinPortInput", "localJoinPasswordInput",
            "relayHostRoot", "relayHostPasswordInput", "relayJoinRoot", "relayJoinCodeInput",
            "relayJoinPasswordInput",
        ):
            self.assertNotRegex(adapter, rf"(?m)^  {field}:")

        for contract in PRESENTERS.values():
            meta_text = (ROOT / (contract["path"] + ".meta")).read_text(encoding="utf-8")
            meta_guid_match = re.search(r"(?m)^guid: ([0-9a-f]{32})$", meta_text)
            self.assertIsNotNone(meta_guid_match)
            meta_guid = meta_guid_match.group(1)
            component_match = re.search(
                rf"(?ms)^--- !u!114 &(\d+)\n(?:(?!^--- !u!).)*?"
                rf"m_Script: \{{fileID: 11500000, guid: "
                rf"{meta_guid}, type: 3\}}\n"
                rf"(?:(?!^--- !u!).)*?(?=^--- !u!|\Z)",
                self.scene,
            )
            self.assertIsNotNone(component_match)
            component = yaml_block(self.scene, int(component_match.group(1)))
            self.assertRegex(component, r"(?m)^  statusText: \{fileID: 0\}$")

    def test_no_form_gameobjects_or_root_transform_hierarchy_was_added_or_changed(self):
        gameobject_ids = sorted(re.findall(r"(?m)^--- !u!1 &(\d+)$", self.scene))
        transform_ids = sorted(re.findall(r"(?m)^--- !u!(?:4|224) &(\d+)$", self.scene))
        self.assertEqual(1062, len(gameobject_ids))
        self.assertEqual(1062, len(transform_ids))
        self.assertEqual(
            "5739656f69c7c44cc3314e7015160fb7140b30b2c4e15e8bce6b792b4d35872d",
            hashlib.sha256("\n".join(gameobject_ids).encode("utf-8")).hexdigest(),
            "The four presenter components must not change the baseline GameObject identity set",
        )
        self.assertEqual(
            "e7d298bc9c80be55f3a13897a73d853e5c9e335ed0fc1f33ee704b574af33fc8",
            hashlib.sha256("\n".join(transform_ids).encode("utf-8")).hexdigest(),
            "The four presenter components must not change the baseline Transform identity set",
        )

        expected_game_objects = {row["gameobject_file_id"].split("-")[-2] for row in self.scene_index}
        actual_game_objects = set(gameobject_ids)
        self.assertEqual(expected_game_objects, actual_game_objects,
                         "Presenter components must not introduce/remove/replace GameObjects")
        expected_transforms = {
            row["component_file_id"].split("-")[-2] for row in self.scene_index
            if row["component_type"] in ("UnityEngine.Transform", "UnityEngine.RectTransform")
        }
        actual_transforms = set(transform_ids)
        self.assertEqual(expected_transforms, actual_transforms,
                         "Presenter components must not introduce/remove/replace Transform components")
        expected_roots = {
            160702175: "HostGameC",
            1451: "JoinGameLoc",
            1910760105: "HostGameOnline",
            1450873265: "JoinGameOnline",
        }
        for root_id, name in expected_roots.items():
            root = yaml_block(self.scene, root_id)
            self.assertIn(f"m_Name: {name}", root)
            self.assertRegex(root, r"(?m)^  m_IsActive: 0$")
            transform_id = int(re.search(r"(?m)^  - component: \{fileID: (\d+)\}$", root).group(1))
            transform = yaml_block(self.scene, transform_id)
            self.assertRegex(transform, r"(?m)^  m_Father: \{fileID: 4458\}$")

    def test_each_presenter_activates_its_root_before_preserving_its_form_reset_order(self):
        expected = {
            "LocalHostConnectionFormPresenter": (
                "SetActive(true)", "EnsurePort(defaultPort)"),
            "LocalJoinConnectionFormPresenter": (
                "SetActive(true)", 'SetText(addressInput, "")',
                "SetText(portInput, defaultPort.ToString())", 'SetText(passwordInput, "")', 'SetStatus("")'),
            "RelayHostConnectionFormPresenter": ("SetActive(true)", 'SetStatus("")'),
            "RelayJoinConnectionFormPresenter": (
                "SetActive(true)", 'SetText(codeInput, "")', 'SetText(passwordInput, "")', 'SetStatus("")'),
        }
        for contract in PRESENTERS.values():
            script = (ROOT / contract["path"]).read_text(encoding="utf-8")
            show = method_body(script, "public void Show(")
            positions = [show.index(token) for token in expected[contract["class"]]]
            self.assertEqual(sorted(positions), positions, contract["class"])

    def test_missing_presenter_read_fallbacks_remain_empty_strings(self):
        self.assertIn('Address = ""', self.forms)
        self.assertIn('Port = ""', self.forms)
        self.assertIn('Password = ""', self.forms)
        self.assertIn('Code = ""', self.forms)
        self.assertIn('ReadRelayHostPassword() => relayHostPresenter != null ? relayHostPresenter.ReadPassword() : ""', self.forms)

    def test_all_eight_button_events_keep_their_original_multiplayer_ui_targets(self):
        for component_id, method in BUTTON_EVENTS.items():
            block = yaml_block(self.scene, component_id)
            self.assertIn("m_OnClick:", block)
            self.assertIn("m_Target: {fileID: 196579827}", block)
            self.assertIn(f"m_MethodName: {method}", block)
            self.assertIn("m_Mode: 1", block)
            self.assertIn("m_CallState: 2", block)

    def test_editor_validator_checks_presenter_uniqueness_canvas_and_bindings(self):
        self.assertIn("ValidateConnectionFormPresenterBindings", self.migration)
        self.assertIn("VerifyMissingPresenterFallbackPreview", self.migration)
        self.assertIn("Connection form adapter missing-presenter fallback: PASS", self.migration)
        for presenter_class in (contract["class"] for contract in PRESENTERS.values()):
            self.assertIn(presenter_class, self.migration)
        self.assertIn("presenter.gameObject != canvas", self.migration)
        self.assertIn("presenters.Distinct().Count() != 4", self.migration)
        self.assertIn("presenter.isActiveAndEnabled", self.migration)


if __name__ == "__main__":
    unittest.main()
