# Piano Assembly

[← Back to contents](../README.md)

**Location:** [`Assets/RobertAssets/Prefabs/Piano Assembly.prefab`](../../../Assets/RobertAssets/Prefabs)

**Used in:** `Tutorial`, `OdetoJoy`, `JingleBells`, `Pokemon`, `Tetris`, `Zelda`, `Extended Tutorial`, `notes_test_scene`

A single drop-in prefab that holds everything a playable song scene needs around the piano. Put it in a scene, add a Level with a chart, and notes start falling onto the keys.

## Contents of prefab

| Part | Source | Purpose |
|---|---|---|
| `Piano` | `Assets/Prefabs/Piano` (nested) | Key sound objects; raises `Pressed` events for player hits |
| `PianoBase` | `Assets/RebeccaAssets/PianoBase` (nested) | Piano model; `KeyboardRegions` gives the position of each key |
| `scaledHitline` | `Assets/Prefabs/scaledHitline` (nested) | The white hit line (`HitLineCountdown`) that notes land on |
| `NoteSpawner` | `Assets/Prefabs/NoteSpawner` (nested) | Holds the [NoteSpawnerRig](../scripts/note-spawner-rig.md). The base prefab only assigns Tap and Hold; Piano Assembly overrides it to assign all eight note prefabs and the hit line |
| `PauseMenu` | — | Pause / Resume / Restart / Quit panel (`PauseMenu`) |
| `Timing Stats` | — | Timing readout (`TimingStats`) |
| [`DelayedActivate`](../scripts/delayed-activate.md) | — | Keeps the Level switched off until the scene has finished loading |

## Why prefab

All song scenes share one copy of the piano, hit line and spawner setup. A change made to the prefab, such as a new note prefab slot or a moved hit line, reaches every scene that uses it.

## Setup notes

- The rig finds the `Level`, `Piano`, `KeyboardRegions` and hit line on its own, so none of them need to be assigned in the scene.
- Lanes come from `KeyboardRegions`, not `Piano.keys`. The `Piano.keys` objects all sit at the piano's origin, so they can't be used for positions.
- `DelayedActivate` has **Find Level** on, so it switches the scene's Level off in `Awake` and back on once loading has settled. Don't untick the Level in the scene if you are using `DelayedActivate`.
- Scene-specific overrides should go on the scene's instance of the prefab, not the prefab asset.
