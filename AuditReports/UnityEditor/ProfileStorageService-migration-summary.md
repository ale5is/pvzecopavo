# Profile storage service extraction

- `ProfileStorageService` owns encrypted profile serialization, managed-directory validation, atomic writes, backup recovery and legacy filename migration.
- `GameManager` retains its existing public profile APIs as compatibility facades and continues to own active profile selection and startup lifecycle.
- Existing `GameManager.Encrypt`, `Decrypt`, `PlayerSaveFileName`, and generic save-write entry points remain source-compatible.
- Real temporary-filesystem validation: canonical save/read, backup recovery, legacy filename recovery, path-boundary rejection and encryption round-trip: PASS.
- Temporary test files are removed after validation; no user profile or project save data is touched.
