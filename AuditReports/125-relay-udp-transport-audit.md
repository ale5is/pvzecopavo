# Relay UDP transport audit — 2026-12-25

## Result

The restored Relay path is internally consistent with the original Unity Transport UDP contract. This is a source-level lifecycle/ordering audit, not a live Relay service acceptance test.

## Host path

`OnlineNetworkServer.StartRelayServer`:

1. Rejects missing GameManager, an existing online session, missing NetworkManager/UnityTransport, and a missing Unity Services initializer.
2. Initializes Unity Services and checks the request generation after the await.
3. Creates a Relay allocation and checks cancellation again.
4. Configures `UnityTransport.SetRelayServerData(new RelayServerData(allocation, "udp"))`.
5. Retrieves the join code and checks cancellation before starting NGO host mode.
6. Starts the host, configures additive client scene synchronization, initializes the host player, and returns the join code.
7. Uses `finally` to release the in-progress flag. Exceptions shut down the listening manager and clear server state when the request is still current.

`CancelRelayStart` invalidates the generation through `CloseServer`; `CloseServer` shuts down a listening NetworkManager and clears server state. The generation is also invalidated during server destruction.

## Client path

`OnlineNetworkClient.JoinRelayGame`:

1. Validates GameManager, session state, NetworkManager, local save, join code and Unity Services initializer.
2. Initializes Unity Services and obtains `JoinAllocation`.
3. Checks the request generation after each await.
4. Configures `UnityTransport.SetRelayServerData(new RelayServerData(allocation, "udp"))`.
5. Prepares application authentication, registers NGO callbacks, starts the client and installs the message handler/connection timeout.
6. Cleans up NGO listeners and pending player state if `StartClient` fails or an exception occurs.

`CancelPendingClientJoin` increments the generation, unregisters callbacks/message handlers and shuts down a client-only listening manager.

## Automated evidence

- Added `test_relay_host_and_client_keep_original_udp_allocation_sequence` to `Tools/test_online_network_lifecycle.py`. It guards the host/client UDP endpoint selection, service/allocation ordering, NGO start ordering, additive host scene synchronization, cancellation generation and failure cleanup.
- Focused Python checks after adding the Relay contract assertions: `test_online_network_lifecycle.py` 16/16; `test_multiplayer_connection_architecture.py` 15/15; `test_lan_network_smoke.py` 2/2.
- `compileall Tools` and `git diff --check` passed after the initial test addition.
- Unity `2022.3.62f3` `ProjectAuditRunner.RunBatch`: exited batchmode successfully. The generated audit summary reports **3/3 LAN/Relay UDP transport checks passed, 0 transport failures, 0 Missing Scripts**, 250/250 prefabs and 13/13 scenes; two existing serialized references remain documented. This was an Editor architecture/static audit, not a Play Mode or live Relay test. Unity emitted its existing no-ULF/token-cache licensing warnings, but the audit completed and wrote its summary.
- The initial PR head had no GitHub Actions run because `pvz-static-audit.yml` only watched pushes to the architecture branch. It now watches pushes to both PR branches (`fix/restore-udp-transport` and `maintenance/refresh-generated-audit-inventories`) and also pull requests targeting the architecture/transport branches. The push trigger makes validation independent of whether the workflow has reached the repository default branch; the first branch runs are pending after this update is pushed.
- Full Python suite: 1036 tests, 3 failures unrelated to the Relay change: GameplayUI component index expects 3658 rows but current inventory has 3659; scene dependency CSV outputs do not match the current serialized graph; and the script map omits eight current mobile/GLES2 scripts while retaining the removed DTLS helper. These generated inventories are not rewritten in this transport-only change.

## Live-service limitation

### Live Relay acceptance — 2026-12-25

- Built the current Windows Player with Unity `2022.3.62f3`: **Succeeded, 0 errors, 1 warning**. The warning is Unity Services' Editor-side `ProjectUnlinkBuildWarning`; it did not prevent runtime Services initialization or Relay allocation.
- Added `RelayNetworkSmokeRunner`, a Player-only two-process harness that calls the production `MultiplayerSessionService.StartRelayHostAsync` / `JoinRelayAsync` paths. It checks real Unity Authentication, Relay allocation/join, NGO transport connection, the game's application-level player handshake, additive scene synchronization, unique scene/session owners, and isolated save directories. `LanNetworkSmokeRunner` explicitly yields when the Relay-specific command flag is present.
- First run exposed that two same-product processes shared the same local Authentication persistence and therefore the same anonymous `PlayerId`. Both connected, but this was not accepted as the final independent-player proof.
- Built a second validation Player using temporary `companyName=PavoRelaySmoke` / `productName=PAVOPVZ-RelayClient`; `RelaySmokeBuildVariant.BuildClient` restores the original PlayerSettings in `finally`. The second run used separate persistent-data roots and produced **two distinct anonymous Unity PlayerIds**.
- Final live run: host successfully initialized Unity Services and Authentication, created a Relay allocation, retrieved a join code, configured `RelayServerData(..., "udp")`, and started NGO host mode. The independent client initialized its own Authentication identity, obtained the join allocation, started NGO client mode and connected through Relay UDP.
- Host observed `ConnectedClientsIds.Count == 2` and the exact expected client player name after the game's application handshake. Client observed `OnlineNetworkClient.ConnectionEstablished`, `GameManager.isOnline`, NGO connected state and `SynchronizeComplete`; all ten expected additive scenes were loaded exactly once. Both roles logged **PASS** and exited with code **0**.
- Both isolated save directories remained empty. No production networking code, scene, prefab, gameplay asset, credentials, project ID, organization ID or Unity Services setting was changed. `companyName` / `productName` were restored to `DefaultCompany` / `PAVOPVZ` after the second build.
- The build-time Dashboard-link warning remains visible in the Editor, and `m_Enabled` / `cloudEnabled` remain `0`; however, the live allocation and join succeeded using the existing project ID and runtime configuration. No re-link or credential change was necessary for Relay runtime connectivity.
- Evidence is captured in the sanitized results summarized here; raw Player logs and temporary join codes are not retained. The validation builds and temporary profiles are removed after the test. The reusable smoke runner and identity-variant build helper remain in source for future repeatable checks.

**Result: live Relay UDP host → independent client → application handshake → additive scene sync: PASS.**

## Scope

No production networking code, authentication, gameplay, scene, prefab, or package files were changed by this follow-up. No DTLS code or certificate requirement was reintroduced.
