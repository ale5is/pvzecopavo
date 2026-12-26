# Glove cursor and sprite presentation extraction — 2026-12-19

## Ownership change

`Glove` no longer serializes its six cursor sprite assets or caches the child cursor Transform. The same-object `GloveViewAdapter` implements `IGloveView`, owns all six sprites, and lazily resolves the original child named `glove`. `Glove` retains public writable compatibility properties, its input handlers, `Instance`, `Indicator`, and the `IGloveSeedBankContext` binding/placement behavior.

| Binding | Original asset / child | New owner |
|---|---|---|
| `AllGlove1` | `Assets/Sprite/AllGlove1.asset` (`8e6296719e28937479d024da272ca8df`) | `GloveViewAdapter.allGlove1` |
| `AllGlove2` | `Assets/Sprite/AllGlove2.asset` (`5159e29e44d536145b28901ae5a4fe21`) | `GloveViewAdapter.allGlove2` |
| `PlantGlove1` | `Assets/Sprite/PlantGlove1.asset` (`61670f899e7c4a9438c0d92ec0d19383`) | `GloveViewAdapter.plantGlove1` |
| `PlantGlove2` | `Assets/Sprite/PlantGlove2.asset` (`72d69caa487b0214299bfc41a2cb9cf6`) | `GloveViewAdapter.plantGlove2` |
| `ZombieGlove1` | `Assets/Sprite/ZombieGlove1.asset` (`11e375039e1d5934fae20cc19c5d9a9c`) | `GloveViewAdapter.zombieGlove1` |
| `ZombieGlove2` | `Assets/Sprite/ZombieGlove2.asset` (`5bccfcdc4beed704ebc4b124135045dc`) | `GloveViewAdapter.zombieGlove2` |
| Runtime cursor | child GO `936`, Transform `4475`, Image `1760620984` | `GloveViewAdapter.GloveImage` (lazy `transform.Find("glove")`) |

The original `Canvas/Inicio/Glove` GO `158` and controller component `5019` are unchanged; adapter component `196579876` is attached to that same GameObject. `Indicator` remains serialized as null. No child, sprite asset, input event, or SeedBank placement behavior was changed.

## Validation

- Focused Unity `GlovePresentationMigration.RunBatch`: PASS. It verifies all six asset GUID/path/local IDs, writable compatibility properties, same-object adapter, original cursor child/Image identities, `Indicator`, pointer interfaces, SeedBank context, and saved-YAML close/reopen.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; all registered validators completed. Full audit summary: 753 scripts, 250 prefabs, 13 scenes, zero Missing Scripts, two previously documented missing SWF references, 186 persistent UnityEvents and zero unresolved target methods.
- Focused Python tests: **7/7 PASS**; SCRIPT_MAP tests **11/11 PASS**; GameplayUI scene tests **5/5 PASS**.
- Full Python Tools suite: **828/828 PASS**, with `ResourceWarning` treated as an error. `compileall Tools` and `git diff --check`: PASS.
- Canvas field inventory remains **423 rows**: six sprite references now belong to `GloveViewAdapter`, all six correctly attributed to original source GO `158`, and zero stale Glove sprite rows. External-asset owner IDs are now derived from the adapter's exact `m_GameObject` graph edge rather than a hardcoded GO ID. No persistent UnityEvent targets the moved Glove controller or adapter.
- Exact scene graph: **12,941 rows / 9,159 scene-object edges**, 38 root-dependency groups, three cross-root pairs / 11 edges, and 27 Canvas subtree groups. Component index: **5,025** components, including the new Glove view adapter.
- SCRIPT_MAP: **753 C# paths**; zero missing metadata GUIDs, missing catalog rows, or stale catalog rows. The existing `SwampStone.cs` basename collision remains preserved as two distinct paths.

Unity evidence is retained in `AuditReports/UnityEditor/GlovePresentation-validation.log` and the full project audit summary. No Player build or gameplay Play Mode parity run was performed.
