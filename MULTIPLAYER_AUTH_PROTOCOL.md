# Multiplayer authentication protocol compatibility

`PlayerInfo.AuthProtocolVersion` versions the authentication fields independently of `VersionCode`. The latter must still match the host's game build exactly.

## Supported versions

| Version | Fresh join | Reconnect | Meaning |
|---|---|---|---|
| `0` (`LegacyVersion`) | Accepted when the ordinary game-version, identity, password, capacity and mode checks pass | Rejected while the server has the player in its reconnect reservation | Legacy clients can join a new session, but cannot resume a disconnected identity with the old numeric `ReCntCode` |
| `1` (`CurrentVersion`) | Accepted under the same ordinary checks; a token is not required for a genuinely new identity | Accepted only with the valid private `ReconnectToken` | Current token-based reconnect protocol |
| `< 0` or `> 1` | Rejected | Rejected | Unsupported protocol version; there is no version negotiation |

The server accepts version `0` only as a compatibility path for a fresh join. Once `CanReConnect` identifies the name as a disconnected player, `HasValidReconnectToken` requires exactly version `1`, a non-empty token, an unexpired server-side hash and a fixed-time hash comparison. `ReCntCode` remains in the DTO for old wire peers, but the new server does not use it to authenticate reconnects.

## Current reconnect credential

- New clients always send `OnlineAuthProtocol.CurrentVersion` (`1`).
- The server issues a 32-byte cryptographically random token, encoded as URL-safe Base64. It stores only the SHA-256 digest.
- The token is delivered only in per-client private server messages: the player's `LoadLVBag` during initial level load and the reconnect response. Public player-list payloads leave it empty and clear legacy password/reconnect fields.
- A connected player's credential remains valid for the match. The five-minute expiry begins when the player disconnects and enters the reconnect reservation.
- Successful reconnect rotates the token. The previous token stops matching once the new digest replaces it.

## Upgrade policy

There is no automatic negotiation. A server supports versions `0` and `1` and rejects unknown future versions. To introduce version `2`, first deploy servers that explicitly support both the current and new protocol, then update clients to send `2`; do not make clients advertise an unsupported version ahead of server support.

Legacy compatibility is intentionally limited: a version-`0` client can join a fresh slot, but cannot resume a disconnected player's reserved identity. It must use a version-`1` client for token-based reconnect, or wait until the host releases the reconnect reservation and then join as a new player if normal game rules still allow it.
