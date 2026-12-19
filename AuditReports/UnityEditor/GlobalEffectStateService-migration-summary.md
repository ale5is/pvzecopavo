# Global effect state ownership after service-owner split

- GameplayWorld Managers root identity remains fileID 597; it now contains the seven tightly-coupled gameplay managers only.
- GlobalEffectStateService owns its independent active root in GameplayWorld: GameObject fileID 468067431, component fileID 468067432.
- The service retains its serialized same-scene PlantManager (5452) and ZombieManager (5453) dependencies; the original active-effect list and weather rules were copied without changing their contents.
- NormalSprite is now an independent CoreServices root. Its NormalSpriteCatalog asset and all 75 original sprite/prefab references remain unchanged.
- LvItemManager is now an independent WorldRuntime root. SkyManager resolves it through LvItemManager.Instance, eliminating the former serialized component reference.
- GobalEffManager remains the presentation-only state-change subscriber under GameplayUI Canvas/Battle/EffPanel; its same-object GlobalEffectViewAdapter owns the six original EffImages bindings, with all Image targets and visual state unchanged.
- Canvas SkyManagerGameplayPortsAdapter remains a PvP-only adapter and retains its original PvPSelector reference.
- Multiplayer.unity remains the owner of ServerOnlineManager, ServerOnlineHost, ServerOnlineClient and the multiplayer presentation adapter; SkyManager resolves network commands through OnlineNetworkServer.Instance.
- The state service has no Canvas dependency or camera dependency. Plant/zombie consequences remain explicit Inspector references, and all scene-object references remain inside their owning additive scene.
- Runtime initialization order is explicit: CoreServices, then WorldRuntime, then GameplayWorld.
- Editor ownership validation: PASS. NormalSprite catalog disk-reload verification: 75/75 references PASS.
- Play Mode validation is tracked separately; the disposable sandbox currently exposes a MonoScript import issue for BootLoader/GameManager/SwfManager and is not counted as a gameplay PASS.
- Exact ownership report: AuditReports/60-global-effect-state-service-ownership.csv.
