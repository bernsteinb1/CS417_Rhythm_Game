# MissPlane and NoteHitbox

[← Back to contents](../README.md)

**Files:** [`Assets/Scripts/MissPlane.cs`](../../../Assets/Scripts/MissPlane.cs), [`Assets/Scripts/NoteHitbox.cs`](../../../Assets/Scripts/NoteHitbox.cs)
**Namespace:** `PianoMasters.Notes`

## MissPlane

A trigger volume just below the hit line with the visual appearance of a red line. A note that falls into it has been missed. The plane updates its own stats based on the note's type, flashes, and destroys the note.

**Setup:** none needed. [NoteSpawnerRig](note-spawner-rig.md) finds one in the scene or creates one. If **Fit Miss Plane** is on, the rig places it under the lanes at the depth a note reaches when its Hit Window closes (`−hitWindow × fallSpeed`), so a note that can still be hit is never caught. It's as wide as the lanes plus a margin.

The top face of the box is the plane. The box extends **below** it (`thickness`) so fast notes can't skip through between frames.

### Collision scripts

| Note | Miss Count | Points Lost | Type-specific stat |
|---|---|---|---|
| Tap | +1 | + Point Value | — |
| Chord | + Keys Remaining | + Point Value × Keys Remaining | — |
| Hold | +1 | + Point Value | Hold Time Lost + Hold Remaining |
| Slide | +1 | + Point Value × share of the slide not yet swept | Slide Lanes Lost + unswept lanes |
| Trill | + Trill Notes | + Point Value | Trill Notes Lost + Trill Notes |

In every case the note is then destroyed with `NoteEnd.Missed`.

### Inspector

| Group | Field | Default | Description |
|---|---|---|---|
| Stats | Miss Count, Points Lost, Hold Time Lost, Slide Lanes Lost, Trill Notes Lost | 0 | Read-only stats, shown for debugging |
| Shape | Thickness | 0.1 m | Box depth below the plane |
| | Depth | 0.1 m | Box size toward and away from the player |
| Look | Visuals | auto | Renderers to tint. If left empty, a thin unlit strip is created |
| | Strip Height | 0.004 m | |
| | Rest Color / Flash Color | dark red / bright HDR red | Flash colour glows with bloom |
| | Flash Seconds | 0.35 s | Flash fade time |
| Readout | Show Readout | on | One line of stats text under the strip |
| | Readout | auto | Optional `TMP_Text` to write into |
| | Readout Color | pale red | |

### Public API

| Member | Description |
|---|---|
| `static bool AnyActive` | True while any Miss Plane is enabled. Without one, [NoteMotion](note-motion.md) ends notes when their Hit Window closes |
| `event Action<MissPlane, Note> NoteCaught` | After the stats update, before the note is destroyed. The rig uses it for **Misses Cost Health** |
| `MissCount`, `PointsLost`, `HoldTimeLost`, `SlideLanesLost`, `TrillNotesLost` | Stat getters |
| `float Width` | Current width |
| `void Fit(float width)` | Resizes the plane and creates the strip and readout if needed |
| `void ResetStats()` | Clears all stats, e.g. on restart |

## NoteHitbox

Gives a note a small **trigger box at its head** so the Miss Plane can detect it.

- Notes move by script, so the box is on a **kinematic, gravity-free Rigidbody**. Unity needs a Rigidbody on one side for trigger events.
- It's on the **Ignore Raycast** layer and is a trigger, so it never pushes the player's hands or blocks XR ray interactors.
- The rig adds it at spawn time if the prefab doesn't have one.

| Field | Default | Description |
|---|---|---|
| Center | (0, 0.0105, 0) | Box centre in note space (just above the pivot) |
| Size | (0.03, 0.021, 0.02) m | Width × height × depth |

Only the head has a box, so a long Hold body passing through the plane doesn't trigger it. A hold note is caught when its head enters.
