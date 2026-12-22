# Profile-selection registry subsystem reset — 2026-12-22

## Finding

The cross-scene registry audit found that `ProfileSelectionPresentationRegistry` was the only one of the six remaining additive-scene presentation registries without a `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` reset. The other five already clear their static provider at subsystem startup.

The profile-selection provider is owned by `FrontendCatalog` while its consumer (`GameManager`) persists from `Boot`. `ChooseSave.Awake` registers and binds the live provider; `ChooseSave.OnDestroy` unregisters it and unbinds the same instance. Those normal scene-lifetime paths remain unchanged. A subsystem reset additionally prevents a static reference from a prior Play session surviving when Unity Domain Reload is disabled or static state is otherwise retained.

## Change

- Added private `ProfileSelectionPresentationRegistry.ResetForSubsystemRegistration()`, which clears only `Current`.
- Extended the ChooseSave presentation port test to require the subsystem reset and its clearing assignment.
- Extended `ChooseSavePresentationMigration.ValidateSourceContract()` to reflectively require a parameterless static reset method carrying exactly one `RuntimeInitializeOnLoadMethodAttribute`.
- No changes to `GameManager` binding order, `ChooseSave` Awake/OnDestroy registration, interface calls, scene loading, serialized data, scene YAML, prefab references or persistent UnityEvents.

## Verification

- Focused tests: ChooseSave presentation port **5/5**, ChooseSave migration **6/6**, Multiplayer scene registry/bootstrap **5/5**, Weather presentation **11/11**.
- Full Python Tools suite: **985/985 PASS**.
- `Tools/audit_static.py`, `compileall Tools` and `git diff --check`: PASS. Static audit inventory remains 796 C# scripts; the method/callsite indexes now include the two new reflection lookups (6,783 call-site records, previously 6,781). No GUID or SCRIPT_MAP cardinality changes.
- Unity Editor `ProjectAuditRunner`, Play Mode and Player build were not run for this small static lifecycle hardening change. GitHub Actions validation is pending publication.

## Compile regression follow-up — 2026-12-22

- Review found the new `RuntimeInitializeOnLoadMethod` attribute was added without importing its `UnityEngine` namespace. No global UnityEngine using exists in the project, so the registry source would not compile even though the source-contract test passed.
- Added `using UnityEngine;` and a regression test that fails when the namespace import is absent. The new test was observed failing before the source fix and passing afterward.
- The focused ChooseSave presentation suite passes **7/7**; the complete Python Tools suite passes **987/987**; `compileall Tools` and `git diff --check` pass.
- Added the focused test to the static workflow's push path filter and explicit test command, so CI runs the regression instead of only triggering without executing it.
- Compiled the exact registry source with a minimal interface stub against Unity 2022.3.62f3 `UnityEngine.CoreModule.dll`: the pre-fix `HEAD` source failed with the expected `CS0246` for `RuntimeInitializeOnLoadMethod`/`RuntimeInitializeOnLoadMethodAttribute`, while the fixed source compiled successfully. This is a focused source compile check, not a full Unity project/Editor compile.
- Full Unity Editor/project compilation remains unverified: the local Unity 2022.3.62f3 batch launch cannot acquire a license (`No ULF license found`, `Token not found in cache`), and GitHub Editor audit run 186 skipped its Editor job for the same missing repository license secret.
- GitHub Actions run **341** for commit `43042bb2` completed successfully: the full-project static audit and reconnect credential-store behavior jobs both passed.
