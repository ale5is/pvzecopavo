# ReConnect presentation adapter — 2026-12-19

## Ownership boundary

`ReConnect` remains the multiplayer reconnect controller and compatibility facade. It retains its singleton identity, `OpenInit`, `OverClose`, `LoadPlayerList`, `Reconnect`, `ReConnectBtn`, `GiveUpBtn`, and SeedBank card-placement cancellation context. Network client/server callers and SeedBank bind/unbind calls continue to target `ReConnect`.

`IReConnectPresentation` exposes only three view operations: clear player names, append one player name, and set the reconnect animation's visibility. `ReConnectPresentationAdapter` is attached to the existing active ReConnect GameObject `1438` as component `196579844`; it has no lifecycle callbacks and owns the original Text components:

| Adapter field | Original Text component | Original GameObject |
|---|---:|---:|
| `buttonText` | `344541757` | `678` |
| `nameText` | `2000656745` | `257` |
| `animationText` | `1622605444` | `445` |

The original button label reference is retained even though the controller did not write to it. The two runtime-used Text operations preserve the original clear/append order and newline formatting. The inactive `HostPassword` copy remains GameObject `429`, ReConnect component `5271`; its three prior serialized Text references were all null, so it does not receive a provider.

## Scene identity and UnityEvents

- Canvas root: GameObject `914`.
- Active ReConnect: GameObject `1438`, controller component `6263`, script GUID `a85f2be13042bcf885a2af3a6339d210`.
- Adapter: component `196579844`, script GUID `e9346d61bfcf4380b4824a6aef2ed78d`, same GameObject `1438`.
- The persistent `TryConnect` Button event remains targeted at ReConnect component `6263`, method `ReConnectBtn`, `m_CallState: 2` (`RuntimeOnly`). No GameObject or Button was moved.
- The inactive HostPassword copy and its component identity remain intact; only obsolete null serialized field entries were removed.

## Residual Canvas subtree audit

| Subtree | Exact evidence | Decision |
|---|---|---|
| Chatbox | `ChatInputPresentationAdapter` already owns the InputField on GO `2015389939`; ChatText history/outgoing-message ownership is already ported. | No duplicate extraction. Preserve the existing chat command and history boundaries. |
| CodeButton | `MultiplayerCodePresentationAdapter` already owns the `CodeUI` presenter; `CodeUI` retains its copy-button listener/coroutine lifecycle. | Existing port is the current boundary; a deeper split would be a separate CodeUI lifecycle change. |
| HostPassword | Inactive GO `429` contains the null-bound ReConnect copy and built-in InputField/Button/Text controls. | Do not move or replace the inactive subtree; its button wiring remains scene-local. |
| ReConnect | Active GO `1438` had three serialized Text references on controller `6263`; network/SeedBank callers use the controller facade. | Extracted only the Text/animation view operations to the same-object adapter. |
| OpenChatBtn | Button component `173571582` has a persistent RuntimeOnly event targeting UIManager component `5764`, method `OpenChatBtn`. | Keep the Button and event target in place; a hierarchy move would break the serialized callback. |
| loader | Located in `Assets/Scenes/Boot.unity`; its subtree is built-in Image/Slider/TMP UI components with no custom MonoBehaviour owner. | No independent owner/contract exists to extract without inventing a new loading lifecycle. |

## Validation status

- `ReConnectPresentationMigration` is registered in `ProjectAuditRunner`; it validates source signatures, exact saved YAML references, both ReConnect identities, the persistent `ReConnectBtn` event, and save/close/reopen identity.
- `Tools/test_reconnect_presentation_migration.py` contains focused source/caller/YAML regression checks.
- Unity 2022.3.62f3 ProjectAuditRunner.RunBatch: PASS, exit code 0. The migration validator confirmed exact saved YAML bindings, both ReConnect identities, the persistent RuntimeOnly event and GameplayUI save/close/reopen. Evidence: AuditReports/UnityEditor/ReConnect-final-2026-12-19.log.
- Focused ReConnect tests: 7/7 PASS; full Tools suite: 709/709 PASS with ResourceWarning treated as an error; compileall Tools: PASS; git diff --check: PASS.
- No commit or push was performed.
