# DelayedActivate

[← Back to contents](../README.md)

**File:** [`Assets/RobertAssets/Scripts/DelayedActivate.cs`](../../../Assets/RobertAssets/Scripts/DelayedActivate.cs)
**Namespace:** `PianoMasters.Testing`
**Lives on:** [Piano Assembly](../prefabs/piano-assembly.md)

Keeps objects switched off until the scene has finished loading, then turns them on. Its main job is to hold back the **Level** (Level and LoadSong), so the chart and music don't start while Unity is still stuttering/lagging from the scene load. Otherwise the first notes would arrive out of sync with the music. Primarily created for testing use: not strictly necessary within each level, as Unity has sufficient time to load by the time the player gets through the Main Menu. 

## How it works

1. **`Awake`:** with **Find Level** on, it finds the scene's `Level` and deactivates it. All `Awake` calls run before any `Start`, so `Level.Start`, which starts the song clock, doesn't run yet.
2. **`Start` (coroutine):** waits until frames have stayed below **Smooth Frame Time** for **Settle Seconds** in a row, or until **Max Wait Seconds** have passed.
3. Waits **Delay Seconds** more (real time), then reactivates the Level and every object in **Targets**.

Other scripts handle the late start. [NoteSpawnerRig](note-spawner-rig.md) waits one frame after the Level turns on before reading `SongTime`, and [TutorialController](tutorial-controller.md) waits for `level.Started` before its first lesson.

## Inspector

| Field | Default | Description |
|---|---|---|
| Find Level | on | Find and hold back the scene's Level automatically. This lets it live in a prefab |
| Targets | — | Extra objects to switch on. Leave them inactive in the scene |
| Smooth Frame Time | 0.05 s | Frames slower than this count as still loading |
| Settle Seconds | 0.5 s | How long frames must stay smooth |
| Delay Seconds | 1 s | Extra wait after loading has settled |
| Max Wait Seconds | 8 s | Start anyway after this long |
