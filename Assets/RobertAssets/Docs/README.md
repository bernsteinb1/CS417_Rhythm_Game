# Robert's Docs: Notes, Spawning and the Tutorial

A guide to Robert's prefabs and scripts. They cover the falling notes (Tap, Hold, Chord, Slide, Trill and the black-key versions), the spawner that feeds them from a chart, the Miss Plane that catches missed notes, and the Tutorial / Extended Tutorial levels.

All note scripts are in the `PianoMasters.Notes` namespace in [`Assets/Scripts/`](../../Assets/Scripts). The prefabs, charts, tutorial scripts and scenes are in [`Assets/RobertAssets/`](../../Assets/RobertAssets).

## Table of contents

### Prefabs
| Page | What it covers |
|---|---|
| [Note prefabs](prefabs/note-prefabs.md) | `Note_Tap`, `Note_Hold`, `Note_Chord`, `Note_Slide`, `Note_Trill`, and the `_Black` variants of Tap, Hold and Chord |
| [Piano Assembly](prefabs/piano-assembly.md) | Drop-in gameplay rig. Includes: piano, hit line, note spawner, pause menu, load delay |

### Scripts
| Page | Scripts | Role |
|---|---|---|
| [Note, NoteStats, NoteType](scripts/note.md) | `Note.cs`, `NoteStats.cs`, `NoteType.cs` | Root component and per-note stats on every note prefab |
| [NoteMotion](scripts/note-motion.md) | `NoteMotion.cs` | Falling, hold draining, slide travel, timeouts (Euler integration) |
| [NoteSpawnerRig and NoteSpawner](scripts/note-spawner-rig.md) | `NoteSpawnerRig.cs`, `NoteSpawner.cs` | Builds one lane per key, feeds chart notes in, and reflects hits and misses onto notes |
| [NoteGroups](scripts/note-groups.md) | `NoteGroups.cs` | Turns runs of chart notes into Chord, Slide and Trill notes |
| [MissPlane and NoteHitbox](scripts/miss-plane.md) | `MissPlane.cs`, `NoteHitbox.cs` | Collision volume that catches missed notes and tracks miss stats |
| [Note visuals](scripts/note-visuals.md) | `NoteApproachGlow.cs`, `HoldNoteBody.cs`, `ChordNoteLayout.cs`, `SlideNoteLayout.cs`, `TrillNoteLayout.cs`, `NoteLanes.cs` | Glow timing cue and per-type layout of multi-part notes |
| [TutorialController](scripts/tutorial-controller.md) | `TutorialController.cs` | Runs the Tutorial and Extended Tutorial lessons |
| [DelayedActivate](scripts/delayed-activate.md) | `DelayedActivate.cs` | Holds the Level back until the scene has finished loading |

### Data
| Page | What it covers |
|---|---|
| [Charts](charts.md) | Chart JSON format and the tutorial / special-note charts |

## Flowchart

```mermaid
flowchart LR
    Chart[Chart JSON] --> Level["Level + LoadSong<br/>(Bryce)"]
    Level -- GetUpcomingNotes --> Rig[NoteSpawnerRig]
    TC[TutorialController] -- AppendChart --> Level
    TC -- RegisterGroups --> Rig
    Rig -- Enqueue --> Sp["NoteSpawner<br/>(one per key)"]
    Sp -- "Spawn Timer hits 0" --> Rig
    Rig -- Instantiate --> Note[Note prefab]
    Note --> Motion[NoteMotion]
    Note --> Visuals[Layout / glow scripts]
    Judge["ComboJudge<br/>(Brian)"] -- "marks hit / missed" --> Level
    Rig -- "Engage / End / Drop" --> Note
    Note -- falls into --> MP[MissPlane]
```

1. **Level**: (Bryce) loads a chart and keeps the song clock.
2. **NoteSpawnerRig**: asks the Level for upcoming notes and queues each one on the **NoteSpawner** above its key.
3. When a spawner's **Spawn Timer** runs out, the rig instantiates the right **note prefab** and fills in its **NoteStats**.
4. **NoteMotion**: moves the note down to the hit line, and the visual scripts lay it out and make it glow.
5. **ComboJudge**: (Brian) judges key presses and marks chart notes `hit` or `missed`. The rig mirrors that onto the note: taps end, while Hold, Slide and Trill notes latch onto the line and drain.
6. A missed note falls into the **MissPlane**, which updates its stats and destroys the note.
