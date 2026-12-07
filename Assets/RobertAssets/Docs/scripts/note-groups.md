# NoteGroups

[← Back to contents](../README.md)

**File:** [`Assets/Scripts/NoteGroups.cs`](../../../Assets/Scripts/NoteGroups.cs)
**Namespace:** `PianoMasters.Notes`

Charts in the normal [format](../charts.md) only contain single notes (pitch, start, hold). `NoteGroups` finds patterns in those notes and groups them so each group is shown as **one** Chord, Slide or Trill note. Judging doesn't change: ComboJudge still scores every chart note separately (a chord as a chord, slide and trill members as taps). Only what falls is different.

> **Only use it on charts written with Chord/Slide/Trill note types in mind** (Ex: Extended Tutorial lessons).

## `NoteGroups.Find`

```csharp
List<NoteGroup> Find(IReadOnlyList<LoadSong.Note> notes,
                     int maxChordKeys = 2, int minRun = 4, double maxGap = 0.5)
```

Detection rules:

| Group | Rule |
|---|---|
| **Chord** | 2 to `maxChordKeys` taps on different keys starting within `ChordGap` (0.01 s) of each other |
| **Trill** | at least `minRun` taps in a row alternating between two keys 1–2 lanes apart (a b a b …) |
| **Slide** | at least `minRun` taps in a row stepping 1–2 lanes, all in the same direction |

- Notes in a run must be at most `maxGap` seconds apart.
- Holds (≥ `MinHoldSeconds` = 0.5 s) and notes that start together break runs.
- Trill is checked before Slide at each position.

### Constants
| Name | Value | Matches |
|---|---|---|
| `ChordGap` | 0.01 s | `ComboJudge.chordGap` |
| `MinHoldSeconds` | 0.5 s | ComboJudge and NoteSpawnerRig hold cut-off |

## `NoteGroup`

| Member | Description |
|---|---|
| `NoteType type` | Chord, Slide or Trill |
| `List<LoadSong.Note> members` | The chart notes, in time order |
| `Leader` / `Last` | First and last member. The leader spawns the note on its key |
| `StartTime` / `EndTime` | Leader start; latest member end |
| `int[] OtherKeys()` | Chord: the other keys. Slide: the end key. Trill: the alternate key |
| `int[] MemberKeys()` / `float[] MemberOffsets()` | Passed to `Note.SetMembers` |
| `double Duration()` | Slide: until the last key, plus up to 0.2 s of rest. Trill: until the last note ends |

## Usage

[TutorialController](tutorial-controller.md) does this for each Extended Tutorial lesson:

```csharp
double start = level.AppendChart(chart, out List<LoadSong.Note> notes, leadIn);
List<NoteGroup> groups = NoteGroups.Find(notes);
rig.RegisterGroups(groups);   // same frame, before the rig queues the notes
```
