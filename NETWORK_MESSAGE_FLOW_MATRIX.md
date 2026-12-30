# Network message flow matrix

Status: source audit of the current `OnlineNetworkClient` / `OnlineNetworkServer` implementation. No wire codes or DTO shapes changed; handler-side finite-position checks and chat-rendering hardening are recorded below. This matrix is the prerequisite for any future protocol refactor.

## Envelope and host loopback

- The named message is `PAVO_GAME_MSG`; its payload is two bytes (`type1`, `type2`) followed by a JSON string. DTOs are serialized/deserialized with `JsonUtility`.
- Remote client → server: `OnlineNetworkClient.SendMsg` sends through `CustomMessagingManager`; server entry is `ReceiveClientMessage`, then `HandleClientMessage`, then `HandleConnectionMessage`, `ProcessGameMessage`, or `HandleChatMessage`.
- Host client → local server: `SendMsg` calls `OnlineNetworkServer.ReceiveClientMessage(ServerClientId, ...)` directly. It does not traverse the remote named-message callback.
- Server → remote client: `SendMessage`, `SendMessageExcept`, and `SendMessageToClient` use the named-message transport. `SendMessage` and `SendMessageExcept` deliberately skip `ServerClientId`.
- Server → host client: `SendMessageToClient(ServerClientId, ...)` calls `OnlineNetworkClient.ReceiveMessage` locally. Broadcasts do not automatically loop back to the host; the host's server-side gameplay/UI methods must update local state directly or use the targeted helper.
- Client receive entry: `ReceiveMessage` checks that a remote sender is the server and enforces the packet-size ceiling, then `ProcessMessage` dispatches to `ProcessConnection`, `ProcessGame`, `ProcessSpawn`, `ProcessWorld`, or `ProcessCommand`.
- Server receive entry binds gameplay/chat packets to the authenticated `clientId`/`PlayerInfo`; the client cannot choose the authoritative player name for previews or gameplay ownership.

## Client → server

Current `SendMsg(content, type1, type2)` callsites in `OnlineNetworkClient.cs`:

| Code | Payload | Emitter | Server receiver | Validation / authoritative effect |
|---|---|---|---|---|
| `(0,1)` | `PlayerInfo` | `SendConnectionInfo` | `HandleConnectionMessage` → `ValidatePlayer` → `AddPlayerFromClient` | Auth protocol/version, credentials, name, duplicate/session/capacity/game-phase checks; server creates the player record and reconnect token. |
| `(0,2)` | none | `CloseClient` | `HandleConnectionMessage` → `RemovePlayerByClient` | Disconnect is bound to the transport `clientId`; server updates the player/reconnect state and publishes the resulting roster. |
| `(0,255)` | none | `SendHeartbeat` | `HandleConnectionMessage` | Updates the authenticated peer heartbeat and replies to that client. |
| `(1,0)` | `PlantSpawn` | `ApplyPlacePlant` | `ProcessGameMessage` → `PlacePlant` | Server checks authenticated player, phase, selected card/cooldown, finite position, map/grid, placement rules and server-side plant confirmation; server owns the spawn/cooldown result. |
| `(1,1)` | `ToolApply` | `ApplyTool` | `ProcessGameMessage` → `ApplyTool` | Server validates tool kind, player ownership and action-specific IDs/position; shovel animation is replicated by the server. Glove effects are dispatched through the server's Glove/SeedBank context. |
| `(1,2)` | `ClickedSun` | `ClickedSun` | `ProcessGameMessage` → `SkyManager.OnlineCollectSun` | Rejects fly-position and invalid/non-positive sun IDs; the server owns collection and the resulting sun total. |
| `(1,3)` | `PlayerMap` | `ChangeMap` | `ProcessGameMessage` → `ChangeMap` | Server overwrites `PlayerName` from the authenticated peer, rejects non-finite `Pos`, updates the authoritative map roster, and sends `(1,7)` to remote clients. |
| `(1,4)` | `SelectCard` | `SelectCard` | `ProcessGameMessage` → `SelectCard` | Lobby-only; rejects null player/DTO and negative slot IDs. The server updates the authoritative selected-card map and publishes the result. |
| `(1,5)` | `SelectPrepare` | `SelectPrepare` | `ProcessGameMessage` → `SelectPrepare` | Lobby-only preparation state; server binds the action to the authenticated player and updates the team/player roster. |
| `(1,6)` | `SynItem` | `SendSynBag` | `ProcessGameMessage` → `SynItem` | Additional per-peer rate limit; only the card-pickup path is accepted (`Type == Card`, expected `SynCode`, positive online ID and finite position). The server dispatches to the authoritative drop-card handler. |
| `(1,7)` | `PlantPreview` | `ApplyPlacePreview` | `ProcessGameMessage` → `PlacePreview` | Server rejects non-finite `GridPos`, overwrites `PlayerName`; local preview is filtered by player/team and forwarded to other clients, excluding the sender. Preview is not an authoritative plant spawn. |
| `(1,8)` | legacy cooldown request | **No current client emitter found** | `ProcessGameMessage` | Explicitly rejected: clients cannot set their mirrored card cooldown to ready. This is not the `UpdateCardCD` server→client message; that is `(2,4)`. |
| `(1,9)` | `ShovelPreview` | `ApplyShovelPreview` | `ProcessGameMessage` → `ShovelPreview` | Server rejects non-finite `GridPos`, overwrites `PlayerName`; preview is forwarded to other clients excluding sender. |
| `(1,10)` | `ZombieSpawnApply` | `ApplyPlaceZombie` | `ProcessGameMessage` → `PlaceZombie` | Server checks selected zombie card/cooldown, finite position, map/grid and zombie placement rules before authoritative confirmation/spawn. |
| `(1,11)` | `ZombiePreview` | `ApplyZombiePreview` | `ProcessGameMessage` → `ZombiePreview` | Server rejects non-finite `GridPos`, overwrites `PlayerName`; preview is filtered by team and forwarded excluding sender. |
| `(1,12)` | `JoinTeamApply` | `ApplyJoinTeam` | `ProcessGameMessage` | Lobby-only; team changes are rejected after `LVManager.InGame`, then the server updates/synchronizes the PvP team list. |
| `(1,13)` | `JoinSpecApply` | `ApplyJoinSpect` | `ProcessGameMessage` | Server applies spectator policy; leaving spectator mode is rejected after the match starts, then the spectator roster is synchronized. |
| `(1,14)` | legacy slot-machine request | **No current client emitter found** | `ProcessGameMessage` | Explicitly rejected. The client→server meaning is not the same as server→client `(1,14)`, which is `TimetableSyn`. |
| `(2,0)` | string | `SendChatMsg` | `HandleChatMessage` | Public chat is bound to the authenticated peer, length-limited and rate-limited; server broadcasts `(4,0)` to other remote clients. |
| `(2,1)` | `PrivateChatMsg` | `SendPrivateChatMsg` | `HandleChatMessage` | Sender identity comes from the authenticated peer; server resolves the requested recipient and sends `(4,2)` only to that client. |

There are **18 active client send pairs** in the current source. `(1,8)` and `(1,14)` are receiver-only legacy/rejected cases; neither has a current `SendMsg` callsite.

## Server → client

The right-hand column is the client's `Process*` sub-handler. Codes are directional: a pair with the same two bytes may mean something different when sent in the opposite direction.

### Connection (`ProcessConnection`)

| Code | Payload | Server emitter(s) | Client receiver / effect |
|---|---|---|---|
| `(0,1)` | `ConnectInfo` | `SendFailConnectMsg` | `ProcessConnection(1)` displays connection/auth rejection or status. |
| `(0,2)` | `OnlinePlayerInfo` | `AddPlayerFromClient`, `AddNewPlayer`, `RemoveDone` | `ProcessConnection(2)` updates the online roster; a targeted join response can include the reconnect token, while public roster broadcasts omit it. |
| `(0,3)` | `ReConnectInfo` | `SendWaitReConnect` | `ProcessConnection(3)` displays/updates reconnect-wait state. |
| `(0,255)` | heartbeat | `SendHeartbeat`, heartbeat reply path | `ProcessConnection(255)` records the server heartbeat. |

### Game state (`ProcessGame`)

| Code | Payload | Server emitter(s) | Client receiver / effect |
|---|---|---|---|
| `(1,0)` | `LoadLVBag` | `LoadLv` | `ProcessGame(0)` loads/reloads the selected level and card bag. |
| `(1,1)` | none | `StartRunLv` | `ProcessGame(1)` begins the level/run flow. |
| `(1,2)` | `WaveComing` | `BigWaveComing` | `ProcessGame(2)` updates the wave announcement. |
| `(1,3)` | `SunNumBag` | `UpdateSunNum` | `ProcessGame(3)` updates the authoritative sun count. |
| `(1,4)` | `SelectCard` | `SelectCard` | `ProcessGame(4)` updates selected-card state. |
| `(1,5)` | `SelectPrepare` | `SelectPrepare` | `ProcessGame(5)` updates ready/prepared state. |
| `(1,6)` | `SynItem` | `SendSynBag` | `ProcessGame(6)` applies synchronized card/entity data. |
| `(1,7)` | `PlayerMap` | `ChangeMap` | `ProcessGame(7)` updates a peer's map marker. |
| `(1,8)` | `GameOver` | `GameOver` | `ProcessGame(8)` applies match-end state. Note: opposite-direction `(1,8)` is a rejected legacy cooldown request. |
| `(1,9)` | `PvPTeamList` | `SynTeamList` | `ProcessGame(9)` refreshes team membership. |
| `(1,10)` | `PvPModeSyn` | `SynPvPMode` | `ProcessGame(10)` synchronizes PvP mode. |
| `(1,11)` | `SpectList` | `SynSpectList` | `ProcessGame(11)` refreshes spectator membership. |
| `(1,12)` | `AddCardBag` | `SendAddCard` | `ProcessGame(12)` adds the server-authorized card bag entry. |
| `(1,13)` | `FlagMeterSyn` | `SynFlagMeter` | `ProcessGame(13)` updates the flag meter. |
| `(1,14)` | `TimetableSyn` | `SynTimeTable` | `ProcessGame(14)` synchronizes the timetable. Note: opposite-direction `(1,14)` is a rejected legacy slot-machine request. |

### Spawn / placement (`ProcessSpawn`)

| Code | Payload | Server emitter(s) | Client receiver / effect |
|---|---|---|---|
| `(2,0)` | `PlantSpawn` | `SpawnPlant` | `ProcessSpawn(0)` creates the authoritative plant representation. |
| `(2,1)` | `SunSpawn` | `SpawnSun` | `ProcessSpawn(1)` creates a sun pickup. |
| `(2,2)` | `ClickedSun` | `ClickedSun` | `ProcessSpawn(2)` applies the server collection result. |
| `(2,3)` | `PlantPreview` | `PlacePreview` | `ProcessSpawn(3)` displays another peer's placement preview. |
| `(2,4)` | `UpdateCardCD` | `PlacePlant`, `PlaceZombie`, `SendHostCD` | `ProcessSpawn(4)` applies server-owned cooldown updates. This is the actual cooldown message code. |
| `(2,5)` | `ShovelPreview` | `ShovelPreview` | `ProcessSpawn(5)` displays another peer's shovel preview. |
| `(2,6)` | `ToolApply` | `ApplyTool`, `SendShovelAnim` | `ProcessSpawn(6)` applies the server-approved tool animation/effect. |

### World (`ProcessWorld`)

| Code | Payload | Server emitter(s) | Client receiver / effect |
|---|---|---|---|
| `(3,0)` | `ZombieSpawn` | `SpawnZombie` | `ProcessWorld(0)` creates the authoritative zombie representation. |
| `(3,1)` | `GraveStoneSpawn` | `SpawnGraveStone` | `ProcessWorld(1)` creates a grave stone. |
| `(3,2)` | `PuddleSpawn` | `SpawnPuddle` | `ProcessWorld(2)` creates a puddle. |
| `(3,3)` | `LightingSpawn` | `SpawnLightning` | `ProcessWorld(3)` applies lightning. |
| `(3,4)` | `SynMap` | `SendMapSyn` | `ProcessWorld(4)` synchronizes map/world state. |
| `(3,5)` | `ZombiePreview` | `ZombiePreview` | `ProcessWorld(5)` displays another peer's zombie preview. |
| `(3,6)` | `PortalSpawn` | `SpawnPortal` | `ProcessWorld(6)` creates a portal. |
| `(3,7)` | `SynGrid` | `SendGridState` | `ProcessWorld(7)` synchronizes grid state. |
| `(3,8)` | `SynBooty` | `SendSynBooty` | `ProcessWorld(8)` synchronizes booty/vase-related state. |
| `(3,9)` | `VaseSpawn` | `SpawnVase` | `ProcessWorld(9)` creates a vase. |
| `(3,10)` | `CardSpawn` | `SpawnDropCard` | `ProcessWorld(10)` creates a dropped card. |
| `(3,11)` | `MeltSpawn` | `SpawnMelt` | `ProcessWorld(11)` creates a melt effect. |
| `(3,12)` | `FallHailSpawn` | `SpawnFallHail` | `ProcessWorld(12)` creates falling hail. |

### Commands / chat (`ProcessCommand`)

| Code | Payload | Server emitter(s) | Client receiver / effect |
|---|---|---|---|
| `(4,0)` | string | `SendChatMsg` | `ProcessCommand(0)` appends public chat. |
| `(4,1)` | string | `AddNewPlayer`, `RemoveDone` | `ProcessCommand(1)` displays a highlighted server notice. |
| `(4,2)` | `PrivateChatMsg` | `SendPrivateChatMsg` | `ProcessCommand(2)` appends private chat. |
| `(4,3)` | `CommandBag` | `SendCommandBag` | `ProcessCommand(3)` applies server command flags/state. |
| `(4,4)` | `WeatherChange` | `SendWeatherCmd` | `ProcessCommand(4)` applies weather command. |
| `(4,5)` | `TimeCmd` | `SendTimeCmd` | `ProcessCommand(5)` applies time command. |
| `(4,6)` | `GetAcvment` | `SendAcvmentGet` | `ProcessCommand(6)` applies the achievement notification. |
| `(4,99)` | diagnostic string | **No current server emitter found** | `ProcessCommand(99)` is a receiver-only diagnostic path. |

There are **46 active server→client send pairs**. `(4,99)` is a receiver-only diagnostic case, not an active server emitter.

## Authority and audit findings

1. **Direction-specific collisions are real.** `(1,8)` means `GameOver` server→client, but the server rejects client→server legacy cooldown writes. `(1,14)` means `TimetableSyn` server→client, but the server rejects client→server slot-machine requests. Any future enum/DTO refactor must model direction, not use one global pair-to-name map.
2. **Cooldown authority is server-side.** `UpdateCardCD` is `(2,4)` server→client. The client→server `(1,8)` path is deliberately rejected; the old audit table incorrectly described it as an active client emitter.
3. **Preview paths are non-authoritative and now reject non-finite coordinates.** The three preview dispatchers validate `GridPos` with `IsFinitePosition` before preview/grid mutation or forwarding. Board-bound checks are not added because previews may intentionally track a cursor outside a valid placement cell.
4. **Map marker path now rejects non-finite coordinates.** `ChangeMap` validates `Pos` before overwriting the player name or updating the server roster. No new board/map bounds policy was introduced.
5. **Chat markup injection was confirmed and hardened.** `HandleChatMessage` forwards raw text; `ChatText.GetContent` previously assigned it to `UnityEngine.UI.Text.text` while `ChatText.prefab` had `m_RichText: 1`. This allowed user-supplied rich-text tags to alter the appearance of chat messages (visual spoofing/hiding, not code execution). The current local fix sets `m_RichText: 0` and forces `text.supportRichText = false` in both render overloads; `Tools/test_chat_text_rich_text_safety.py` protects both paths. The server still applies size/rate limits; other non-chat text consumers are outside this finding.
6. **Host broadcast asymmetry is intentional but easy to break.** Broadcast helpers skip `ServerClientId`; host UI/state must be updated directly or via `SendMessageToClient`. A future sender/receiver refactor must preserve this path.
7. **The DTO inventory is separate.** See `NETWORK_DTO_SERIALIZATION_FINDING.md` for serializability and `NETWORK_PROTOCOL_AUTHORITY_AUDIT.md` for authentication, server-authority and rate-limit details. No wire change is authorized by this audit.
