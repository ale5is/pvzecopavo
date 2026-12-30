# Level wave configuration audit — 2026-12-24

## Scheduler contract verified

`LVManager.CurrLVWave` uses `LV.Instance.Weights[0].Count` as the global wave count. `LVManager.NextWave` indexes each instantiated map's weight row with the same global `CurrLVWave`, and reads `BigWaveNum[BIGwaveNum]` without a bounds guard. The final configured wave must therefore be a big wave for every difficulty branch, and no later map row may be shorter than the first map's row.

## Inventory

- `LV.cs` contains **130** `LV*` definitions.
- **119** normal wave-scheduled definitions provide both `Weights` and `BigWaveNum`.
- **11** special definitions intentionally omit both: `LVPvP` and `LV12001` through `LV12010` (PvP / IZombie / VaseBreaker). `LVManager.RunLv` dispatches those through their special-mode handlers instead of the normal wave scheduler.
- All 175 authored `BigWaveNum` assignment lists are non-empty, sorted and unique. Each difficulty wave count has a matching final big-wave marker at `waveCount - 1`; this prevents the unguarded `BigWaveNum[BIGwaveIndex]` access from exhausting the list before the level ends.
- Every map row has at least as many wave entries as the first map row, so the shared `CurrLVWave` index cannot exceed a later map row.

## Known unused trailing weight data

The first map row determines when the global level ends. Two levels have longer trailing rows on later maps; those final entries are never reached by the current scheduler:

| Level | Easy/Hard map row lengths | Unused trailing entries |
|---|---|---|
| `LV10046` | `(11, 12)` in both difficulty branches | 1 on map 2 in each branch |
| `LV10049` | Easy `(13, 14, 14)`; Hard `(12, 12, 12)` | 1 on maps 2 and 3 in Easy |

These rows are safe from index-out-of-range because they are longer, not shorter. They are retained unchanged because trimming them could alter intended level balance; confirm the design before modifying them.

## Regression coverage

`Tools/test_level_wave_configuration.py` adds three tests:

1. Every normal level has both wave weights and big-wave markers; every no-wave definition is one of the explicit special modes.
2. Big-wave lists are ordered, unique, reachable, and end on the final wave for every configured difficulty wave count.
3. Later map rows never end before the first map row; the only longer-row exceptions are the two documented levels above.

The new tests pass as part of the full **1043/1043** Python Tools suite. No LV gameplay data was changed by this audit.
