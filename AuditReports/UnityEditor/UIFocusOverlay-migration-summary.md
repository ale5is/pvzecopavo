# UI focus overlay migration

- Canvas identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-914-0`
- UIManager identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5764-0`
- BackPanel adapter identity: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-196579831-0`
- BackPanel GameObject identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-1243-0`
- BackPanel RectTransform identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-4676-0`
- BackPanel CanvasRenderer identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-3666-0`
- BackPanel Image identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-4677-0`
- The former `UIBackgroundImage` binding was null and remains null on the adapter.
- BackPanel remains inactive, first in Canvas sibling order, with its original transform, sprite, alpha and raycast state.
- The adapter component `196579831` now lives on BackPanel GO `1243`; `overlayRoot` is a self-reference. UIManager discovers the provider through its inactive-inclusive Canvas hierarchy scan.
- UIManager focus-overlay fixture: PASS; provider remains cached after Close deactivates BackPanel and successfully reopens it through the same interface.
- Scene close/reopen and all GlobalObjectId checks: PASS; validation no longer saves/re-serializes GameplayUI.
