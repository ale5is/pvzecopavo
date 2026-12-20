# BattleUI and LastStandBtn resolved through the inactive Battle adapter ? 2026-12-20

## Runtime ownership

- `BattleEntryPresentationAdapter` component `1776070185` remains on the existing inactive Battle GameObject `1153`; its script GUID and component fileID are unchanged.
- The adapter now exposes `BattleRoot => gameObject` and serializes one additional field, `lastStandButton`, to the original LastStandBtn GameObject `1022`. Its existing Shovel `4912`, Glove `5019` and CreatePanel `5274` references remain unchanged.
- `IBattleEntryPresentation` now exposes read-only `BattleRoot` and `LastStandButton` properties in addition to `OpenBattleUI()`.
- `UIManager.BattleUI` and `UIManager.LastStandBtn` are read-only compatibility properties backed by the cached `IBattleEntryPresentation` provider. The old serialized fields were removed; all existing `UIManager.Instance.BattleUI` / `LastStandBtn` read callsites remain source-compatible. No assignments to either old field existed in `Assets`.

## Why inactive ownership is safe

- `UIManager.Awake` resolves the provider with `GetComponentsInChildren<MonoBehaviour>(true)`, so it finds the adapter under inactive Battle and caches it before any `Start` methods or Battle activation.
- The adapter has no Awake/OnEnable/OnDisable lifecycle dependency. `BattleRoot` is the adapter's own GameObject; `LastStandButton` is a stable serialized child reference.
- `UIManager.Start` continues to hide LastStand through the compatibility property. `InitializeBattleUIOnSceneStart` continues to activate/deactivate the original Battle root through `BattleUI`; `LVManager` callsites are unchanged.
- Battle remains `activeSelf=false` at startup. LastStandBtn remains `activeSelf=true` but `activeInHierarchy=false` beneath Battle. Its one persistent Button callback still targets UIManager component `5764`, method `StartLastStand`.
- The Editor fixture creates an inactive Battle provider and an activeSelf LastStand child, invokes the same provider resolver used by Awake, and verifies both properties remain usable without activating Battle.

## Exact serialized scene delta

- UIManager component `5764` on Canvas GO `914`: removed `BattleUI: {fileID: 1153}` and `LastStandBtn: {fileID: 1022}`.
- BattleEntryPresentationAdapter component `1776070185` on Battle GO `1153`: added `lastStandButton: {fileID: 1022}`.
- No GameObject, Transform, component, persistent event, Animator, or asset was recreated. The final `GameplayUI.unity` diff is exactly **one added YAML line and two removed YAML lines**; no Unity save/re-serialization churn remains.
- `.gitattributes` now pins `*.unity text eol=lf`, matching Unity's serialized scene format and keeping line-sensitive Editor validators deterministic on Windows.

## Inventory impact

- Canvas field inventory: **419 rows**, down from 420 after the QuickChatGroup de-duplication. UIManager now retains only three serialized view bindings: `SetPanel` `6204`, `chatInput` `2015389941`, and `OpenChatButton` GO `539`. `ChatBox` and `OutChatBox` remain intentionally null.
- BattleEntry adapter now owns four exact references: `shovel` `4912`, `glove` `5019`, `createPanel` `5274`, and `lastStandButton` GO `1022`. The Shovel and LastStand references are internal to Battle; Glove and CreatePanel remain intentional external call-outs.
- Cross-subtree matrix: **22 directed pairs / 22 candidate edges**, down from 22/24. `<CanvasRoot> -> Battle` is now one remaining edge: `LVStartEffectPresentationAdapter.lvStartEf`. It stays on active Canvas because its OnEnable/OnDisable registry lifecycle must run while Battle is inactive.
- Exact scene graph: **13,217 rows / 9,299 scene-object edges / 3,914 asset references**. Component index: **5,161 rows / 1,636 GameObjects / 5,158 components**. Canvas groups remain **28**.

## Validation

- Dedicated `Pavo.EditorAudit.BattleEntryPresentationMigration.RunBatch`: PASS, exit code 0; exact YAML ownership, inactive discovery, original targets and LastStand binding verified.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: **PASS**, exit code 0. The final audit summary says `Read-only: yes`; all registered scene/presentation/service validators passed, zero Missing Scripts, two previously documented missing serialized references, 186 persistent UnityEvents and zero unresolved persistent event methods.
- Full Python Tools suite: **878/878 PASS** with `ResourceWarning` treated as an error. `compileall Tools`, `Tools/audit_static.py`, inventory/dependency report generation, `SCRIPT_MAP` generation and `git diff --check`: PASS.
- Focused Battle-entry port **7/7**, UIManager focus-overlay **5/5**, MoreOption **14/14**, Canvas field inventory **6/6**, dependency matrix **3/3**, SCRIPT_MAP **11/11**, and ProjectAudit read-only guard **2/2** PASS.
- SCRIPT_MAP: **770 C# paths**, zero missing metadata GUIDs, zero missing/stale catalog rows; one known `SwampStone.cs` basename collision.
- No Player build or broad gameplay Play Mode parity run was performed.

Evidence: `AuditReports/40-canvas-script-field-dependency-audit.csv`, `AuditReports/41-canvas-cross-subtree-dependency-summary.csv`, `AuditReports/42-scene-reference-graph.csv`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/UnityEditor/00-summary.md`, `Logs/BattleEntryPresentationMigration-2026-12-20-battle-ui-root-pass3.log`, and `Logs/PvZ-full-audit-2026-12-20-battle-root-properties-readonly-final.log`.
## Follow-up: remove permanently null ChatBox / OutChatBox bindings ? 2026-12-20

- `UIManager.ChatBox` and `UIManager.OutChatBox` were serialized as `{fileID: 0}` and every corresponding `SetActive` branch was a no-op. Removed those two public serialized fields, the dead branches in `IsChatBoxOpen` and `Start`, and the two null YAML keys from UIManager component `5764`.
- Kept the actual `Chatbox` GO `310`, `OutChatView` GO `771`, their child hierarchies, ChatTextGroup/OutChatTextGroup providers, adapters, prefab references and runtime message delivery unchanged. This is only removal of null owner bindings, not deletion of chat views.
- Updated ChatInput, ChatTextHistory, OutChat, and UIManager focus-overlay Editor/source validators plus regression tests to require absence of the dead serialized fields. `OutChatMessagePresentationRegistryMigration` now verifies UIManager has no OutChatBox field.
- Canvas inventory remains **419 rows** (null bindings were not inventory references); scene graph remains **13,217 rows / 9,299 scene-object edges / 3,914 asset references**; SCRIPT_MAP remains **770 C# paths**, no missing GUID/catalog/stale rows, one known SwampStone basename collision.
- Full Python Tools suite: **879/879 PASS** with ResourceWarning as error; `compileall Tools` and `git diff --check`: PASS. Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: exit code 0; read-only summary regenerated, 0 Missing Scripts, 2 existing missing serialized references, 186 persistent UnityEvents and 0 unresolved event methods.
- Evidence: `Logs/PvZ-full-audit-2026-12-20-null-chat-fields-removed-readonly.log`, `AuditReports/UnityEditor/00-summary.md`, `Tools/test_chat_input_presentation_migration.py`, `Tools/test_chat_text_history_presentation_registry.py`, `Tools/test_out_chat_message_presentation_registry.py`, `Tools/test_ui_manager_focus_overlay_migration.py`.
## Follow-up: remove the redundant UIManager.ChatInput scene binding ? 2026-12-20

- `ChatInput` already establishes the single `ChatInput.Instance` in its own `Awake`, clears it identity-safely in `OnDestroy`, and is used through that singleton by GameManager, SeedBank, LVManager, AcvmentManager, SetPanel and other existing callers. `UIManager.Awake` does not access the controller; its first use is after scene initialization in the chat focus/keyboard/button paths.
- Replaced the serialized UIManager field with the non-serialized `private ChatInput chatInput => ChatInput.Instance` accessor. This preserves all existing internal callsites and null-guard behavior while removing the redundant `chatInput: {fileID: 2015389941}` YAML reference from UIManager component `5764`. The ChatInput component `2015389941` and same-object InputField adapter/reference `196579842 -> 2015389942` remain unchanged.
- Updated ChatInput and UIManager focus-overlay Editor validators, `REMOVED_FIELDS` handling in the Canvas inventory generator, script-map/inventory/dependency-matrix tests, and continuation records. No external `UIManager.Instance.chatInput` consumer existed.
- UIManager now retains only two serialized view bindings: SetPanel `6204` and OpenChatButton GO `539`. Canvas field inventory **418 rows** (from 419); exact scene graph **13,216 rows / 9,298 scene-object edges**; component index **5,161 rows / 1,636 GameObjects / 5,158 components**; Canvas groups 28. Cross-subtree matrix **21 directed pairs / 21 edges** (from 22/22). SCRIPT_MAP **770 paths**, zero missing GUID/catalog/stale rows; one known SwampStone basename collision.
- Full Python Tools suite: **879/879 PASS** with ResourceWarning as error; `compileall Tools`, static audit, Canvas inventory/dependency generation, SCRIPT_MAP generation and `git diff --check`: PASS. Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: exit code 0; read-only summary, 0 Missing Scripts, 2 existing missing serialized references, 186 persistent UnityEvents and 0 unresolved event methods.
- Evidence: `Logs/PvZ-full-audit-2026-12-20-chatinput-singleton-owner-final-readonly.log`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, `AuditReports/41-canvas-cross-subtree-dependency-summary.csv`, `AuditReports/42-scene-reference-graph.csv`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/UnityEditor/00-summary.md`, `Tools/test_chat_input_presentation_migration.py`, `Tools/test_refresh_canvas_field_inventory.py` and `Tools/test_scene_rebuild_dependency_matrix.py`.
## Follow-up: OpenChatBtn owns its Android visibility adapter ? 2026-12-20

- Added `IOpenChatButtonPresentation` and `OpenChatButtonPresentationAdapter` component `196580121` directly to the original OpenChatBtn GameObject `539`. The adapter has no serialized references or lifecycle callbacks; `SetVisible(bool)` toggles only its own GameObject.
- `UIManager.Awake` discovers exactly one provider through `GetComponentsInChildren<MonoBehaviour>(true)` and `OfType<IOpenChatButtonPresentation>()`. `UIManager.Start` delegates the same original `gameManager != null && gameManager.isAndroid` condition to the adapter. `GameManager.Awake` sets `isAndroid` before Unity invokes Start; no lifecycle dependency was introduced.
- Removed UIManager's final non-SetPanel serialized binding `OpenChatButton` and its YAML pointer. Original Button component `173571582`, image, GameObject `539`, and the single persistent callback to UIManager component `5764`, method `OpenChatBtn`, are preserved exactly.
- UIManager now retains only `SetPanel` `6204` as a serialized view binding. Canvas field inventory **417 rows**; exact graph **13,217 rows / 9,298 scene-object edges**; component index **5,162 rows / 1,636 GameObjects / 5,159 components**; Canvas groups 28. Cross-subtree matrix **20 directed pairs / 20 edges** (from 21/21). SCRIPT_MAP **773 C# paths**, zero missing GUID/catalog/stale rows; one known SwampStone basename collision.
- Full Python Tools suite **884/884 PASS** with ResourceWarning as error; `compileall Tools`, static audit, inventory/dependency generation, SCRIPT_MAP generation and `git diff --check`: PASS. Direct `OpenChatButtonPresentationMigration` validator PASS. Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: exit code 0, read-only; 0 Missing Scripts, 2 existing missing serialized references, 186 persistent UnityEvents and 0 unresolved event methods.
- Evidence: `Logs/PvZ-full-audit-2026-12-20-openchatbutton-local-owner-final-readonly.log`, `Logs/OpenChatButtonPresentationMigration-2026-12-20-pass2.log`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, reports 41?47, `Assets/SCRIPT_MAP.csv`, and `AuditReports/UnityEditor/00-summary.md`.
## Follow-up: SetPanel is now resolved from the inactive Canvas hierarchy ? 2026-12-20

- Removed UIManager's final serialized view/controller pointer `SetPanel: {fileID: 6204}`. `UIManager` now keeps a private runtime owner `setPanelOwner`, exposes the same public read-compatible property `SetPanel`, and resolves exactly one component using `GetComponentsInChildren<SetPanel>(true)` in Awake before binding the current SeedBank settings context.
- Original SetPanel controller component `6204` on inactive GO `1375` remains intact, along with its same-object `SetPanelViewAdapter` component `196579859`, all 11 serialized view targets, retained runtime state and all **31** persistent Button/Slider events. Existing external `UIManager.Instance.SetPanel` reads are unchanged; no external assignments existed.
- `SeedBank.Awake` still binds its context through `UIManager.Instance.SetPanel`; the existing context registry handles either initialization order. Updated the Editor fixture to parent the inactive SetPanel under UIManager and verify discovery rather than assigning the removed field. `SetPanelPresentationMigration` now checks UIManager's property, inactive-inclusive resolver, loaded scene and disk-reopened scene.
- UIManager now has **zero serialized view bindings**. Canvas field inventory **416 rows**; exact graph **13,216 rows / 9,297 scene-object edges**; component index **5,162 rows / 1,636 GameObjects / 5,159 components**; Canvas groups 28. Cross-subtree matrix **19 directed pairs / 19 edges** (from 20/20). SCRIPT_MAP **773 C# paths**, zero missing GUID/catalog/stale rows; one known SwampStone basename collision.
- Full Python Tools suite **885/885 PASS** with ResourceWarning as error; `compileall Tools`, static audit, inventory/dependency generation, SCRIPT_MAP generation and `git diff --check`: PASS. Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: exit code 0, read-only; `SetPanelPresentationMigration`, `SetPanelSeedBankSettingsContextMigration`, `OpenChatButtonPresentationMigration` and `UIManagerFocusOverlayMigration` PASS. Summary: 0 Missing Scripts, 2 existing missing serialized references, 186 persistent UnityEvents and 0 unresolved event methods.
- Evidence: `Logs/PvZ-full-audit-2026-12-20-setpanel-runtime-owner-final-readonly.log`, `Logs/SetPanelSeedBankSettingsContextMigration-2026-12-20-runtime-owner.log`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, reports 41?47, `Assets/SCRIPT_MAP.csv`, `AuditReports/UnityEditor/00-summary.md`.
## Remaining Canvas cross-subtree edges classified ? 2026-12-20

After removing every UIManager visual field, the remaining **19 directed pairs / 19 edges** were reviewed by source owner and runtime lifecycle:

- `LVStartEffectPresentationAdapter` ? inactive Battle/LVEF: must stay on active Canvas so its registry remains available while Battle is inactive.
- `BattlePlayerListPresentationAdapter` ? inactive Battle/PlayerList: `OnEnable`/`OnDisable` registry lifecycle must remain active even while the target player list is hidden.
- `MultiplayerCodePresentationAdapter` ? CodeButton: `OnEnable` calls `Hide()`, which deactivates CodeButton; placing the adapter on that same target would disable/unregister itself.
- `MultiplayerConnectionFormsAdapter` ? 13 fields spanning LocalHost, LocalJoin, RelayHost and RelayJoin: a four-form coordinator with no single stable form owner; splitting it is a separate redesign.
- `BattleEntryPresentationAdapter` ? Glove and CreatePanel: deliberate external commands in the verified Shovel ? Glove ? CreatePanel entry sequence.
- `SetPanelViewAdapter` ? FrameDisplay: separate frame overlay target; the adapter must stay same-object with SetPanel.

No remaining edge is a safe mechanical move. See `SCENE_REBUILD_DEPENDENCY_MATRIX.md` for the owner-by-owner decision and rationale.
## GlobalEffectStateService root ownership reverified ? 2026-12-20

- `GlobalEffectStateService` is not attached to Managers: it is a separate active root in `GameplayWorld.unity`, GO `468067431`, component `468067432`, script GUID `08b56b4999cf41fab7d9a445cb7c8209`.
- It retains explicit same-scene PlantManager `5452` and ZombieManager `5453` bindings. Managers GO `597` contains the six tightly coupled gameplay systems only.
- Full Python Tools suite **885/885 PASS**; Unity ProjectAuditRunner exit 0/read-only, 13 scenes/250 prefabs, 0 Missing Scripts and 2 previously documented missing serialized references. No Player build or broad Play Mode parity run.
