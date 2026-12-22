# UIManager cached presentation providers — 2026-12-22

## Runtime ownership change

- Removed the five static presentation registries for `LogPanel`, `ConfirmPanel`, `OverPanel`, `OutChatTextGroup` and `ChatTextGroup`, including their `.meta` files.
- `UIManager.Awake` now calls five explicit resolver methods. Each searches `GetComponentsInChildren<MonoBehaviour>(true)`, requires exactly one implementation of its interface and stores that provider in the existing owner field.
- `UIManager.LogPanel`, `ConfirmPanelPresentation`, `OverPanelPresentation`, `OutChatMessagePresentation` and `ChatTextHistoryPresentation` now expose those cached owner fields directly. `OnDestroy` clears the five fields; no static provider state or registry teardown remains.
- `ChatInput.AddMessage` and its `Color32` overload still dispatch to chat history first and OutChat second, now through `UIManager.Instance`. The original overloads and color value are unchanged.
- `MultiplayerConnectionFeedbackAdapter` continues to consume `UIManager.Instance.LogPanel`. Its Editor preview now verifies the direct cached provider instead of temporarily unregistering/re-registering a global registry.

## Scene and lifecycle preservation

- No `GameplayUI.unity` YAML, hierarchy, GameObject, Transform, component `fileID`, prefab reference, animation clip, persistent UnityEvent or visual property was edited.
- Existing provider identities remain: UIManager component `5764` on Canvas GO `914`; LogPanel component `6016` on GO `1181`; ConfirmPanel component `5344` on GO `498`; OverPanel component `6199` on GO `1372`; OutChatTextGroup component `6035` on GO `1200`; ChatTextGroup component `5116` on GO `259`.
- Inactive LogPanel, ConfirmPanel and OverPanel are still discovered because every resolver includes inactive descendants. OutChat and history remain on their original active scene objects.
- `SceneRuntimeReadinessSmokeTest` now asserts all five providers are cached after additive GameplayUI startup. The LogPanel Editor validator also opens GameplayUI additively when necessary, invokes all five private resolvers without entering Play Mode, and verifies that every cached property points to the exact scene component. It closes only the scene it opened and does not save scene data.

## Catalog and validation

- `Assets/SCRIPT_MAP.csv` and static source reports were regenerated for **796 C# scripts**. Missing meta GUIDs: **0**; missing catalog rows: **0**; stale catalog rows: **0**. The existing duplicate basename `SwampStone.cs` remains a known path collision, not a duplicate GUID.
- `AuditReports/59-multiplayer-connection-service-bindings.csv` now identifies `UIManager.logPanelPresentationOwner` as the cached Canvas provider resolved during `UIManager.Awake`.
- Focused tests: LogPanel **5/5**, ConfirmPanel **7/7**, OverPanel **6/6**, OutChat **7/7**, ChatText history **6/6**, multiplayer connection architecture **15/15**, SCRIPT_MAP **11/11**.
- Full Python Tools suite: **985/985 PASS**. `Tools/audit_static.py`, `compileall Tools` and `git diff --check`: PASS.
- GitHub Actions static audit run **#337** (`51034022204`) completed **SUCCESS** for commit `0ba92c78`; both the full Python asset-audit job and Windows credential-store test job passed. The Unity Editor workflow **#185** completed with its license-check job successful but the actual Unity read-only audit job **skipped**. Unity Editor `ProjectAuditRunner`, Play Mode smoke tests and Player build were therefore **not run** in this batch. The new EditMode resolver fixture and runtime readiness assertions are committed as validation coverage, not claimed as executed evidence.
