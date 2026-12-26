# Residual level0 root migration

- `Hammer` (4 GameObjects / 10 components) moved intact to runtime `GameplayEffects`; animator and all three SpriteRenderers remain active.
- `UniqueMaterialController` now clones from `sharedMaterial` once and destroys only its owned clone on teardown; an isolated preview verified the source material survives.
- `New` (35 GameObjects / 76 components) moved intact to non-build `PrototypeStaging`; Zombie_boss, Icecone and the unresolved original SWF GUID `e30b2d486f58dfc4f80a90d78687a533` are preserved.
- `TallNut_1` (1 GameObject / 2 components) moved intact to `PrototypeStaging`; its missing sprite assignment is unchanged.
- `debug` (1 GameObject / 2 components) moved intact to non-build `InputDebugTools`; GuestInputDebug remains inactive.
- `level0` remains the empty compatibility/entry scene loaded by Boot; all 29 original level0 roots are now extracted.
- PrototypeStaging and InputDebugTools are not in Build Settings or the runtime bootstrap.
