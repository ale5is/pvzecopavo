# Game settings store extraction

- `GameSettingsStore` owns settings-file read/write, backup fallback, empty-file rejection, legacy defaults and value normalization.
- `GameManager` retains `LoadSetting`/`SaveSetting` and continues to apply settings to SetPanel, Screen, profile selection, audio and gameplay systems.
- The `SettingSave` serialized schema and `FixedInfo.SettingInfoName` file path are unchanged.
- Real temporary-filesystem validation: canonical load/save, backup recovery, empty canonical fallback, legacy defaults, clamping and no-temp-file cleanup: PASS.
- No user settings file, screen state, audio state or scene object was changed.
