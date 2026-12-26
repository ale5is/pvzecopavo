# Custom content store extraction

- `CustomContentStore` owns custom map/level loading, default creation, path validation, encrypted saves, reference scans and managed deletion. `GameManager` retains platform-specific root selection and compatibility facades.
- Temporary-filesystem validation covers default map/level values, unique names across canonical/backup/legacy candidates (including directory collisions), encrypted round-trip, legacy recovery, corrupt-map/default suppression, incomplete map/level scans, traversal/sibling/wrong-extension/reparse-point rejection and backup-first deletion recovery: PASS.
- Temporary test files are removed after validation; no user saves or project custom content are accessed.
