# LVStartEF presentation port

- `UIManager` component `5764` no longer serializes `LVStartEF`. Its four public compatibility methods delegate to `ILVStartEffectPresentation` through `LVStartEffectPresentationRegistry`.
- `LVStartEffectPresentationAdapter` component `196579836` lives on the existing active Canvas root `914` and owns the original `LVStartEF` component `5758` on GameObject `911` (`Canvas/Battle/LVEF`).
- The adapter only forwards `Show`, `StopAll`, `ShowBigWave` and `ShowFinalWave`. `LVStartEF.cs`, its Animator component `2286`, controller, GameObject, hierarchy and animation callbacks are unchanged. No visual objects, gameplay state or UnityEvent targets were edited.
- The Editor validator saves and reopens GameplayUI and verifies the original component IDs, controller assignment, adapter binding, and absence of the removed UIManager field. Unity execution is intentionally deferred to the prime agent.
- Reports 40/41 are refreshed from the exact serialized owner change. Reports 47/50/52 are maintained by the Unity graph/report generators and are not rewritten by this static LVStartEF pass.
