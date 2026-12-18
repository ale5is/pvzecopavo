# Battle-entry presentation port ? 2026-12-18

- `UIManager` no longer owns serialized `Shovel`, `Glove` or `CreatePanel` references. The existing public `OpenBattleUI()` compatibility method delegates to one `IBattleEntryPresentation` provider before preserving the existing QuickChat and BattleUI activation sequence.
- `BattleEntryPresentationAdapter` is attached to the existing active Canvas root (GameObject 914). It owns the exact original Shovel component 4912 (GameObject 44), Glove component 5019 (GameObject 158) and CreatePanel component 5274 (GameObject 430). The Shovel GameObject remains activeSelf under the inactive Battle parent; no visual hierarchy or gameplay component was moved.
- Adapter dispatch preserves null guards and Shovel -> Glove -> CreatePanel call order. `LVManager` retains its two `UIManager.Instance.OpenBattleUI()` callsites.
- `BattleEntryPresentationMigration` validates exact scene identities, active Canvas provider, removed UIManager fields, serialized adapter references, inactive-parent Shovel state, and disk save/reopen. Isolated preview scenes may omit this provider; the actual GameplayUI validator still requires exactly one.
- Full Python suite / current Unity Editor audit validation are recorded in `CONTINUATION_STATUS.md` after final rerun.
