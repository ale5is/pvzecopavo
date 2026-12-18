# NormalSprite catalog migration

- Source scene: `Assets/Scenes/CoreServices.unity`
- Source component GlobalObjectId: `GlobalObjectId_V1-2-0957b0451bebc5145b505c7c78028072-468067432-0`
- Source component local fileID stable across catalog migration: `468067432`
- Catalog asset: `Assets/Data/NormalSpriteCatalog.asset`
- Catalog GUID/local fileID: `c931f6cb3e6eae740aa6d21bdaca7f24` / `11400000`
- Serialized references copied and verified after scene disk reload: **75**
- Sprite references: **74**; prefab references: **1**
- ScriptableObject field count: **38**
- Asset GUID/local fileID pairs changed: **0**
- Existing `NormalSprite` MonoBehaviour script GUID verified on the shared CoreServices owner.
- Compatibility: `NormalSprite` retains its singleton and exposes read-only properties backed by the assigned catalog.
- Duplicate serialized asset fields removed from the scene component; only the catalog asset reference remains.
- Scene/component GlobalObjectId preserved after facade-only save and disk reload.
