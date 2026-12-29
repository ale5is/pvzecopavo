# PvZ static full-project audit

Read-only Python audit; no Unity Editor or project assets modified.

## Inventory
- C# scripts: 1069
- Animation clips: 416
- Animator controllers: 155
- Prefabs: 250
- Scenes: 13
- Materials: 157
- Shader files: 56
- Meta files: 7209
- C# source files indexed: 1069
- Script call-site records: 8390
- AnimationEvent count: 427
- AnimationEvent names without same-name method candidate: 0
- Prefab GameObjects mapped: 4060
- Scene GameObjects mapped: 1643
- Scene root GameObjects: 36
- Serialized GUID references: 17551
- Non-built-in GUID references not resolved within Assets: 1963
- Unique non-built-in unresolved GUIDs: 111
- UnityEvent persistent-call candidates: 186
- UnityEvent methods not found on resolved target scripts: 0
- MonoBehaviour script GUIDs not resolved within Assets (may be package scripts): 1709
- Component records mapped: 14582
- Animator states with empty motion references: 6
- Duplicate GUIDs: 0

## Interpretation limits
- Regex counts are static candidates, not a C# compiler or semantic call graph.
- AnimationEvent same-name matches do not prove receiver type, overload, inheritance, or runtime reachability.
- Empty Animator state motions may be intentional placeholders/default idle states; inspect transitions and runtime use before changing them.
- UnityEvent target/method pairs are heuristic; inspect target component, argument mode and overload.
- Unresolved GUIDs can refer to packages or Unity built-ins; do not delete/replace based on this list alone.
- Prefab/scene YAML parsing does not resolve nested prefab inheritance or runtime-instantiated objects.
- This report does not validate rendering, physics, networking, save compatibility, or platform builds.

## AnimationEvents without a same-name method candidate
- Synthetic DebugUI script components with verified remap: 195
- Synthetic DebugUI remap expected count: 195
- Synthetic DebugUI remap unmapped components: 0
- Synthetic DebugUI remap count mismatches: 0
- DebugUI remap report: 27-debugui-script-remap.csv
- Shader files with explicit GLES2 static blockers: 9
- Shader files requiring GLES2 manual review: 43
- GLES2 shader compatibility report: 10-gles2-shader-compatibility.csv

## Additional architecture closure indexes
- Unity serialized field candidates: 2494
- Public/protected method callsite candidates: 3214
- Type inheritance/interface declarations: 1199
- Potential expensive operations inside Update/FixedUpdate/LateUpdate: 38
- These are static navigation aids; public call counts do not prove dead code and frame candidates do not prove performance regressions.
- Save/network contract classes indexed: 57
- Classes without adjacent [Serializable] attribute: 0
- Classes needing serialization review: none
- Runtime Shader/Material lookup callsites: 10
- Literal runtime shader/material lookups: 9
- Dynamic runtime shader/material lookups: 1
- Editor AssetDatabase shader/material lookups: 3
- Shader/material lookup report: 30-shader-material-lookup-calls.csv
