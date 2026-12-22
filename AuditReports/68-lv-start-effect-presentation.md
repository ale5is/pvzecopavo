# LVStartEF presentation port

- `UIManager` component `5764` no longer serializes `LVStartEF`. It resolves exactly one `ILVStartEffectPresentation` from the Canvas hierarchy during Awake and caches it for the four public compatibility methods; no static registry or adapter enable/disable callback is required.
- `LVStartEffectPresentationAdapter` component `196579836` lives on the existing active Canvas root `914` and owns the original `LVStartEF` component `5758` on GameObject `911` (`Canvas/Battle/LVEF`).
- The adapter only forwards `Show`, `StopAll`, `ShowBigWave` and `ShowFinalWave`. `LVStartEF.cs`, its Animator component `2286`, controller, GameObject, hierarchy and animation callbacks are unchanged. No visual objects, gameplay state or UnityEvent targets were edited.
- The Editor validator opens, closes and reopens GameplayUI without saving; it verifies the original component IDs, controller assignment, adapter binding, and absence of the removed UIManager field. Unity Editor/runtime validation remains pending.
- Reports 40/41 are refreshed from the exact serialized owner change. Reports 47/50/52 are maintained by the Unity graph/report generators and are not rewritten by this static LVStartEF pass.
