# Frontend background, lawn mower and first-run profile fixes — 2026-12-22

## Defects reproduced

- The main-menu yard/house/trees and several frontend sprites used URP `Sprite-Lit-Default` while the frontend composition did not provide reliable 2D illumination for those renderers. In the Windows Player, the yard rendered as a near-black silhouette even though the source sprites were correctly colored.
- The first-profile path called the ordinary `ShowAddUser(false)` route. That route activated the profile-selection panel before displaying the new-user form, so first launch showed both flows at once.
- All 13 `LawnMower.prefab` SpriteRenderers referenced the URP lit material. In the tested gameplay runtime they rendered black despite valid colored source sprites.

## Changes

- Replaced the 20 `Sprite-Lit-Default` material references in `FrontendCatalog.unity` with Unity's built-in `Sprites-Default` material, retaining every GameObject, component, Sprite GUID, sorting layer/order, transform, hierarchy and event. This covers the frontend yard/background and the other affected frontend sprite/particle renderers.
- Replaced the 13 lit-material references in `LawnMower.prefab` with the built-in `Sprites-Default` material. All Sprite GUIDs, child objects, animation bindings, sorting values and the explicit Shadow sprite remain unchanged.
- Added `IChooseSavePresentation.ShowFirstAddUser()`. Its adapter keeps the profile-selection panel inactive and opens only the first new-user form. `ChooseSave.ShowFirstAddUser()` uses this distinct route.
- Removed the implicit `ChooseSave.ShowPanel()` call from `AddUser.Display`; panel ownership now stays with `ChooseSavePresentationAdapter`, which already opens the panel for ordinary add/edit-user flows. The first-run path cannot accidentally reopen it.
- Extended the ChooseSave Editor validator and Python source-contract tests to protect first-run isolation and the unlit material assignments.

## Validation evidence

- Focused ChooseSave/rendering contract tests: **9/9 PASS**.
- Full Python Tools suite: **989/989 PASS**; `compileall Tools` and `git diff --check`: PASS.
- Unity 2022.3.62f3 Windows x64 validation build in the isolated sandbox: **Succeeded**, **0 errors**, **1 BuildSummary warning**, output **350,529,300 bytes**.
- Local Unity `ProjectAuditRunner.RunBatch`: **55 PASS validators**, **0 exceptions**, exit code 0.
- Windows Player on Direct3D 11 / AMD Radeon(TM) Graphics:
  - Main-menu screenshot `WindowsPlayerVisualFix2b.png`: yard, house, trees, clouds and UI render in their expected colors; the prior black silhouette is gone.
  - Gameplay screenshot `WindowsPlayerVisualFix2-adventure.png`: all four lawn mowers render with their red body/black wheels and textures, rather than black untextured shapes.
  - Fresh first-run test screenshot `WindowsPlayerFirstRunTest.png`: only the `Nuevo usuario` form appears; the profile-selection panel is not opened over it.
  - First-run Player log: 0 exceptions, 0 shader errors and 0 `[UIManager]` errors. The normal gameplay Player log also has 0 `[UIManager]` errors.
- The first-run test used temporary sandbox-only `companyName/productName` values (`PavoVisualTest`) to obtain a fresh LocalLow path. `ProjectSettings.asset` was restored afterward and the empty test-only LocalLow folder was removed. Production user saves/custom content were not touched.

## Limits

- These checks cover the reproduced menu, first-profile and mower defects on Windows x64. They do not certify every menu screen, animation/effect, resolution, multiplayer state, Android GLES2 rendering or physical-device behavior.
- No gameplay code, source textures, Sprite assets, scene hierarchy, prefab child hierarchy, component fileIDs, persistent UnityEvents or serialized sprite references were changed. PR #4 remains Draft; no merge.
