# Multiplayer code presentation migration

- Canvas identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-914-0`
- MultiplayerUI identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-196579827-0`
- New Canvas adapter identity: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-196579832-0`
- CodeButton GameObject identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-205016628-0`
- CodeUI component identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-205016629-0`
- CodeButton RectTransform/CanvasRenderer/Image identities preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-205016630-0`, `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-205016633-0`, `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-205016632-0`
- Button identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-205016631-0`
- TMP child GameObject/RectTransform/component identities preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-1173420128-0`, `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-1173420131-0`, `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-1173420129-0`
- CodeButton sprite GUID `c455b1264e8b29940858489929fbd43b`, original TMP placeholder, and Button targetGraphic are unchanged.
- `CodeUI.copyButton` remains null; `CodeUI.Awake` still resolves `GetComponent<Button>()` and attaches `CopyCode`, while `OnDestroy` removes it.
- Button persistent UnityEvents remain empty; Relay host requires a successful Show before closing its form, and all navigation paths invalidate pending presentation.
- Adapter Show returns false for a missing CodeUI/TMP binding or empty code; MultiplayerUI closes the new host instead of silently leaving an inaccessible Relay session.
- CodeUI cancels stale copied-text restoration on Show, disable and destroy.
- Remaining MultiplayerUI boundary: network/session orchestration plus four connection-form roots and nine TMP input fields. Eight persistent Button UnityEvents still target its public entrypoints and were preserved.
- Residual scene issue: hostStatusText, joinStatusText, relayHostStatusText and relayJoinStatusText are null in level0, so current status helpers have no visible TMP target. No new UI objects or layout changes were introduced in this extraction.
- The former relayJoinCodeText field was null and unused in level0; it was removed so the join code has one presentation owner.
- Serialized scene load and all GlobalObjectId checks: PASS
- Editor behavior smoke test through IMultiplayerCodePresentation (Hide, Show/trim, Hide, preview-scene cleanup): PASS
