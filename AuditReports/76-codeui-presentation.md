# CodeUI text presentation adapter — 2026-12-19

## Ownership boundary

`CodeUI` remains the Relay code controller: it owns the current code, copied-text label/duration, dynamic Button lookup, `CopyCode` listener registration, clipboard operation and restore coroutine. It no longer serializes a TMP text component. `ICodeUIPresentation` exposes only availability and text get/set; `CodeUIPresentationAdapter` on the existing CodeButton GameObject owns the original TMP component.

| Item | Original identity |
|---|---:|
| CodeButton GameObject | `205016628` |
| CodeUI component | `205016629` |
| New same-object adapter | `196579845` |
| Original Code(TMP) TextMeshProUGUI | `1173420129` |

The original Button `205016631`, Image `205016632`, CanvasRenderer `205016633`, RectTransform `205016630`, TMP child and sprite are unchanged. `copyButton` remains null in serialized YAML; CodeUI still resolves `GetComponent<Button>()` and attaches/removes its runtime listener. No persistent Button event was added.

## Validation

- `MultiplayerCodePresentationMigration` was updated to validate the adapter-owned TMP binding, the removed CodeUI field, original CodeButton identities, dynamic Button fallback and preview behavior.
- `CodeUIPresentationMigration` is registered in `ProjectAuditRunner`; it validates the same-object contract, exact YAML IDs, one provider, original TMP target and GameplayUI save/close/reopen.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS, exit 0. Evidence: `AuditReports/UnityEditor/CodeUI-final-2026-12-19-retry3.log`.
- Focused CodeUI tests: 6/6 PASS; existing multiplayer code presentation tests: 14/14 PASS. Full Tools suite: 715/715 PASS with ResourceWarning treated as an error; `compileall Tools`: PASS.
- Exact graph: 12,884 rows / 9,131 scene-object edges; 38 root groups, 3 cross-root pairs/11 edges and 27 Canvas subtree groups. SCRIPT_MAP: 697 C# files, zero missing metadata GUIDs/catalog rows/stale rows.
- `git diff --check`: PASS after trimming Unity-emitted trailing whitespace. No Player build or broad gameplay Play Mode parity run was performed.