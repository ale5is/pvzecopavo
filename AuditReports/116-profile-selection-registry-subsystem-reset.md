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
