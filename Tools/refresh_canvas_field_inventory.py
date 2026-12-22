#!/usr/bin/env python3
"""Refresh extracted Canvas view-owner rows from Unity's exact scene-reference graph."""

import csv
from collections import defaultdict
import io
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
GRAPH = ROOT / "AuditReports/42-scene-reference-graph.csv"
INVENTORY = ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv"
SUMMARY = ROOT / "AuditReports/41-canvas-cross-subtree-dependency-summary.csv"
FIELDS = [
    "scene", "source_subtree", "source_gameobject_file_id", "source_gameobject_path",
    "source_component", "source_property", "reference_name", "reference_type",
    "reference_path", "target_paths", "target_fileids", "target_root_candidates",
    "target_canvas_subtree_candidates", "target_type_match_count", "target_name_match_count",
    "target_match_status", "dependency_class",
]
MIGRATIONS = [
    {
        "old_source": ("UIManager", "LVStartEF"),
        "new_source": ("LVStartEffectPresentationAdapter", "lvStartEf"),
        "target_type": "LVStartEF",
        "target_path": "Canvas/Battle/LVEF",
        "target_local_id": "5758",
        "target_subtree": "Battle",
    },
    {
        "old_source": ("MultiplayerUI", "codeUI"),
        "new_source": ("MultiplayerCodePresentationAdapter", "codeUI"),
        "target_type": "CodeUI",
        "target_path": "Canvas/CodeButton",
        "target_local_id": "205016629",
    },
    {
        "old_source": ("MultiplayerConnectionFormsAdapter", "localHostRoot"),
        "new_source": ("LocalHostConnectionFormPresenter", "root"),
        "target_type": "UnityEngine.GameObject", "target_path": "Canvas/HostGameC", "target_local_id": "160702175",
    },
    {
        "old_source": ("MultiplayerConnectionFormsAdapter", "localHostAddressInput"),
        "new_source": ("LocalHostConnectionFormPresenter", "addressInput"),
        "target_type": "TMPro.TMP_InputField", "target_path": "Canvas/HostGameC/HostGame/HostIPInputField(TMP)", "target_local_id": "2118488488",
    },
    {
        "old_source": ("MultiplayerConnectionFormsAdapter", "localHostPortInput"),
        "new_source": ("LocalHostConnectionFormPresenter", "portInput"),
        "target_type": "TMPro.TMP_InputField", "target_path": "Canvas/HostGameC/HostGame/HostPortInputField(TMP)", "target_local_id": "1339219824",
    },
    {
        "old_source": ("MultiplayerConnectionFormsAdapter", "localHostPasswordInput"),
        "new_source": ("LocalHostConnectionFormPresenter", "passwordInput"),
        "target_type": "TMPro.TMP_InputField", "target_path": "Canvas/HostGameC/HostGame/HostPassInputField(TMP)", "target_local_id": "1570423566",
    },
    {
        "old_source": ("MultiplayerConnectionFormsAdapter", "localJoinRoot"),
        "new_source": ("LocalJoinConnectionFormPresenter", "root"),
        "target_type": "UnityEngine.GameObject", "target_path": "Canvas/JoinGameLoc", "target_local_id": "1451",
    },
    {
        "old_source": ("MultiplayerConnectionFormsAdapter", "localJoinAddressInput"),
        "new_source": ("LocalJoinConnectionFormPresenter", "addressInput"),
        "target_type": "TMPro.TMP_InputField", "target_path": "Canvas/JoinGameLoc/JoinGame/JoinIPInputField(TMP)", "target_local_id": "1994178970",
    },
    {
        "old_source": ("MultiplayerConnectionFormsAdapter", "localJoinPortInput"),
        "new_source": ("LocalJoinConnectionFormPresenter", "portInput"),
        "target_type": "TMPro.TMP_InputField", "target_path": "Canvas/JoinGameLoc/JoinGame/JoinPortInputField(TMP)", "target_local_id": "1855897975",
    },
    {
        "old_source": ("MultiplayerConnectionFormsAdapter", "localJoinPasswordInput"),
        "new_source": ("LocalJoinConnectionFormPresenter", "passwordInput"),
        "target_type": "TMPro.TMP_InputField", "target_path": "Canvas/JoinGameLoc/JoinGame/JoinPassInputField(TMP)", "target_local_id": "112486459",
    },
    {
        "old_source": ("MultiplayerConnectionFormsAdapter", "relayHostRoot"),
        "new_source": ("RelayHostConnectionFormPresenter", "root"),
        "target_type": "UnityEngine.GameObject", "target_path": "Canvas/HostGameOnline", "target_local_id": "1910760105",
    },
    {
        "old_source": ("MultiplayerConnectionFormsAdapter", "relayHostPasswordInput"),
        "new_source": ("RelayHostConnectionFormPresenter", "passwordInput"),
        "target_type": "TMPro.TMP_InputField", "target_path": "Canvas/HostGameOnline/HostGame/HostPassInputField(TMP)", "target_local_id": "1100387161",
    },
    {
        "old_source": ("MultiplayerConnectionFormsAdapter", "relayJoinRoot"),
        "new_source": ("RelayJoinConnectionFormPresenter", "root"),
        "target_type": "UnityEngine.GameObject", "target_path": "Canvas/JoinGameOnline", "target_local_id": "1450873265",
    },
    {
        "old_source": ("MultiplayerConnectionFormsAdapter", "relayJoinCodeInput"),
        "new_source": ("RelayJoinConnectionFormPresenter", "codeInput"),
        "target_type": "TMPro.TMP_InputField", "target_path": "Canvas/JoinGameOnline/JoinGame/JoinCodeInputField(TMP)", "target_local_id": "1303685558",
    },
    {
        "old_source": ("MultiplayerConnectionFormsAdapter", "relayJoinPasswordInput"),
        "new_source": ("RelayJoinConnectionFormPresenter", "passwordInput"),
        "target_type": "TMPro.TMP_InputField", "target_path": "Canvas/JoinGameOnline/JoinGame/JoinPassInputField(TMP)", "target_local_id": "705957819",
    },
    {
        "old_source": ("UIManager", "BattlePlayerList"),
        "new_source": ("BattlePlayerListPresentationAdapter", "battlePlayerList"),
        "target_type": "BattlePlayerList", "target_path": "Canvas/Battle/PlayerList", "target_local_id": "5914",
    },
    {
        "old_source": ("ReConnect", "BtnText"),
        "new_source": ("ReConnectPresentationAdapter", "buttonText"),
        "target_type": "UnityEngine.UI.Text",
        "target_path": "Canvas/ReConnect/Back/Text (Legacy)",
        "target_local_id": "344541757",
        "source_path": "Canvas/ReConnect",
        "source_subtree": "ReConnect",
        "target_subtree": "ReConnect",
        "dependency_class": "same Canvas subtree",
    },
    {
        "old_source": ("ReConnect", "NameText"),
        "new_source": ("ReConnectPresentationAdapter", "nameText"),
        "target_type": "UnityEngine.UI.Text",
        "target_path": "Canvas/ReConnect/NameText",
        "target_local_id": "2000656745",
        "source_path": "Canvas/ReConnect",
        "source_subtree": "ReConnect",
        "target_subtree": "ReConnect",
        "dependency_class": "same Canvas subtree",
    },
    {
        "old_source": ("ReConnect", "AnimText"),
        "new_source": ("ReConnectPresentationAdapter", "animationText"),
        "target_type": "UnityEngine.UI.Text",
        "target_path": "Canvas/ReConnect/Text1",
        "target_local_id": "1622605444",
        "source_path": "Canvas/ReConnect",
        "source_subtree": "ReConnect",
        "target_subtree": "ReConnect",
        "dependency_class": "same Canvas subtree",
    },
    {
        "old_source": ("CodeUI", "codeText"),
        "new_source": ("CodeUIPresentationAdapter", "codeText"),
        "target_type": "TMPro.TextMeshProUGUI",
        "target_path": "Canvas/CodeButton/Code(TMP)",
        "target_local_id": "1173420129",
        "source_path": "Canvas/CodeButton",
        "source_subtree": "CodeButton",
        "target_subtree": "CodeButton",
        "dependency_class": "same Canvas subtree",
    },
]

_LEVEL_DISPLAY_BINDINGS = {
    "Level1": {"MapImage": ("Canvas/LevelSelect/Level1/Level1", "UnityEngine.UI.Image", "1202689332"), "LevelText": ("Canvas/LevelSelect/Level1/Text", "UnityEngine.UI.Text", "1466777412"), "REnderer": ("Canvas/LevelSelect/Level1/Level1", "UnityEngine.UI.Image", "1202689332"), "LvCard": ("Canvas/LevelSelect/Level1/lvCard", "UnityEngine.UI.Image", "3866"), "LockImg": ("Canvas/LevelSelect/Level1/lock", "UnityEngine.RectTransform", "3878")},
    "Level2": {"MapImage": ("Canvas/LevelSelect/Level2/Level1", "UnityEngine.UI.Image", "414755175"), "LevelText": ("Canvas/LevelSelect/Level2/Text", "UnityEngine.UI.Text", "1537126559"), "REnderer": ("Canvas/LevelSelect/Level2/Level1", "UnityEngine.UI.Image", "414755175"), "LvCard": ("Canvas/LevelSelect/Level2/lvCard", "UnityEngine.UI.Image", "53438939"), "LockImg": ("Canvas/LevelSelect/Level2/lock", "UnityEngine.RectTransform", "999894893")},
    "Level3": {"MapImage": ("Canvas/LevelSelect/Level3/Level1", "UnityEngine.UI.Image", "296298499"), "LevelText": ("Canvas/LevelSelect/Level3/Text", "UnityEngine.UI.Text", "674367371"), "REnderer": ("Canvas/LevelSelect/Level3/Level1", "UnityEngine.UI.Image", "296298499"), "LvCard": ("Canvas/LevelSelect/Level3/lvCard", "UnityEngine.UI.Image", "350426400"), "LockImg": ("Canvas/LevelSelect/Level3/lock", "UnityEngine.RectTransform", "11852965")},
    "Level4": {"MapImage": ("Canvas/LevelSelect/Level4/Level1", "UnityEngine.UI.Image", "780291576"), "LevelText": ("Canvas/LevelSelect/Level4/Text", "UnityEngine.UI.Text", "563522232"), "REnderer": ("Canvas/LevelSelect/Level4/Level1", "UnityEngine.UI.Image", "780291576"), "LvCard": ("Canvas/LevelSelect/Level4/lvCard", "UnityEngine.UI.Image", "837006135"), "LockImg": ("Canvas/LevelSelect/Level4/lock", "UnityEngine.RectTransform", "519275059")},
}
for _level, _bindings in _LEVEL_DISPLAY_BINDINGS.items():
    for _field, (_target_path, _target_type, _target_id) in _bindings.items():
        MIGRATIONS.append({
            "old_source": ("LevelDisPlay", _field),
            "new_source": ("LevelDisplayPresentationAdapter", {
                "MapImage": "mapImage", "LevelText": "levelText", "REnderer": "selectionRenderer",
                "LvCard": "levelCard", "LockImg": "lockImage",
            }[_field]),
            "target_type": _target_type,
            "target_path": _target_path,
            "target_local_id": _target_id,
            "source_path": "Canvas/LevelSelect/" + _level,
            "source_subtree": "LevelSelect",
            "target_subtree": "LevelSelect",
            "dependency_class": "same Canvas subtree",
        })

_LEVEL_SELECTOR_BINDINGS = {
    "title": ("Title", "Canvas/LevelSelect/Top/TitleText", "UnityEngine.UI.Text", "1026763547"),
    "weatherContent": ("WeatherContent", "Canvas/LevelSelect/Top/WetherContent", "UnityEngine.UI.Text", "1087629495"),
    "passNumContent": ("PassNumContent", "Canvas/LevelSelect/Top/PassNumContent", "UnityEngine.UI.Text", "826822903"),
    "passTimeContent": ("PassTimeContent", "Canvas/LevelSelect/Top/PassTimeContent", "UnityEngine.UI.Text", "999496150"),
    "difficulty": ("Difficulty", "Canvas/LevelSelect/Top/HardChange/HardChanceText", "UnityEngine.UI.Text", "1746606177"),
    "iconGroup": ("IconGroup", "Canvas/LevelSelect/Top/MapInfo", "UnityEngine.RectTransform", "4319"),
    "adventureButton": ("AdvcBtn", "Canvas/LevelSelect/AdventureBtn", "UnityEngine.UI.Image", "1630269340"),
    "miniGameButton": ("MiniGBtn", "Canvas/LevelSelect/MiniGameBtn", "UnityEngine.UI.Image", "1007000320"),
    "puzzleButton": ("PuzzBtn", "Canvas/LevelSelect/PuzzleBtn", "UnityEngine.UI.Image", "305257085"),
}
for _new_field, (_old_field, _target_path, _target_type, _target_id) in _LEVEL_SELECTOR_BINDINGS.items():
    MIGRATIONS.append({
        "old_source": ("LevelSelector", _old_field),
        "new_source": ("LevelSelectorPresentationAdapter", _new_field),
        "target_type": _target_type,
        "target_path": _target_path,
        "target_local_id": _target_id,
        "source_path": "Canvas/LevelSelect",
        "source_subtree": "LevelSelect",
        "target_subtree": "LevelSelect",
        "dependency_class": "same Canvas subtree",
    })

_CHAT_TEXT_GROUP_BINDINGS = {
    "rectTransform": ("rectTransform", "Canvas/Chatbox/ViewPort/ChatTextGroup", "UnityEngine.RectTransform", "4016", "same Canvas subtree"),
}
for _old_field, (_new_field, _target_path, _target_type, _target_id, _dependency_class) in _CHAT_TEXT_GROUP_BINDINGS.items():
    MIGRATIONS.append({
        "old_source": ("ChatTextGroup", _old_field),
        "new_source": ("ChatTextGroupPresentationAdapter", _new_field),
        "target_type": _target_type,
        "target_path": _target_path,
        "target_local_id": _target_id,
        "source_path": "Canvas/Chatbox/ViewPort/ChatTextGroup",
        "source_subtree": "Chatbox",
        "target_subtree": "Chatbox" if _dependency_class == "same Canvas subtree" else "",
        "dependency_class": _dependency_class,
    })

_LOG_PANEL_BINDINGS = {
    "logText": ("logText", "Canvas/logPanel/Text (1)", "UnityEngine.UI.Text", "2092101504"),
    "ButtonText": ("buttonText", "Canvas/logPanel/Confirm/Text", "UnityEngine.UI.Text", "1297773574"),
    "Button": ("button", "Canvas/logPanel/Confirm", "UnityEngine.UI.Button", "1554633400"),
}
for _old_field, (_new_field, _target_path, _target_type, _target_id) in _LOG_PANEL_BINDINGS.items():
    MIGRATIONS.append({
        "old_source": ("LogPanel", _old_field),
        "new_source": ("LogPanelPresentationAdapter", _new_field),
        "target_type": _target_type,
        "target_path": _target_path,
        "target_local_id": _target_id,
        "source_path": "Canvas/logPanel",
        "source_subtree": "logPanel",
        "target_subtree": "logPanel",
        "dependency_class": "same Canvas subtree",
    })

_CUSTOM_LEVEL_BINDINGS = {
    "ListContent": ("listContent", "Canvas/CustomLevel/ListPanel/Scroll View/Viewport/Content", "UnityEngine.RectTransform", "422254599"),
    "MapList": ("mapList", "Canvas/CustomLevel/Panel/MapListPanel", "UnityEngine.RectTransform", "4160"),
    "MapListContent": ("mapListContent", "Canvas/CustomLevel/Panel/MapListPanel/Scroll View/Viewport/Content", "UnityEngine.RectTransform", "1560642239"),
    "LvNameText": ("lvNameText", "Canvas/CustomLevel/Panel/LevelName", "UnityEngine.UI.Text", "2026442613"),
    "ThemeText": ("themeText", "Canvas/CustomLevel/Panel/MapThemeText", "UnityEngine.UI.Text", "51451779"),
    "MapText1": ("mapText1", "Canvas/CustomLevel/Panel/MapBtn1/Text ", "UnityEngine.UI.Text", "1388088706"),
    "MapText2": ("mapText2", "Canvas/CustomLevel/Panel/MapBtn2/Text ", "UnityEngine.UI.Text", "293187620"),
    "MapText3": ("mapText3", "Canvas/CustomLevel/Panel/MapBtn3/Text ", "UnityEngine.UI.Text", "1643561955"),
    "LvTypeText": ("lvTypeText", "Canvas/CustomLevel/Panel/LevelType", "UnityEngine.UI.Text", "933543832"),
    "BriefText": ("briefText", "Canvas/CustomLevel/Panel/Notes", "UnityEngine.UI.Text", "946895634"),
    "MapPreview": ("mapPreview", "Canvas/CustomLevel/Panel/Preview", "UnityEngine.UI.Image", "1936700308"),
}
for _old_field, (_new_field, _target_path, _target_type, _target_id) in _CUSTOM_LEVEL_BINDINGS.items():
    MIGRATIONS.append({
        "old_source": ("CustomLevelPanel", _old_field),
        "new_source": ("CustomLevelPanelPresentationAdapter", _new_field),
        "target_type": _target_type,
        "target_path": _target_path,
        "target_local_id": _target_id,
        "source_path": "Canvas/CustomLevel",
        "source_subtree": "CustomLevel",
        "target_subtree": "CustomLevel",
        "dependency_class": "same Canvas subtree",
    })

_CUSTOM_MAP_BINDINGS = {
    "ListContent": ("listContent", "Canvas/CustomMap/ListPanel/Scroll View/Viewport/Content", "UnityEngine.RectTransform", "308557084"),
    "MapNameText": ("mapNameText", "Canvas/CustomMap/Panel/MapName", "UnityEngine.UI.Text", "2134449846"),
    "ThemeText": ("themeText", "Canvas/CustomMap/Panel/MapType", "UnityEngine.UI.Text", "1773168764"),
    "HorizontalText": ("horizontalText", "Canvas/CustomMap/Panel/Horizontal", "UnityEngine.UI.Text", "1396667622"),
    "VerticalText": ("verticalText", "Canvas/CustomMap/Panel/Vertical", "UnityEngine.UI.Text", "295660529"),
    "NotesText": ("notesText", "Canvas/CustomMap/Panel/Notes", "UnityEngine.UI.Text", "2041548127"),
}
for _old_field, (_new_field, _target_path, _target_type, _target_id) in _CUSTOM_MAP_BINDINGS.items():
    MIGRATIONS.append({
        "old_source": ("CustomMapPanel", _old_field),
        "new_source": ("CustomMapPanelPresentationAdapter", _new_field),
        "target_type": _target_type,
        "target_path": _target_path,
        "target_local_id": _target_id,
        "source_path": "Canvas/CustomMap",
        "source_subtree": "CustomMap",
        "target_subtree": "CustomMap",
        "dependency_class": "same Canvas subtree",
    })

_STATS_MANAGER_BINDINGS = {
    "Content": ("content", "Canvas/MoreOption/StatisticsPage/Scroll View/Viewport/Content", "UnityEngine.RectTransform", "333521969"),
    "ScrollView": ("scrollView", "Canvas/MoreOption/StatisticsPage/Scroll View", "UnityEngine.GameObject", "1275728461"),
}
for _old_field, (_new_field, _target_path, _target_type, _target_id) in _STATS_MANAGER_BINDINGS.items():
    MIGRATIONS.append({
        "old_source": ("StatsManager", _old_field),
        "new_source": ("StatsManagerPresentationAdapter", _new_field),
        "target_type": _target_type,
        "target_path": _target_path,
        "target_local_id": _target_id,
        "source_path": "Canvas/MoreOption/StatisticsPage",
        "source_subtree": "MoreOption",
        "target_subtree": "MoreOption",
        "dependency_class": "same Canvas subtree",
    })

_PVP_SELECTOR_BINDINGS = {
    "SkySunImg": ("skySunImg", "Canvas/PvPSelector/SettingPage/SunButton", "UnityEngine.UI.Image", "4090"),
    "SkyMoonImg": ("skyMoonImg", "Canvas/PvPSelector/SettingPage/MoonButton", "UnityEngine.UI.Image", "345784420"),
    "LeftImg": ("leftImg", "Canvas/PvPSelector/LeftImg", "UnityEngine.UI.Image", "771218827"),
    "RightImg": ("rightImg", "Canvas/PvPSelector/RightImg", "UnityEngine.UI.Image", "447963164"),
    "StartPage": ("startPage", "Canvas/PvPSelector/StartPage", "UnityEngine.RectTransform", "3924"),
    "SettingPage": ("settingPage", "Canvas/PvPSelector/SettingPage", "UnityEngine.RectTransform", "4336"),
    "StartBtnTr": ("startBtnTr", "Canvas/PvPSelector/StartPage/StartButton", "UnityEngine.RectTransform", "4248"),
    "SettingBtnTr": ("settingBtnTr", "Canvas/PvPSelector/StartPage/SettingBtn", "UnityEngine.RectTransform", "4132"),
    "TimeInput": ("timeInput", "Canvas/PvPSelector/SettingPage/TimeText/HourInput", "UnityEngine.UI.InputField", "1394429946"),
    "SunNumInput": ("sunNumInput", "Canvas/PvPSelector/SettingPage/StartSunNumText/SunNumInput", "UnityEngine.UI.InputField", "633980990"),
    "ModeTexts.Array.data[0]": ("modeTexts.Array.data[0]", "Canvas/PvPSelector/StartPage/PvPButton/Text1", "UnityEngine.UI.Text", "33270764"),
    "ModeTexts.Array.data[1]": ("modeTexts.Array.data[1]", "Canvas/PvPSelector/StartPage/PvZButton/Text2", "UnityEngine.UI.Text", "954801001"),
    "ModeTexts.Array.data[2]": ("modeTexts.Array.data[2]", "Canvas/PvPSelector/StartPage/ZvZButton/Text3", "UnityEngine.UI.Text", "677633068"),
    "ModeTexts.Array.data[3]": ("modeTexts.Array.data[3]", "Canvas/PvPSelector/StartPage/PZvPZButton/Text4", "UnityEngine.UI.Text", "378636609"),
    "RedNameTexts.Array.data[0]": ("redNameTexts.Array.data[0]", "Canvas/PvPSelector/StartPage/RedList/NameText", "UnityEngine.UI.Text", "651276076"),
    "RedNameTexts.Array.data[1]": ("redNameTexts.Array.data[1]", "Canvas/PvPSelector/StartPage/RedList/NameText (1)", "UnityEngine.UI.Text", "477341612"),
    "RedNameTexts.Array.data[2]": ("redNameTexts.Array.data[2]", "Canvas/PvPSelector/StartPage/RedList/NameText (2)", "UnityEngine.UI.Text", "1273909530"),
    "BlueNameTexts.Array.data[0]": ("blueNameTexts.Array.data[0]", "Canvas/PvPSelector/StartPage/BlueList/NameText", "UnityEngine.UI.Text", "423918493"),
    "BlueNameTexts.Array.data[1]": ("blueNameTexts.Array.data[1]", "Canvas/PvPSelector/StartPage/BlueList/NameText (1)", "UnityEngine.UI.Text", "1507972462"),
    "BlueNameTexts.Array.data[2]": ("blueNameTexts.Array.data[2]", "Canvas/PvPSelector/StartPage/BlueList/NameText (2)", "UnityEngine.UI.Text", "1653418717"),
    "CardNumText": ("cardNumText", "Canvas/PvPSelector/SettingPage/CardNumText/CardNumText2", "UnityEngine.UI.Text", "1656789705"),
}
for _old_field, (_new_field, _target_path, _target_type, _target_id) in _PVP_SELECTOR_BINDINGS.items():
    MIGRATIONS.append({
        "old_source": ("PvPSelector", _old_field),
        "new_source": ("PvPSelectorPresentationAdapter", _new_field),
        "target_type": _target_type,
        "target_path": _target_path,
        "target_local_id": _target_id,
        "source_path": "Canvas/PvPSelector",
        "source_subtree": "PvPSelector",
        "target_subtree": "PvPSelector",
        "dependency_class": "same Canvas subtree",
    })

_CREATE_PANEL_BINDINGS = {
    "OpenBtn": ("openBtn", "Canvas/CreateBtn", "UnityEngine.RectTransform", "4581"),
    "BtnPage": ("btnPage", "Canvas/CreatePanel/MainBtn===", "UnityEngine.RectTransform", "4618"),
    "NormalPage": ("normalPage", "Canvas/CreatePanel/Normal", "UnityEngine.RectTransform", "4490"),
    "TimePage": ("timePage", "Canvas/CreatePanel/TimeWeather", "UnityEngine.RectTransform", "4593"),
    "MapPage": ("mapPage", "Canvas/CreatePanel/Map", "UnityEngine.RectTransform", "4435"),
    "EntityPage": ("entityPage", "Canvas/CreatePanel/Entity", "UnityEngine.RectTransform", "4296"),
    "CustomBtnPage": ("customBtnPage", "Canvas/CreatePanel/CustomMapBtn===", "UnityEngine.RectTransform", "4391"),
    "InfoPage": ("infoPage", "Canvas/CreatePanel/CustomMapInfo", "UnityEngine.RectTransform", "3971"),
    "TilePage": ("tilePage", "Canvas/CreatePanel/CustomMapTile", "UnityEngine.RectTransform", "4333"),
    "DecorationPage": ("decorationPage", "Canvas/CreatePanel/CustomMapDecoration", "UnityEngine.RectTransform", "4441"),
    "StopTimeBox": ("stopTimeBox", "Canvas/CreatePanel/TimeWeather/StopButton", "UnityEngine.UI.Image", "971452368"),
    "WeatherSlider": ("weatherSlider", "Canvas/CreatePanel/TimeWeather/WeatherSlider", "UnityEngine.UI.Slider", "1154229533"),
    "WindSlider": ("windSlider", "Canvas/CreatePanel/TimeWeather/WindSlider", "UnityEngine.UI.Slider", "194762229"),
    "WeatherScaleText": ("weatherScaleText", "Canvas/CreatePanel/TimeWeather/ScaleText2", "UnityEngine.UI.Text", "2018545005"),
    "WindScaleText": ("windScaleText", "Canvas/CreatePanel/TimeWeather/WindScaleText", "UnityEngine.UI.Text", "4239"),
    "SelectedGridText": ("selectedGridText", "Canvas/CreatePanel/Map/SeletedNumText", "UnityEngine.UI.Text", "1183506835"),
    "SelectedPlantText": ("selectedPlantText", "Canvas/CreatePanel/Map/PlantText", "UnityEngine.UI.Text", "630221415"),
    "SelectedZombieText": ("selectedZombieText", "Canvas/CreatePanel/Map/ZombieText", "UnityEngine.UI.Text", "4073"),
    "EntityNameText": ("entityNameText", "Canvas/CreatePanel/Entity/NameText", "UnityEngine.UI.Text", "1850347759"),
    "EntityHpText": ("entityHpText", "Canvas/CreatePanel/Entity/HpValueText", "UnityEngine.UI.Text", "1990977654"),
    "EntityHpInput": ("entityHpInput", "Canvas/CreatePanel/Entity/HpInputField", "UnityEngine.UI.InputField", "2114400728"),
    "EntitySpeedText": ("entitySpeedText", "Canvas/CreatePanel/Entity/SpeedValueText", "UnityEngine.UI.Text", "3850"),
    "SpeedSlider": ("speedSlider", "Canvas/CreatePanel/Entity/SpeedSlider", "UnityEngine.UI.Slider", "1991241122"),
    "EntityAttackText": ("entityAttackText", "Canvas/CreatePanel/Entity/AttackValueText", "UnityEngine.UI.Text", "3861"),
    "AttackSlider": ("attackSlider", "Canvas/CreatePanel/Entity/AttackSlider", "UnityEngine.UI.Slider", "1622776009"),
    "MapNameInput": ("mapNameInput", "Canvas/CreatePanel/CustomMapInfo/NameInputField", "UnityEngine.UI.InputField", "1886078027"),
    "MapBriefInput": ("mapBriefInput", "Canvas/CreatePanel/CustomMapInfo/BriefInputField", "UnityEngine.UI.InputField", "986700555"),
    "SelectedGridText2": ("selectedGridText2", "Canvas/CreatePanel/CustomMapTile/SeletedNumText", "UnityEngine.UI.Text", "1065518107"),
    "HouseTypeText": ("houseTypeText", "Canvas/CreatePanel/CustomMapDecoration/HouseTypeText", "UnityEngine.UI.Text", "1296626223"),
    "FenceTypeText": ("fenceTypeText", "Canvas/CreatePanel/CustomMapDecoration/FenceTypeText", "UnityEngine.UI.Text", "1774049812"),
    "FenceBackTypeText": ("fenceBackTypeText", "Canvas/CreatePanel/CustomMapDecoration/FenceBackTypeText", "UnityEngine.UI.Text", "125443093"),
}
for _old_field, (_new_field, _target_path, _target_type, _target_id) in _CREATE_PANEL_BINDINGS.items():
    _target_subtree = "CreateBtn" if _old_field == "OpenBtn" else "CreatePanel"
    MIGRATIONS.append({
        "old_source": ("CreatePanel", _old_field),
        "new_source": ("CreatePanelPresentationAdapter", _new_field),
        "target_type": _target_type,
        "target_path": _target_path,
        "target_local_id": _target_id,
        "source_path": "Canvas/CreatePanel",
        "source_subtree": "CreatePanel",
        "target_subtree": _target_subtree,
        "dependency_class": "cross-subtree sibling CreateBtn" if _old_field == "OpenBtn" else "same Canvas subtree",
    })

_EXISTING_VIEW_BINDINGS = {
    ("ChatInput", "InputField"): ("ChatInputPresentationAdapter", "inputField", "Canvas/Chatbox/InputField", "Chatbox", "UnityEngine.UI.InputField", "2015389942"),
    ("AddUser", "Errortext"): ("AddUserPresentationAdapter", "errorText", "Canvas/AddUser/Errortext", "AddUser", "UnityEngine.UI.Text", "83239908"),
    ("AddUser", "inputField"): ("AddUserPresentationAdapter", "inputField", "Canvas/AddUser/InputField", "AddUser", "UnityEngine.UI.InputField", "1952922996"),
    ("EditUser", "ConfirmDelete"): ("EditUserPresentationAdapter", "confirmDelete", "Canvas/EditUser/ConfirmDelete", "EditUser", "UnityEngine.GameObject", "1298"),
    ("EditUser", "inputField"): ("EditUserPresentationAdapter", "inputField", "Canvas/EditUser/InputField", "EditUser", "UnityEngine.UI.InputField", "1944933426"),
    ("ConfirmPanel", "TitleText"): ("ConfirmPanelViewAdapter", "titleText", "Canvas/ConfirmPanel/TitleText", "ConfirmPanel", "UnityEngine.UI.Text", "1359486280"),
    ("ConfirmPanel", "ContentText"): ("ConfirmPanelViewAdapter", "contentText", "Canvas/ConfirmPanel/Text (2)", "ConfirmPanel", "UnityEngine.UI.Text", "142026205"),
    ("ConfirmPanel", "WarnText"): ("ConfirmPanelViewAdapter", "warnText", "Canvas/ConfirmPanel/WarnText", "ConfirmPanel", "UnityEngine.UI.Text", "286437799"),
}
for (_old_component, _old_field), (_new_component, _new_field, _target_path, _subtree, _target_type, _target_id) in _EXISTING_VIEW_BINDINGS.items():
    MIGRATIONS.append({
        "old_source": (_old_component, _old_field),
        "new_source": (_new_component, _new_field),
        "target_type": _target_type,
        "target_path": _target_path,
        "target_local_id": _target_id,
        "source_path": _target_path if _subtree == "Chatbox" else "Canvas/" + _subtree,
        "source_subtree": _subtree,
        "target_subtree": _subtree,
        "dependency_class": "same Canvas subtree",
    })

# SetPanel's former serialized fields were split between two scene-owned adapters:
# MoreOption's page controls live on GO653, while SetPanel's own settings controls
# remain on GO1375. The old and new owner paths therefore differ for the first group.
_MORE_OPTION_VIEW_BINDINGS = {
    "AllMoreOptionPage": ("AllMoreOptionPage", "Canvas/MoreOption", "UnityEngine.GameObject", "653"),
    "GrapNoAndroid": ("GrapNoAndroid", "Canvas/MoreOption/GraphicsPage/NoAndroid", "UnityEngine.GameObject", "392"),
    "MOMainPage": ("MOMainPage", "Canvas/MoreOption/MainPage", "UnityEngine.GameObject", "1008"),
    "MOHardPage": ("MOHardPage", "Canvas/MoreOption/HardPage", "UnityEngine.GameObject", "466"),
    "MOGraphicsPage": ("MOGraphicsPage", "Canvas/MoreOption/GraphicsPage", "UnityEngine.GameObject", "642"),
    "MOQuickChatPage": ("MOQuickChatPage", "Canvas/MoreOption/QuickChatPage", "UnityEngine.GameObject", "69"),
    "MOStatisticsPage": ("MOStatisticsPage", "Canvas/MoreOption/StatisticsPage", "UnityEngine.GameObject", "867"),
    "CardSlectorBt": ("CardSlectorBt", "Canvas/MoreOption/MainPage/CardSlector", "UnityEngine.UI.Image", "527426272"),
    "CdDownBt": ("CdDownBt", "Canvas/MoreOption/HardPage/CdDown", "UnityEngine.UI.Image", "1748352746"),
    "LightningBt": ("LightningBt", "Canvas/MoreOption/HardPage/Lightning", "UnityEngine.UI.Image", "1195925874"),
    "NormalSunBt": ("NormalSunBt", "Canvas/MoreOption/HardPage/NormalSun", "UnityEngine.UI.Image", "2090933633"),
    "OpenQChatBt": ("OpenQChatBt", "Canvas/MoreOption/MainPage/QuickChatBtn", "UnityEngine.UI.Image", "1091118306"),
    "RainFogBt": ("RainFogBt", "Canvas/MoreOption/GraphicsPage/RainFog", "UnityEngine.UI.Image", "681113992"),
    "SlowSunBt": ("SlowSunBt", "Canvas/MoreOption/HardPage/SunSlowAuto", "UnityEngine.UI.Image", "397420664"),
    "SunUpBt": ("SunUpBt", "Canvas/MoreOption/HardPage/SunUp", "UnityEngine.UI.Image", "856049969"),
    "VsyncBt": ("VsyncBt", "Canvas/MoreOption/GraphicsPage/Vsync", "UnityEngine.UI.Image", "1188742768"),
    "FrameDisplayBt": ("FrameDisplayBt", "Canvas/MoreOption/MainPage/FrameDisplay", "UnityEngine.UI.Image", "604851318"),
    "FrameText": ("FrameText", "Canvas/MoreOption/GraphicsPage/Frame/Bg/FrameText", "UnityEngine.UI.Text", "748999067"),
    "ResolutionText": ("ResolutionText", "Canvas/MoreOption/GraphicsPage/NoAndroid/Resolution/Bg/1080", "UnityEngine.UI.Text", "1250268743"),
    "QuickChat1": ("QuickChat1", "Canvas/MoreOption/QuickChatPage/Chat1/InputField", "UnityEngine.UI.InputField", "1249337655"),
    "QuickChat2": ("QuickChat2", "Canvas/MoreOption/QuickChatPage/Chat2/InputField2", "UnityEngine.UI.InputField", "517833927"),
    "QuickChat3": ("QuickChat3", "Canvas/MoreOption/QuickChatPage/Chat3/InputField3", "UnityEngine.UI.InputField", "527937618"),
}
for _old_field, (_new_field, _target_path, _target_type, _target_id) in _MORE_OPTION_VIEW_BINDINGS.items():
    MIGRATIONS.append({
        "old_source": ("SetPanel", _old_field),
        "new_source": ("MoreOptionPresentationAdapter", _new_field),
        "old_source_path": "Canvas/SetPanel",
        "new_source_path": "Canvas/MoreOption",
        "source_path": "Canvas/MoreOption",
        "source_subtree": "MoreOption",
        "target_path": _target_path,
        "target_local_id": _target_id,
        "target_type": _target_type,
        "target_subtree": "MoreOption",
        "dependency_class": "same Canvas subtree",
    })

_SET_PANEL_VIEW_BINDINGS = {
    "MusicSlider": ("musicSlider", "Canvas/SetPanel/MusicSlider", "UnityEngine.UI.Slider", "1535995653", "SetPanel"),
    "SoundSlider": ("soundSlider", "Canvas/SetPanel/SoundSlider", "UnityEngine.UI.Slider", "570697298", "SetPanel"),
    "ContinueText": ("continueText", "Canvas/SetPanel/Continue/Text ", "UnityEngine.UI.Text", "800631389", "SetPanel"),
    "ContinueText2": ("continueText2", "Canvas/SetPanel/Continue/Text2", "UnityEngine.UI.Text", "73222524", "SetPanel"),
    "BackMenu": ("backMenu", "Canvas/SetPanel/BackMenu", "UnityEngine.GameObject", "745", "SetPanel"),
    "Restart": ("restart", "Canvas/SetPanel/Restart", "UnityEngine.GameObject", "1016", "SetPanel"),
    "ClientQuit": ("clientQuit", "Canvas/SetPanel/ClientQuit", "UnityEngine.GameObject", "1425", "SetPanel"),
    "MoreOption": ("moreOption", "Canvas/SetPanel/MoreOptionBtn", "UnityEngine.GameObject", "1242", "SetPanel"),
    "FrameDisObj": ("frameDisObj", "Canvas/FrameDisplay", "UnityEngine.GameObject", "954", "FrameDisplay"),
    "FullScreen": ("fullScreen", "Canvas/SetPanel/Fullscreen", "UnityEngine.UI.Image", "1904560102", "SetPanel"),
    "X2Speed": ("x2Speed", "Canvas/SetPanel/2xSpeed", "UnityEngine.UI.Image", "217569509", "SetPanel"),
}
for _old_field, (_new_field, _target_path, _target_type, _target_id, _target_subtree) in _SET_PANEL_VIEW_BINDINGS.items():
    MIGRATIONS.append({
        "old_source": ("SetPanel", _old_field),
        "new_source": ("SetPanelViewAdapter", _new_field),
        "source_path": "Canvas/SetPanel",
        "source_subtree": "SetPanel",
        "target_path": _target_path,
        "target_local_id": _target_id,
        "target_type": _target_type,
        "target_subtree": _target_subtree,
        "dependency_class": "same Canvas subtree" if _target_subtree == "SetPanel" else "other Canvas subtree",
    })

_GLOBAL_EFFECT_VIEW_BINDINGS = (
    ("GobalEffIcon1", "1596335093"),
    ("GobalEffIcon2", "1857098537"),
    ("GobalEffIcon3", "1948989190"),
    ("GobalEffIcon4", "4600"),
    ("GobalEffIcon5", "1196264698"),
    ("GobalEffIcon6", "1170117393"),
)
for _index, (_target_name, _target_id) in enumerate(_GLOBAL_EFFECT_VIEW_BINDINGS):
    MIGRATIONS.append({
        "old_source": ("GobalEffManager", "EffImages.Array.data[%d]" % _index),
        "new_source": ("GlobalEffectViewAdapter", "effImages.Array.data[%d]" % _index),
        "old_source_path": "Canvas/Battle/EffPanel",
        "new_source_path": "Canvas/Battle/EffPanel",
        "source_path": "Canvas/Battle/EffPanel",
        "source_subtree": "Battle",
        "target_path": "Canvas/Battle/EffPanel/" + _target_name,
        "target_local_id": _target_id,
        "target_type": "UnityEngine.UI.Image",
        "target_subtree": "Battle",
        "dependency_class": "same Canvas subtree",
    })

_TIMETABLE_VIEW_BINDINGS = (
    ("TimeText", "timeText", "Canvas/Battle/Timetable/Time", "UnityEngine.UI.Text", "4790"),
    ("WeatherText", "weatherText", "Canvas/Battle/Timetable/Weather", "UnityEngine.UI.Text", "1370891949"),
    ("TemperatureText", "temperatureText", "Canvas/Battle/Timetable/Temperature", "UnityEngine.UI.Text", "1251857427"),
    ("WindText", "windText", "Canvas/Battle/Timetable/WindScale", "UnityEngine.UI.Text", "1886223270"),
    ("WindPointer", "windPointer", "Canvas/Battle/Timetable/WindPointer", "UnityEngine.RectTransform", "4807"),
    ("TemptMeter", "temperatureMeter", "Canvas/Battle/Timetable/TemptMeter", "UnityEngine.UI.Image", "1041341942"),
    ("CurrWeather", "currentWeather", "Canvas/Battle/Timetable/CurrWeather", "UnityEngine.UI.Image", "889728513"),
    ("NextWeather", "nextWeather", "Canvas/Battle/Timetable/NextWeather", "UnityEngine.UI.Image", "1656155659"),
    ("NextWeatherText", "nextWeatherText", "Canvas/Battle/Timetable/NextWeatherText", "UnityEngine.UI.Text", "1153165809"),
    ("NextWeather2", "nextWeather2", "Canvas/Battle/Timetable/NextWeather2", "UnityEngine.UI.Image", "528173925"),
    ("NextWeather2Text", "nextWeather2Text", "Canvas/Battle/Timetable/NextWeather2Text", "UnityEngine.UI.Text", "1141013865"),
)
for _old_field, _new_field, _target_path, _target_type, _target_id in _TIMETABLE_VIEW_BINDINGS:
    MIGRATIONS.append({
        "old_source": ("Timetable", _old_field),
        "new_source": ("TimetableViewAdapter", _new_field),
        "old_source_path": "Canvas/Battle/Timetable",
        "new_source_path": "Canvas/Battle/Timetable",
        "source_path": "Canvas/Battle/Timetable",
        "source_subtree": "Battle",
        "target_path": _target_path,
        "target_local_id": _target_id,
        "target_type": _target_type,
        "target_subtree": "Battle",
        "dependency_class": "same Canvas subtree",
    })

_FLAG_METER_VIEW_BINDINGS = (
    ("Head", "head", "Canvas/Battle/FlagMeter/Head", "UnityEngine.UI.Image", "1330785236"),
    ("MaskImg", "maskImg", "Canvas/Battle/FlagMeter/FullMeter", "UnityEngine.UI.Image", "1082318308"),
    ("SizeMark1", "sizeMark1", "Canvas/Battle/FlagMeter/Mark1", "UnityEngine.RectTransform", "4858"),
    ("SizeMark2", "sizeMark2", "Canvas/Battle/FlagMeter/Mark2", "UnityEngine.RectTransform", "3894"),
    ("SizeMark3", "sizeMark3", "Canvas/Battle/FlagMeter/Mark3", "UnityEngine.RectTransform", "4321"),
    ("name1", "name1", "Canvas/Battle/LvText/LvText2", "UnityEngine.UI.Text", "795245468"),
    ("name2", "name2", "Canvas/Battle/LvText/LvText1", "UnityEngine.UI.Text", "912737642"),
    ("name3", "name3", "Canvas/Battle/LvText", "UnityEngine.UI.Text", "1235774095"),
    ("LvSpText1", "lvSpText1", "Canvas/Battle/FlagMeter/SpLvText", "UnityEngine.UI.Text", "1431906639"),
    ("LvSpText2", "lvSpText2", "Canvas/Battle/FlagMeter/SpLvText/LvText2 (1)", "UnityEngine.UI.Text", "1213788410"),
    ("LvSpText3", "lvSpText3", "Canvas/Battle/FlagMeter/SpLvText/LvText2 (2)", "UnityEngine.UI.Text", "4150"),
    ("NextSubLvText", "nextSubLvText", "Canvas/Battle/FlagMeter/RestBrand/NextSubLv", "UnityEngine.UI.Text", "945275252"),
)
for _old_field, _new_field, _target_path, _target_type, _target_id in _FLAG_METER_VIEW_BINDINGS:
    MIGRATIONS.append({
        "old_source": ("FlagMeter", _old_field),
        "new_source": ("FlagMeterViewAdapter", _new_field),
        "old_source_path": "Canvas/Battle/FlagMeter",
        "new_source_path": "Canvas/Battle/FlagMeter",
        "source_path": "Canvas/Battle/FlagMeter",
        "source_subtree": "Battle",
        "target_path": _target_path,
        "target_local_id": _target_id,
        "target_type": _target_type,
        "target_subtree": "Battle",
        "dependency_class": "same Canvas subtree",
    })

_BIG_TITLE_VIEW_BINDINGS = (
    ("BlackText", "blackText", "Canvas/Battle/BigTitle/Blacktext", "4205"),
    ("TitleText", "titleText", "Canvas/Battle/BigTitle/text", "4411"),
)
for _old_field, _new_field, _target_path, _target_id in _BIG_TITLE_VIEW_BINDINGS:
    MIGRATIONS.append({
        "old_source": ("BigTitle", _old_field),
        "new_source": ("BigTitleViewAdapter", _new_field),
        "old_source_path": "Canvas/Battle/BigTitle",
        "new_source_path": "Canvas/Battle/BigTitle",
        "source_path": "Canvas/Battle/BigTitle",
        "source_subtree": "Battle",
        "target_path": _target_path,
        "target_local_id": _target_id,
        "target_type": "UnityEngine.UI.Text",
        "target_subtree": "Battle",
        "dependency_class": "same Canvas subtree",
    })

_GO_OTHER_MAP_VIEW_BINDINGS = (
    ("GotoMap1", "gotoMap1", "Canvas/Battle/GotoOtherMap/GoOtherMap", "4197"),
    ("GotoMap2", "gotoMap2", "Canvas/Battle/GotoOtherMap/GoOtherMap2", "1408608700"),
)
for _old_field, _new_field, _target_path, _target_id in _GO_OTHER_MAP_VIEW_BINDINGS:
    MIGRATIONS.append({
        "old_source": ("GoOtherMap", _old_field),
        "new_source": ("GoOtherMapViewAdapter", _new_field),
        "old_source_path": "Canvas/Battle/GotoOtherMap",
        "new_source_path": "Canvas/Battle/GotoOtherMap",
        "source_path": "Canvas/Battle/GotoOtherMap",
        "source_subtree": "Battle",
        "target_path": _target_path,
        "target_local_id": _target_id,
        "target_type": "UnityEngine.UI.Image",
        "target_subtree": "Battle",
        "dependency_class": "same Canvas subtree",
    })

_SEED_CHOOSER_VIEW_BINDINGS = (
    ("Pages.Array.data[0]", "pages.Array.data[0]", "Canvas/Battle/SeedChooser/group1", "UnityEngine.RectTransform", "4295"),
    ("Pages.Array.data[1]", "pages.Array.data[1]", "Canvas/Battle/SeedChooser/group2", "UnityEngine.RectTransform", "4605"),
    ("ForGetSizeNc", "forGetSizeNc", "Canvas/Battle/SeedChooser/group1/card", "UIPlantCardNC", "4915"),
    ("ChangeChooserBtn", "changeChooserButton", "Canvas/Battle/SeedChooser/GoZombieButton", "UnityEngine.RectTransform", "4599"),
    ("CallBtn", "callButton", "Canvas/Battle/SeedChooser/ReSelect", "UnityEngine.RectTransform", "4656"),
    ("LookGroundBtn", "lookGroundButton", "Canvas/Battle/SeedChooser/DisplayGround", "UnityEngine.RectTransform", "4114"),
)
for _old_field, _new_field, _target_path, _target_type, _target_id in _SEED_CHOOSER_VIEW_BINDINGS:
    MIGRATIONS.append({
        "old_source": ("SeedChooser", _old_field),
        "new_source": ("ChooserPanelViewAdapter", _new_field),
        "old_source_path": "Canvas/Battle/SeedChooser",
        "new_source_path": "Canvas/Battle/SeedChooser",
        "source_path": "Canvas/Battle/SeedChooser",
        "source_subtree": "Battle",
        "target_path": _target_path,
        "target_local_id": _target_id,
        "target_type": _target_type,
        "target_subtree": "Battle",
        "dependency_class": "same Canvas subtree",
    })

_ZOMBIE_CHOOSER_VIEW_BINDINGS = (
    ("Pages.Array.data[0]", "pages.Array.data[0]", "Canvas/Battle/ZombieChooser/group1", "UnityEngine.RectTransform", "4689"),
    ("ForGetSizeNc", "forGetSizeNc", "Canvas/Battle/ZombieChooser/group1/card 2", "UIPlantCardNC", "5386"),
    ("ChangeChooserBtn", "changeChooserButton", "Canvas/Battle/ZombieChooser/GoPlantButton", "UnityEngine.RectTransform", "3993"),
    ("CallBtn", "callButton", "Canvas/Battle/ZombieChooser/ReSelect", "UnityEngine.RectTransform", "4097"),
    ("LookGroundBtn", "lookGroundButton", "Canvas/Battle/ZombieChooser/DisplayGround", "UnityEngine.RectTransform", "4834"),
)
for _old_field, _new_field, _target_path, _target_type, _target_id in _ZOMBIE_CHOOSER_VIEW_BINDINGS:
    MIGRATIONS.append({
        "old_source": ("ZombieChooser", _old_field),
        "new_source": ("ChooserPanelViewAdapter", _new_field),
        "old_source_path": "Canvas/Battle/ZombieChooser",
        "new_source_path": "Canvas/Battle/ZombieChooser",
        "source_path": "Canvas/Battle/ZombieChooser",
        "source_subtree": "Battle",
        "target_path": _target_path,
        "target_local_id": _target_id,
        "target_type": _target_type,
        "target_subtree": "Battle",
        "dependency_class": "same Canvas subtree",
    })

_PLAYER_SHOW_VIEW_BINDINGS = (
    ("Canvas/Battle/PlayerList/PlayerShow", "State", "state", "Canvas/Battle/PlayerList/PlayerShow/State", "UnityEngine.UI.Image", "329622703"),
    ("Canvas/Battle/PlayerList/PlayerShow", "MapSprite", "mapSprite", "Canvas/Battle/PlayerList/PlayerShow/MapSprite", "UnityEngine.UI.Image", "927588019"),
    ("Canvas/Battle/PlayerList/PlayerShow", "nameText", "nameText", "Canvas/Battle/PlayerList/PlayerShow/PlayerName", "UnityEngine.UI.Text", "2093904594"),
    ("Canvas/Battle/PlayerList/PlayerShow2", "State", "state", "Canvas/Battle/PlayerList/PlayerShow2/State", "UnityEngine.UI.Image", "1437482179"),
    ("Canvas/Battle/PlayerList/PlayerShow2", "MapSprite", "mapSprite", "Canvas/Battle/PlayerList/PlayerShow2/MapSprite", "UnityEngine.UI.Image", "1202553517"),
    ("Canvas/Battle/PlayerList/PlayerShow2", "nameText", "nameText", "Canvas/Battle/PlayerList/PlayerShow2/PlayerName", "UnityEngine.UI.Text", "1606813771"),
    ("Canvas/Battle/PlayerList/PlayerShow3", "State", "state", "Canvas/Battle/PlayerList/PlayerShow3/State", "UnityEngine.UI.Image", "1324607855"),
    ("Canvas/Battle/PlayerList/PlayerShow3", "MapSprite", "mapSprite", "Canvas/Battle/PlayerList/PlayerShow3/MapSprite", "UnityEngine.UI.Image", "2067683584"),
    ("Canvas/Battle/PlayerList/PlayerShow3", "nameText", "nameText", "Canvas/Battle/PlayerList/PlayerShow3/PlayerName", "UnityEngine.UI.Text", "1482706695"),
    ("Canvas/Battle/PlayerList/PlayerShow4", "State", "state", "Canvas/Battle/PlayerList/PlayerShow4/State", "UnityEngine.UI.Image", "939135169"),
    ("Canvas/Battle/PlayerList/PlayerShow4", "MapSprite", "mapSprite", "Canvas/Battle/PlayerList/PlayerShow4/MapSprite", "UnityEngine.UI.Image", "1063993273"),
    ("Canvas/Battle/PlayerList/PlayerShow4", "nameText", "nameText", "Canvas/Battle/PlayerList/PlayerShow4/PlayerName", "UnityEngine.UI.Text", "769108209"),
)
for _source_path, _old_field, _new_field, _target_path, _target_type, _target_id in _PLAYER_SHOW_VIEW_BINDINGS:
    MIGRATIONS.append({
        "old_source": ("PlayerShow", _old_field),
        "new_source": ("PlayerShowViewAdapter", _new_field),
        "old_source_path": _source_path,
        "new_source_path": _source_path,
        "source_path": _source_path,
        "source_subtree": "Battle",
        "target_path": _target_path,
        "target_local_id": _target_id,
        "target_type": _target_type,
        "target_subtree": "Battle",
        "dependency_class": "same Canvas subtree",
    })

_ONLINE_SEED_BANK_VIEW_BINDINGS = (
    ("Canvas/Battle/PlayerList/PlayerShow/group/CardPanel", "Canvas/Battle/PlayerList/PlayerShow/group/CardPanel/group", "4791"),
    ("Canvas/Battle/PlayerList/PlayerShow2/group/CardPanel", "Canvas/Battle/PlayerList/PlayerShow2/group/CardPanel/group", "1437136681"),
    ("Canvas/Battle/PlayerList/PlayerShow3/group/CardPanel", "Canvas/Battle/PlayerList/PlayerShow3/group/CardPanel/group", "1607288483"),
    ("Canvas/Battle/PlayerList/PlayerShow4/group/CardPanel", "Canvas/Battle/PlayerList/PlayerShow4/group/CardPanel/group", "345211205"),
)
for _source_path, _target_path, _target_id in _ONLINE_SEED_BANK_VIEW_BINDINGS:
    MIGRATIONS.append({
        "old_source": ("OnlineSeedBank", "group"),
        "new_source": ("OnlineSeedBankViewAdapter", "group"),
        "old_source_path": _source_path,
        "new_source_path": _source_path,
        "source_path": _source_path,
        "source_subtree": "Battle",
        "target_path": _target_path,
        "target_local_id": _target_id,
        "target_type": "UnityEngine.RectTransform",
        "target_subtree": "Battle",
        "dependency_class": "same Canvas subtree",
    })

_START_BUTTON_VIEW_BINDINGS = (
    ("Canvas/Battle/SeedChooser/StartButton", "Canvas/Battle/SeedChooser/StartButton/StartText", "1654311557"),
    ("Canvas/Battle/ZombieChooser/StartButton", "Canvas/Battle/ZombieChooser/StartButton/StartText", "2016211445"),
)
for _source_path, _target_path, _target_id in _START_BUTTON_VIEW_BINDINGS:
    MIGRATIONS.append({
        "old_source": ("StartButton", "StartText"),
        "new_source": ("StartButtonViewAdapter", "startText"),
        "old_source_path": _source_path,
        "new_source_path": _source_path,
        "source_path": _source_path,
        "source_subtree": "Battle",
        "target_path": _target_path,
        "target_local_id": _target_id,
        "target_type": "UnityEngine.UI.Text",
        "target_subtree": "Battle",
        "dependency_class": "same Canvas subtree",
    })

_CHOOSER_PORT_BATTLE_ROOT_BINDINGS = (
    ("seedChooser", "Canvas/Battle/SeedChooser", "5330", "SeedChooser"),
    ("zombieChooser", "Canvas/Battle/ZombieChooser", "4972", "ZombieChooser"),
)
for _property, _target_path, _target_id, _target_type in _CHOOSER_PORT_BATTLE_ROOT_BINDINGS:
    MIGRATIONS.append({
        "old_source": ("ChooserPresentationAdapter", _property),
        "new_source": ("ChooserPresentationAdapter", _property),
        "old_source_path": "Canvas",
        "new_source_path": "Canvas/Battle",
        "source_path": "Canvas/Battle",
        "source_subtree": "Battle",
        "target_path": _target_path,
        "target_local_id": _target_id,
        "target_type": _target_type,
        "target_subtree": "Battle",
        "dependency_class": "same Canvas subtree",
    })

MIGRATIONS.append({
    "old_source": ("UIFocusOverlayAdapter", "overlayRoot"),
    "new_source": ("UIFocusOverlayAdapter", "overlayRoot"),
    "old_source_path": "Canvas",
    "new_source_path": "Canvas/BackPanel",
    "source_path": "Canvas/BackPanel",
    "source_subtree": "BackPanel",
    "target_path": "Canvas/BackPanel",
    "target_local_id": "1243",
    "target_type": "UnityEngine.GameObject",
    "target_subtree": "BackPanel",
    "dependency_class": "same Canvas subtree",
})

_BATTLE_ENTRY_BATTLE_ROOT_BINDINGS = (
    ("shovel", "Canvas/Battle/Shovel", "4912", "Shovel", "Battle/Shovel", "same Canvas subtree"),
    ("glove", "Canvas/Inicio/Glove", "5019", "Glove", "Inicio/Glove", "other Canvas subtree"),
    ("createPanel", "Canvas/CreatePanel", "5274", "CreatePanel", "CreatePanel", "other Canvas subtree"),
)
for _property, _target_path, _target_id, _target_type, _target_subtree, _dependency_class in _BATTLE_ENTRY_BATTLE_ROOT_BINDINGS:
    MIGRATIONS.append({
        "old_source": ("BattleEntryPresentationAdapter", _property),
        "new_source": ("BattleEntryPresentationAdapter", _property),
        "old_source_path": "Canvas",
        "new_source_path": "Canvas/Battle",
        "source_path": "Canvas/Battle",
        "source_subtree": "Battle",
        "target_path": _target_path,
        "target_local_id": _target_id,
        "target_type": _target_type,
        "target_subtree": _target_subtree,
        "dependency_class": _dependency_class,
    })

EXTERNAL_ASSET_MIGRATIONS = [{
    "old_source": ("LevelSelector", "IconPrefab"),
    "new_source": ("LevelSelectorPresentationAdapter", "iconPrefab"),
    "source_path": "Canvas/LevelSelect",
    "source_subtree": "LevelSelect",
    "target_path": "Assets/GameObject/MapInfoIcon.prefab",
    "target_type": "UnityEngine.GameObject",
    "target_local_id": "1709254077376921",
    "reference_name": "MapInfoIcon",
}, {
    "old_source": ("Glove", "AllGlove1"),
    "new_source": ("GloveViewAdapter", "allGlove1"),
    "source_path": "Canvas/Inicio/Glove",
    "source_subtree": "Inicio",
    "target_path": "Assets/Sprite/AllGlove1.asset",
    "target_type": "UnityEngine.Sprite",
    "target_local_id": "21300000",
    "reference_name": "AllGlove1",
}, {
    "old_source": ("Glove", "AllGlove2"),
    "new_source": ("GloveViewAdapter", "allGlove2"),
    "source_path": "Canvas/Inicio/Glove",
    "source_subtree": "Inicio",
    "target_path": "Assets/Sprite/AllGlove2.asset",
    "target_type": "UnityEngine.Sprite",
    "target_local_id": "21300000",
    "reference_name": "AllGlove2",
}, {
    "old_source": ("Glove", "PlantGlove1"),
    "new_source": ("GloveViewAdapter", "plantGlove1"),
    "source_path": "Canvas/Inicio/Glove",
    "source_subtree": "Inicio",
    "target_path": "Assets/Sprite/PlantGlove1.asset",
    "target_type": "UnityEngine.Sprite",
    "target_local_id": "21300000",
    "reference_name": "PlantGlove1",
}, {
    "old_source": ("Glove", "PlantGlove2"),
    "new_source": ("GloveViewAdapter", "plantGlove2"),
    "source_path": "Canvas/Inicio/Glove",
    "source_subtree": "Inicio",
    "target_path": "Assets/Sprite/PlantGlove2.asset",
    "target_type": "UnityEngine.Sprite",
    "target_local_id": "21300000",
    "reference_name": "PlantGlove2",
}, {
    "old_source": ("Glove", "ZombieGlove1"),
    "new_source": ("GloveViewAdapter", "zombieGlove1"),
    "source_path": "Canvas/Inicio/Glove",
    "source_subtree": "Inicio",
    "target_path": "Assets/Sprite/ZombieGlove1.asset",
    "target_type": "UnityEngine.Sprite",
    "target_local_id": "21300000",
    "reference_name": "ZombieGlove1",
}, {
    "old_source": ("Glove", "ZombieGlove2"),
    "new_source": ("GloveViewAdapter", "zombieGlove2"),
    "source_path": "Canvas/Inicio/Glove",
    "source_subtree": "Inicio",
    "target_path": "Assets/Sprite/ZombieGlove2.asset",
    "target_type": "UnityEngine.Sprite",
    "target_local_id": "21300000",
    "reference_name": "ZombieGlove2",
}, {
    "old_source": ("ChatTextGroup", "ChatTextPrefab"),
    "new_source": ("ChatTextGroupPresentationAdapter", "chatTextPrefab"),
    "source_path": "Canvas/Chatbox/ViewPort/ChatTextGroup",
    "source_subtree": "Chatbox",
    "target_path": "Assets/GameObject/ChatText.prefab",
    "target_type": "UnityEngine.GameObject",
    "target_local_id": "1709254077376921",
    "reference_name": "ChatText",
}, {
    "old_source": ("CustomLevelPanel", "OptionPrefab"),
    "new_source": ("CustomLevelPanelPresentationAdapter", "optionPrefab"),
    "source_path": "Canvas/CustomLevel",
    "source_subtree": "CustomLevel",
    "target_path": "Assets/GameObject/CustomMapOption.prefab",
    "target_type": "UnityEngine.GameObject",
    "target_local_id": "1709254077376921",
    "reference_name": "CustomMapOption",
}, {
    "old_source": ("CustomMapPanel", "OptionPrefab"),
    "new_source": ("CustomMapPanelPresentationAdapter", "optionPrefab"),
    "source_path": "Canvas/CustomMap",
    "source_subtree": "CustomMap",
    "target_path": "Assets/GameObject/CustomMapOption.prefab",
    "target_type": "UnityEngine.GameObject",
    "target_local_id": "1709254077376921",
    "reference_name": "CustomMapOption",
}, {
    "old_source": ("StatsManager", "StatsDisPreFab"),
    "new_source": ("StatsManagerPresentationAdapter", "statsDisPreFab"),
    "source_path": "Canvas/MoreOption/StatisticsPage",
    "source_subtree": "MoreOption",
    "target_path": "Assets/GameObject/StatsContent.prefab",
    "target_type": "UnityEngine.GameObject",
    "target_local_id": "1709254077376921",
    "reference_name": "StatsContent",
}, {
    "old_source": ("PvPSelector", "Plant"),
    "new_source": ("PvPSelectorPresentationAdapter", "plant"),
    "source_path": "Canvas/PvPSelector",
    "source_subtree": "PvPSelector",
    "target_path": "Assets/Sprite/PvPsunflowerHead.asset",
    "target_type": "UnityEngine.Sprite",
    "target_local_id": "21300000",
    "reference_name": "PvPsunflowerHead",
}, {
    "old_source": ("PvPSelector", "Zombie"),
    "new_source": ("PvPSelectorPresentationAdapter", "zombie"),
    "source_path": "Canvas/PvPSelector",
    "source_subtree": "PvPSelector",
    "target_path": "Assets/Sprite/PvPzombieHead.asset",
    "target_type": "UnityEngine.Sprite",
    "target_local_id": "21300000",
    "reference_name": "PvPzombieHead",
}, {
    "old_source": ("PvPSelector", "PlantAndZombie"),
    "new_source": ("PvPSelectorPresentationAdapter", "plantAndZombie"),
    "source_path": "Canvas/PvPSelector",
    "source_subtree": "PvPSelector",
    "target_path": "Assets/Sprite/PvPtwoHead.asset",
    "target_type": "UnityEngine.Sprite",
    "target_local_id": "21300000",
    "reference_name": "PvPtwoHead",
}]

REMOVED_FIELDS = {
    ("UIManager", "lvManager"),
    ("UIManager", "BattleUI"),
    ("UIManager", "LastStandBtn"),
    ("UIManager", "ChatBox"),
    ("UIManager", "chatInput"),
    ("UIManager", "ConfirmPanel"),
    ("UIManager", "LogPanel"),
    ("UIManager", "OutChatBox"),
    ("UIManager", "OpenChatButton"),
    ("UIManager", "SetPanel"),
    ("UIManager", "OverPanel"),
    ("UIManager", "QuickChatGroup"),
    ("UIManager", "audioManager"),
    ("UIManager", "gameManager"),
    ("SeedChooser", "lv"),
    ("SeedChooser", "lvManager"),
    ("Timetable", "lv"),
    ("Timetable", "normalSprite"),
    ("Timetable", "volume"),
    ("SeedChooser", "seedBank"),
    ("SeedChooser", "cameraControl"),
    ("FlagMeter", "gameManager"),
    ("FlagMeter", "lvManager"),
    ("FlagMeter", "lv"),
    ("FlagMeter", "socketServer"),
    ("BattlePlayerList", "HammerAnims.Array.data[0]"),
    ("BattlePlayerList", "HammerAnims.Array.data[1]"),
    ("BattlePlayerList", "HammerAnims.Array.data[2]"),
    ("BattlePlayerList", "HammerAnims.Array.data[3]"),
    ("BattlePlayerList", "ShovelAnims.Array.data[0]"),
    ("BattlePlayerList", "ShovelAnims.Array.data[1]"),
    ("BattlePlayerList", "ShovelAnims.Array.data[2]"),
    ("BattlePlayerList", "ShovelAnims.Array.data[3]"),
}

PRESERVED_FIELDS = (
    ("BattleEntryPresentationAdapter", "lastStandButton", "UnityEngine.GameObject", "Canvas/Battle/LastStandBtn", "1022", "Battle", "Canvas/Battle", "Battle", "same Canvas subtree"),
)


def local_id(global_id):
    parts = (global_id or "").split("-")
    return parts[-2] if len(parts) >= 3 else ""


def refreshed_row(graph_row, migration):
    new_source_path = migration.get("new_source_path", migration.get("source_path", "Canvas"))
    if (graph_row["scene_path"] != "Assets/Scenes/GameplayUI.unity" or
            graph_row["source_root"] != "Canvas" or
            graph_row["source_gameobject_path"] != new_source_path or
            graph_row["source_component_type"] != migration["new_source"][0] or
            graph_row["property_path"] != migration["new_source"][1] or
            graph_row["target_type"] != migration["target_type"] or
            graph_row["target_gameobject_path"] != migration["target_path"]):
        raise ValueError("Exact Unity graph no longer describes the expected Canvas view binding: %r" % (migration["new_source"],))
    target_local_id = local_id(graph_row["target_component_file_id"]) or local_id(graph_row["target_gameobject_file_id"])
    if target_local_id != migration["target_local_id"]:
        raise ValueError("Canvas view target component/GameObject identity changed: %r" % (migration["new_source"],))
    target_subtree = migration.get("target_subtree", migration["target_path"].split("/", 1)[1])
    return {
        "scene": graph_row["scene_path"],
        "source_subtree": migration.get("source_subtree", "<CanvasRoot>"),
        "source_gameobject_file_id": local_id(graph_row["source_gameobject_file_id"]),
        "source_gameobject_path": graph_row["source_gameobject_path"],
        "source_component": graph_row["source_component_type"],
        "source_property": graph_row["property_path"],
        "reference_name": graph_row["target_name"],
        "reference_type": graph_row["target_type"],
        "reference_path": graph_row["target_asset_path"],
        "target_paths": graph_row["target_gameobject_path"],
        "target_fileids": target_local_id,
        "target_root_candidates": "Canvas",
        "target_canvas_subtree_candidates": target_subtree,
        "target_type_match_count": "1",
        "target_name_match_count": "1",
        "target_match_status": "unique type match",
        "dependency_class": migration.get("dependency_class", "other Canvas subtree"),
    }


def refresh_text(raw_inventory, graph_rows):
    has_bom = raw_inventory.startswith(b"\xef\xbb\xbf")
    text = raw_inventory.decode("utf-8-sig")
    lines = text.splitlines(keepends=True)
    if not lines:
        raise ValueError("Canvas field inventory is empty")
    header = next(csv.reader([lines[0]]))
    if header != FIELDS:
        raise ValueError("Canvas field inventory schema changed")

    parsed_rows = {}
    for index, line in enumerate(lines[1:], start=1):
        values = next(csv.reader([line]))
        if len(values) != len(FIELDS):
            raise ValueError("Canvas field inventory row has an unexpected column count at line %d" % (index + 1))
        parsed_rows[index] = dict(zip(FIELDS, values))

    replacements = {}
    removed_indices = set()
    # The complete Canvas hierarchy was moved from level0 into GameplayUI with
    # persistent fileIDs preserved. Keep this extracted inventory on its real owner scene.
    for index, row in parsed_rows.items():
        if row["scene"] == "Assets/Scenes/level0.unity":
            refreshed = dict(row)
            refreshed["scene"] = "Assets/Scenes/GameplayUI.unity"
            replacements[index] = refreshed

    for source_component, source_property in REMOVED_FIELDS:
        old_indices = [
            i for i, row in parsed_rows.items()
            if (row["source_component"], row["source_property"]) == (source_component, source_property)
        ]
        exact = [
            row for row in graph_rows
            if row["scene_path"] == "Assets/Scenes/GameplayUI.unity"
            and row["source_component_type"] == source_component
            and row["property_path"] == source_property
        ]
        if exact:
            raise ValueError("A removed runtime property still has a serialized scene binding: %r" % ((source_component, source_property),))
        if len(old_indices) > 1:
            raise ValueError("Canvas field inventory contains duplicate removed-owner rows: %r" % ((source_component, source_property),))
        removed_indices.update(old_indices)

    appended_rows = []
    for preserved in PRESERVED_FIELDS:
        source_component, source_property, target_type, target_path, target_id, target_subtree = preserved[:6]
        source_path = preserved[6] if len(preserved) > 6 else "Canvas"
        source_subtree = preserved[7] if len(preserved) > 7 else "<CanvasRoot>"
        dependency_class = preserved[8] if len(preserved) > 8 else "other Canvas subtree"
        exact = [
            row for row in graph_rows
            if row["scene_path"] == "Assets/Scenes/GameplayUI.unity"
            and row["source_root"] == "Canvas"
            and row["source_gameobject_path"] == source_path
            and row["source_component_type"] == source_component
            and row["property_path"] == source_property
            and row["target_type"] == target_type
            and row["target_gameobject_path"] == target_path
        ]
        if len(exact) != 1:
            raise ValueError("Expected exactly one exact graph binding for preserved Canvas field %r" % ((source_component, source_property),))
        migration = {
            "new_source": (source_component, source_property),
            "source_path": source_path,
            "source_subtree": source_subtree,
            "target_type": target_type,
            "target_path": target_path,
            "target_local_id": target_id,
            "target_subtree": target_subtree,
            "dependency_class": dependency_class,
        }
        expected = refreshed_row(exact[0], migration)
        old_indices = [
            index for index, row in parsed_rows.items()
            if (row["source_component"], row["source_property"]) == (source_component, source_property)
        ]
        if len(old_indices) > 1:
            raise ValueError("Canvas field inventory contains duplicate preserved UIManager rows: %r" % ((source_component, source_property),))
        if not old_indices:
            appended_rows.append(expected)
        elif parsed_rows[old_indices[0]] != expected:
            replacements[old_indices[0]] = expected

    for migration in MIGRATIONS:
        old_source = migration["old_source"]
        new_source = migration["new_source"]
        old_source_path = migration.get("old_source_path", migration.get("source_path", "Canvas"))
        new_source_path = migration.get("new_source_path", migration.get("source_path", "Canvas"))
        old_indices = [i for i, row in parsed_rows.items()
                       if (row["source_component"], row["source_property"]) == old_source
                       and row["source_gameobject_path"] == old_source_path]
        new_indices = [i for i, row in parsed_rows.items()
                       if (row["source_component"], row["source_property"]) == new_source
                       and row["source_gameobject_path"] == new_source_path]
        exact = [row for row in graph_rows
                 if row["scene_path"] == "Assets/Scenes/GameplayUI.unity"
                 and row["source_component_type"] == new_source[0]
                 and row["property_path"] == new_source[1]
                 and row["source_gameobject_path"] == new_source_path
                 and row["target_gameobject_path"] == migration["target_path"]]
        if len(exact) != 1:
            raise ValueError("Expected exactly one exact graph binding for %r" % (new_source,))
        expected = refreshed_row(exact[0], migration)
        if len(old_indices) == 1 and not new_indices:
            replacements[old_indices[0]] = expected
        elif len(old_indices) == 1 and len(new_indices) == 1:
            if parsed_rows[new_indices[0]] != expected:
                replacements[new_indices[0]] = expected
            removed_indices.add(old_indices[0])
        elif not old_indices and len(new_indices) == 1:
            if parsed_rows[new_indices[0]] != expected:
                existing = dict(parsed_rows[new_indices[0]])
                existing["scene"] = expected["scene"]
                if existing == expected:
                    replacements[new_indices[0]] = expected
                else:
                    raise ValueError("Canvas field inventory has a stale extracted-owner row: %r" % (new_source,))
        elif not old_indices and not new_indices:
            appended_rows.append(expected)
        else:
            raise ValueError("Canvas field inventory has duplicate, missing or mixed ownership rows: %r" % (new_source,))

    for migration in EXTERNAL_ASSET_MIGRATIONS:
        old_source = migration["old_source"]
        new_source = migration["new_source"]
        source_owner_rows = [row for row in graph_rows
                             if row["scene_path"] == "Assets/Scenes/GameplayUI.unity"
                             and row["source_component_type"] == new_source[0]
                             and row["source_gameobject_path"] == migration["source_path"]
                             and row["property_path"] == "m_GameObject"
                             and row["target_kind"] == "scene-object"]
        if len(source_owner_rows) != 1:
            raise ValueError("Expected exactly one owning GameObject graph binding for external-asset view owner %r" % (new_source,))
        source_gameobject_file_id = source_owner_rows[0]["target_local_file_id"]
        old_indices = [i for i, row in parsed_rows.items()
                       if (row["source_component"], row["source_property"]) == old_source
                       and row["source_gameobject_path"] == migration["source_path"]]
        new_indices = [i for i, row in parsed_rows.items()
                       if (row["source_component"], row["source_property"]) == new_source
                       and row["source_gameobject_path"] == migration["source_path"]]
        expected = {
            "scene": "Assets/Scenes/GameplayUI.unity",
            "source_subtree": migration["source_subtree"],
            "source_gameobject_file_id": source_gameobject_file_id,
            "source_gameobject_path": migration["source_path"],
            "source_component": new_source[0],
            "source_property": new_source[1],
            "reference_name": migration["reference_name"],
            "reference_type": migration["target_type"],
            "reference_path": migration["target_path"],
            "target_paths": "",
            "target_fileids": migration["target_local_id"],
            "target_root_candidates": "",
            "target_canvas_subtree_candidates": "",
            "target_type_match_count": "0",
            "target_name_match_count": "0",
            "target_match_status": "external asset",
            "dependency_class": "external asset",
        }
        if len(old_indices) == 1 and not new_indices:
            replacements[old_indices[0]] = expected
        elif not old_indices and len(new_indices) == 1:
            if parsed_rows[new_indices[0]] != expected:
                existing = dict(parsed_rows[new_indices[0]])
                existing["scene"] = expected["scene"]
                existing["source_gameobject_file_id"] = expected["source_gameobject_file_id"]
                if existing == expected:
                    replacements[new_indices[0]] = expected
                else:
                    raise ValueError("Canvas field inventory has a stale external-asset owner row: %r" % (new_source,))
        else:
            raise ValueError("Canvas field inventory has duplicate, missing or mixed external-asset ownership rows: %r" % (new_source,))

    if not replacements and not removed_indices and not appended_rows:
        return raw_inventory, False

    for index, expected in replacements.items():
        ending = "\r\n" if lines[index].endswith("\r\n") else "\n"
        buffer = io.StringIO()
        writer = csv.writer(buffer, quoting=csv.QUOTE_ALL, lineterminator=ending)
        writer.writerow([expected[field] for field in FIELDS])
        lines[index] = buffer.getvalue()

    lines = [line for index, line in enumerate(lines) if index not in removed_indices]
    output_text = "".join(lines)
    if appended_rows:
        buffer = io.StringIO()
        writer = csv.writer(buffer, quoting=csv.QUOTE_ALL, lineterminator="\n")
        for row in appended_rows:
            writer.writerow([row[field] for field in FIELDS])
        output_text += buffer.getvalue()
    output = output_text.encode("utf-8")
    if has_bom:
        output = b"\xef\xbb\xbf" + output
    return output, True



def write_summary():
    with INVENTORY.open("r", encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.DictReader(stream))
    groups = defaultdict(list)
    for row in rows:
        groups[row["source_subtree"]].append(row)

    fields = [
        "source_subtree", "field_references", "unique_type_matches", "unique_name_only",
        "internal_same_subtree", "internal_other_subtree", "cross_root", "external_assets",
        "ambiguous", "unresolved", "target_roots",
    ]
    with SUMMARY.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=fields, lineterminator="\n")
        writer.writeheader()
        for source in sorted(groups, key=lambda value: (value.casefold(), value)):
            group = groups[source]
            roots = sorted(
                {value for row in group for value in row["target_root_candidates"].split(";") if value},
                key=lambda value: (value.casefold(), value),
            )
            writer.writerow({
                "source_subtree": source,
                "field_references": len(group),
                "unique_type_matches": sum(row["target_match_status"] == "unique type match" for row in group),
                "unique_name_only": sum(row["target_match_status"] == "unique name only" for row in group),
                "internal_same_subtree": sum(row["dependency_class"] == "same Canvas subtree" for row in group),
                "internal_other_subtree": sum(row["dependency_class"] == "other Canvas subtree" for row in group),
                "cross_root": sum(row["dependency_class"] == "cross-root scene dependency" for row in group),
                "external_assets": sum(row["dependency_class"] == "external asset" for row in group),
                "ambiguous": sum(row["dependency_class"] == "ambiguous" for row in group),
                "unresolved": sum(row["dependency_class"] == "unresolved" for row in group),
                "target_roots": ";".join(roots),
            })


def main():
    with GRAPH.open("r", encoding="utf-8-sig", newline="") as stream:
        graph_rows = list(csv.DictReader(stream))
    updated, changed = refresh_text(INVENTORY.read_bytes(), graph_rows)
    if changed:
        INVENTORY.write_bytes(updated)
    write_summary()
    print("Canvas extracted view-owner rows:", "updated" if changed else "already current")


if __name__ == "__main__":
    main()
