# LVStartEF presentation port

- `UIManager` component `5764` no longer serializes `LVStartEF`. Its four public compatibility methods delegate to `ILVStartEffectPresentation` through `LVStartEffectPresentationRegistry`.
- `LVStartEffectPresentationAdapter` component `196579836` lives on the existing active Canvas root `914` and owns the original `LVStartEF` component `5758` on GameObject `911` (`Canvas/Battle/LVEF`).
- The adapter only forwards `Show`, `StopAll`, `ShowBigWave` and `ShowFinalWave`. `LVStartEF.cs`, its Animator component `2286`, controller, GameObject, hierarchy and animation callbacks are unchanged. No visual objects, gameplay state or UnityEvent targets were edited.
- The Editor validator saves and reopens GameplayUI and verifies the original component IDs, controller assignment, adapter binding, and absence of the removed UIManager field. It passed both as a standalone Unity 2022.3.62f3 validation and inside the full `ProjectAuditRunner.RunBatch`.
- The full Editor audit refreshed graph 42 and inventory reports 43/44; reports 45/46/47 were regenerated from the exact graph. Current graph: 12,864 rows, 9,121 scene-object edges, 38 root groups, three cross-root pairs/11 edges and 27 Canvas groups.
