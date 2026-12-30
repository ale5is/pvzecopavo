# OverPanel presentation registry migration (2026-12-18)

`OverPanel` now implements `IOverPanelPresentation`. `OverPanelPresentationRegistry` holds one scene-lifetime provider, rejects a second provider, unregisters only the matching instance and resets at `SubsystemRegistration`. `UIManager.Awake` discovers exactly one provider through `GetComponentsInChildren<MonoBehaviour>(true)`, so the original inactive panel is registered; `UIManager.OnDestroy` releases its own registration. `UIManager.OverPanelPresentation` exposes the interface.

`OverPanel.Over()` keeps the original sequence: activate the GameObject, then call `Animator.Play("OverPanel", 0, 0f)`. `Hide()` deactivates that GameObject. `AnimtionOver()` remains public and still calls `LVManager.Instance.OverPanelEvent()`. `LVManager.ResetLv` now calls `Hide()` and `LVManager.GameOver` calls `Over()` through the interface.

The current `GameplayUI.unity` serialization was checked directly because the task's Animator/Image fileID labels did not match this checkout. The actual objects are:

- OverPanel GameObject `1372`, Transform `4763`, script component `6199` (script GUID `adf203b908f2a2b8bbd8ef2b36c064f0`), inactive at startup.
- Animator component `2295` (`!u!95`), still bound to controller GUID `d77e7adfd89260f4ba90683c6faf5571`.
- CanvasRenderer component `3751` (`!u!222`).
- Animated `Image` child GameObject `898`, Image component `4452`, sprite GUID `7f557398425f1e147bd28bd517eca774`.
- Animated `BlackPanel` child GameObject `457`, Image component `4146`, sprite GUID `46eff2bfa5ff457479bd977946ae1287`.
- UIManager component `5764` on Canvas GameObject `914`; only its `OverPanel: {fileID: 6199}` field was removed.

`Assets/AnimationClip/OverPanel.anim` and its `AnimtionOver` event were not edited. The Editor validator checks the original Animator controller/state and clip event, both animated child Image components/sprites, provider uniqueness and identity-safe lifecycle, and actual `Over()`/`Hide()` behavior with the original controller.

`Tools/migrate_over_panel_registry_scene_field.py` performs an identity-checked atomic, idempotent field removal. Its regression test injects the legacy field into a temporary scene and verifies removal, replay idempotence and retained scene identities. `ProjectAuditRunner.RunBatch` invokes `OverPanelPresentationRegistryMigration.ValidateCurrentProject`.

## Validation

- `Tools/test_over_panel_presentation_registry.py`: **6/6 PASS**.
- Focused OverPanel, LogPanel, ConfirmPanel and SCRIPT_MAP tests: **23/23 PASS**.
- `compileall Tools`: PASS.
- `Tools/generate_script_map.py`: **654 current C# files**, zero missing meta GUIDs; `Assets/SCRIPT_MAP.csv` regenerated and its exact-path test passes. Seventeen scripts remain unclassified in the migration catalog (14 existing entries plus these three new C# files).
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS, process return code 0. The refreshed audit inspected 13 scenes and 250 prefabs, reported zero Missing Scripts and two known missing serialized references for the unresolved SWF clips.
- The Unity compile retains the pre-existing `ZombieManager.cs(1635,7)` CS0219 warning and the two existing `.meta` GUID parser warnings for `IMultiplayerConnectionFeedback.cs.meta` and `MultiplayerConnectionFeedbackAdapter.cs.meta`; no C# compile errors were reported.
- Gameplay Play Mode, Player build, commit and push were not performed.
