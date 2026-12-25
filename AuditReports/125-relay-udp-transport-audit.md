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

No Relay allocation or real host/client join was attempted. `ProjectSettings/UnityConnectSettings.asset` has `m_Enabled: 0`; the existing build-validation record also says the Unity project is not linked to a Dashboard project. A live acceptance test requires the project's Unity Services link/authentication to be enabled and two running Players (or equivalent independent clients). No live Relay success is claimed.

## Scope

No production networking code, authentication, gameplay, scene, prefab, or package files were changed by this follow-up. No DTLS code or certificate requirement was reintroduced.
