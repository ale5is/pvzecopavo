# Remaining presentation registries — cross-scene boundary audit — 2026-12-22

The five `UIManager`-local Canvas registries removed in batch 36 were the remaining same-hierarchy providers. The six other presentation registries were inspected and are intentionally retained. Their provider and consumer live in different additive scenes, and some consumers can initialize before the provider scene is loaded. Replacing these with a simple `UIManager` field or same-scene component lookup would change startup/lifetime semantics.

| Registry | Provider scene | Consumer(s) | Why the registry remains |
|---|---|---|---|
| `MultiplayerScenePresentationRegistry` | `Multiplayer.unity` (`MultiplayerScenePresentationAdapter`) | `GameplayUI` (`BattlePlayerList`, `PlayerShow`) | The multiplayer presentation root is a separately loaded scene. The adapter resolves its shovel/hammer animators and selector from its own scene root; the consumer scripts must tolerate the provider not existing yet or being unloaded. |
| `ProfileSelectionPresentationRegistry` | `FrontendCatalog` (`ChooseSave`) | `Boot` (`GameManager`) | `GameManager` is persistent from Boot while the profile-selection UI is loaded later. The registry is a late-bound handoff between the persistent owner and the catalog scene. |
| `WeatherPresentationRegistry` | `GameplayUI` (`WeatherPresentationAdapter`) | `GameplayWorld` (`SkyManager`) | The weather controls are owned by the UI scene, while weather state is owned by GameplayWorld. GameplayWorld is loaded before GameplayUI in the bootstrap sequence. |
| `WeatherWorldPresentationRegistry` | `CameraPresentation` (`WeatherWorldPresentationAdapter`) | `GameplayWorld` (`SkyManager`) | The five weather visual objects live in the independently loaded CameraPresentation scene, not under the GameplayWorld or UI hierarchy. |
| `CameraVolumePresentationRegistry` | `CameraPresentation` (`CameraVolumePresentationAdapter`) | `GameplayUI` (`Timetable`) | The URP Volume is owned by the camera scene, while Timetable consumes it from the UI scene. The provider must survive independently of the UI scene's object hierarchy. |
| `WorldLightingPresentationRegistry` | `WorldLighting` (`WorldLightingPresentationAdapter`) | `GameplayWorld` (`SkyManager`) | The Light2D/Lightning/Volume roots were deliberately extracted into their own additive scene; SkyManager is in GameplayWorld. |

## Bootstrap evidence

`FrontendCatalogSceneBootstrap` loads CoreServices, WorldRuntime, GameplayWorld, GameplayEffects, CameraPresentation, GameplayUI, FrontendCatalog, Multiplayer and WorldLighting as separate additive scenes. The order differs by provider: GameplayWorld precedes GameplayUI; FrontendCatalog, Multiplayer and WorldLighting are loaded after GameplayUI. This is precisely why a single `UIManager.Awake` scan cannot replace all six registries. A replacement would require an explicit scene orchestration service or provider-ready/unloaded event contract, plus tests for both load orders and teardown. That is a separate architectural redesign, not a safe mechanical owner move.

## Other remaining boundary

`BattleEntryPresentationAdapter` remains a deliberate cross-subsystem command orchestrator. Its order is `Shovel.LvStart()`, `Glove.LvStart()`, then `CreatePanel.BattleUIOpen()`, before `UIManager` activates the Battle root. Moving it under one of those targets would change lifecycle or only relocate the dependencies. Any future change should redesign the battle-entry flow explicitly and add order/lifecycle tests.

## Conclusion

- All five same-Canvas presentation registries previously cached by `UIManager` have been removed in batch 36.
- The six registries above remain valid cross-scene bridges; do not delete or mechanically replace them without redesigning additive-scene ownership.
- No additional safe mechanical presentation-owner extraction was found in this pass.
