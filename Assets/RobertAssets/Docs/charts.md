# Charts

[← Back to contents](README.md)

**Location:** [`Assets/RobertAssets/Charts/`](../../Assets/RobertAssets/Charts)

Charts are JSON files read by Bryce's `LoadSong` (`Assets/BryceAssets/Scripts/LoadSong.cs`). This page briefly covers the format as the note and tutorial code uses it, but implementation was done by Bryce and should be credited as such. Sections after Format (starting from "Chord, Slide, and Trill in charts") cover Robert's contributions. 

## Format

```json
{
    "title": "Tutorial - Hold",
    "scene": "Tutorial",
    "length": 6,
    "offset": 0.0,
    "filepath": "",
    "measures": [
        { "meta": { "tempo": 80.0, "beats": 4, "subdivision": 2 }, "notes": [] },
        { "notes": [ { "pitch": "C4", "start": 0, "hold": 2 } ] }
    ]
}
```

| Field | Description |
|---|---|
| `filepath` | Audio clip under `Resources/Songs/`. Leave it empty for lesson charts with no music |
| `offset` | Seconds to shift the audio against the chart |
| `measures[].meta` | Optional. `tempo` (BPM), `beats` per measure, `subdivision` per beat. Carries over to later measures until changed |
| `notes[].pitch` | `C3` to `C5`, with sharps and flats (e.g. `F#4`, `Bb3`). Maps to key index 0–24 (`C4` = 12) |
| `notes[].start` | Position in the measure, in **subdivisions** (with `subdivision: 2`, start 1 is the "and" of beat 1) |
| `notes[].hold` | Length in subdivisions (default 1). Notes of at least **0.5 s** become [Hold notes](prefabs/note-prefabs.md#hold) |
| `repeat` | `{ "start": i, "end": j }` replays measures *i* to *j−1* |

**Converting to seconds:** `seconds = value × 60 / tempo / subdivision`.

### Chord, Slide, and Trill in charts
The format has no field for these note types. They're written as ordinary taps, and [NoteGroups](scripts/note-groups.md) detects them when the chart is played by the Extended Tutorial:
- **Chord:** two taps with the same `start` on different keys.
- **Trill:** 4 or more taps alternating between two keys 1–2 semitones apart.
- **Slide:** 4 or more taps stepping 1–2 semitones in one direction.

### Lesson-chart conventions
- The first measure is **empty** (4 beats). [TutorialController](scripts/tutorial-controller.md) plays its count-in clicks over it.
- `filepath` is empty; the tutorial has no backing music.

## Charts (Robert)

| File | Title | Used by | Contents |
|---|---|---|---|
| `tutorial_tap.json` | Tutorial - Tap | Tutorial → Tap lesson | One C4 tap at 80 BPM |
| `tutorial_hold.json` | Tutorial - Hold | Tutorial → Hold lesson | One C4 hold |
| `tutorial_black.json` | Tutorial - Black Keys | Tutorial → Black Keys lesson | C#4 tap, then F#4 hold |
| `tutorial_combo.json` | Tutorial - Combo | Tutorial → Combo lesson | 8 taps (combo sequence) |
| `hot_cross_buns.json` | Hot Cross Buns | Tutorial → Song step | 17 notes including 3 holds, 90 BPM |
| `special_chord.json` | Chord Lesson | Extended Tutorial → Chord lesson | 6 two-key chords, 75 BPM |
| `special_slide.json` | Slide Lesson | Extended Tutorial → Slide lesson | 3 five-note slides (up, down, up) |
| `special_trill.json` | Trill Lesson | Extended Tutorial → Trill lesson | 3 six-note trills (E–F, C–D, G–A) |
| `special_notes.json` | Tutorial+? | Extended Tutorial → Special combo lesson | Chords, slides and trills mixed (30 notes) |
| `tutorial_menu.json` | Tutorial | Main menu song list (`Assets/Prefabs/Bryce.prefab`) | Empty; opens the Tutorial scene, where TutorialController supplies the lessons |
