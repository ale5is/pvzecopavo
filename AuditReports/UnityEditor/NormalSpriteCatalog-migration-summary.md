# NormalSprite catalog migration

- Source scene: `Assets/Scenes/level0.unity`
- Source component GlobalObjectId: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5457-0`
- Source component local fileID preserved: `5457`
- Catalog asset: `Assets/Data/NormalSpriteCatalog.asset`
- Catalog GUID/local fileID: `c931f6cb3e6eae740aa6d21bdaca7f24` / `11400000`
- Serialized references copied and verified after scene disk reload: **75**
- Sprite references: **74**; prefab references: **1**
- ScriptableObject field count: **38**
- Asset GUID/local fileID pairs changed: **0**
- Existing `NormalSprite` MonoBehaviour script GUID and component fileID preserved.
- Compatibility: `NormalSprite` retains its singleton and exposes read-only properties backed by the assigned catalog.
- Duplicate serialized asset fields removed from the scene component; only the catalog asset reference remains.
- Scene/component GlobalObjectId preserved after facade-only save and disk reload.
