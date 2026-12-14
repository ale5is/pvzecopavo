# Level progress store extraction

- `LevelProgressStore` owns Wsave file recovery, legacy filename migration, list normalization, level ID generation, level-category selection and easy/hard result-recording rules.
- `GameManager` retains the public progress facade and owns active profile selection, SelectMap integration and current-level lifecycle.
- `LvSeries`/`LvSave` serialized schemas and `Wsave{series}.config` encryption/format remain unchanged.
- Real temporary-filesystem validation: canonical load/save, backup and legacy recovery, empty-save fallback, list sizing/IDs, result best-times/counters and cleanup: PASS.
- No user progress file or live level state was changed.
