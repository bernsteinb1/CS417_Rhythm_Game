# Note visuals

[← Back to contents](../README.md)

**Namespace:** `PianoMasters.Notes`

These scripts only affect how a note **looks**. They read [`Note.Stats`](note.md#notestats) in `LateUpdate`, after [NoteMotion](note-motion.md) has updated it, and lay out the note's children to match. Except for `NoteLanes`, all of them are `[ExecuteAlways]`, so you can preview a prefab in the Scene view by editing its stats or moving it.

| Script | On prefabs | Purpose |
|---|---|---|
| [NoteApproachGlow](#noteapproachglow) | all | Glow and hit-edge brightness cue for timing |
| [HoldNoteBody](#holdnotebody) | Hold, Trill | Body length = remaining hold time |
| [ChordNoteLayout](#chordnotelayout) | Chord | Second head and bar over the other key |
| [SlideNoteLayout](#slidenotelayout) | Slide | Slanted ribbon; head travels along the keys |
| [TrillNoteLayout](#trillnotelayout) | Trill | Two heads, alternating glow |
| [NoteLanes](#notelanes) | — (static helper) | Finds where another key's lane is |

---

## NoteApproachGlow
**File:** [`NoteApproachGlow.cs`](../../../Assets/Scripts/NoteApproachGlow.cs)

Shows the player when to hit. The note tile's emission and the hit edge's colour **brighten as the note approaches the line**, peak when the hit edge is on it, then fade out over the Hit Window.

- `seconds = distance to line / fallSpeed`
- Before the line: `p = (1 − seconds / rampSeconds)²`. Eased in to not cause too much distraction, before brightening sharply just before the Hit line.
- After the line: `p` goes linearly from 1 to 0 over `hitWindow`.

| Field | Default | Description |
|---|---|---|
| Hit Line | nearest `HitLineCountdown` | If none is found, the Height stat is used |
| Glow Renderers | the tile | Renderers whose material has `_EmissionStrength` |
| Hit Edge | `Hit edge` | Bar tinted by `_BaseColor` |
| Ramp Seconds | 0.75 | How early the ramp starts |
| Peak Emission | 10 | Emission at the line |
| Edge Far / At Line Color | light grey / bright HDR white | |

**Read-only:** `Proximity` (0–1), `CurrentEmission` (used by TrillNoteLayout), `DistanceToLine` (m, negative once past the line).

---

## HoldNoteBody
**File:** [`HoldNoteBody.cs`](../../../Assets/Scripts/HoldNoteBody.cs)

Stretches the `Hold body` quad upward to `max(headLength, holdRemaining × fallSpeed)` and moves the tail trails to its top. Because Hold Remaining drains while the note is on the line, the body shrinks into the line by itself. On the first layout the trails are cleared so they don't draw a streak from the head.

| Field | Default | Description |
|---|---|---|
| Body | `Hold body` | Quad stretched along +Y |
| Tail Trails | edge trails | Moved to the tail |
| Head Length | 0.029 m | Minimum body length |
| Body Color | translucent cyan | Applied with a property block |

---

## ChordNoteLayout
**File:** [`ChordNoteLayout.cs`](../../../Assets/Scripts/ChordNoteLayout.cs)

Head 0 sits on the note's own key, and head *i* goes over `otherKeys[i−1]`. Heads without a key are hidden. If there are more keys than heads, the extra keys are ignored and a warning is logged once. The bar, hit edge and both trails are stretched or moved to cover all the heads, so the chord reads as one note.

| Field | Description |
|---|---|
| Heads | Head transforms. The prefab has two |
| Bar | `Chord bar` |
| Hit Edge, Left / Right Trail | Stretched or moved to the outer heads |
| Head Width | 0.03 (0.02 on `Note_Chord_Black`) |
| Fallback Lane Spacing | Used outside a rig (prefab preview) |

---

## SlideNoteLayout
**File:** [`SlideNoteLayout.cs`](../../../Assets/Scripts/SlideNoteLayout.cs)

- **End head** sits over the end key (`otherKeys[0]`), `holdRemaining × fallSpeed` above the line.
- **Start head** and the hit edge sit on the line at **Slide Position**, interpolated between the real key positions. This is the part the player follows.
- **Ribbon** is stretched and rotated between the two heads. The trails follow the end head's corners.

| Field | Default | Description |
|---|---|---|
| Start Head / End Head / Ribbon / Hit Edge | | Children |
| Left / Right Trail | | `TrailRenderer`s on the end head |
| Head Width | 0.03 | |
| Head Centre Y | 0.0105 | Start head's local Y |
| Ribbon Color | translucent violet | |

---

## TrillNoteLayout
**File:** [`TrillNoteLayout.cs`](../../../Assets/Scripts/TrillNoteLayout.cs) · `[DefaultExecutionOrder(100)]`

Puts the `Alternate head` over `otherKeys[0]` and widens the body, hit edge and trails to cover both heads. [HoldNoteBody](#holdnotebody) handles the body's length.

**Alternation:** the two heads' emission swings above and below `NoteApproachGlow.CurrentEmission`. It runs after the glow script, so this effect sits on top of it.
- **Chart trills** (with members): the head of the **next note to play** is bright. It switches `switchAfter` seconds after each note is due.
- **Otherwise:** a sine wave at `alternationsPerSecond`.

| Field | Default | Description |
|---|---|---|
| Main Head / Alternate Head | | Renderers with `_EmissionStrength` |
| Body / Hit Edge / Left / Right Trail | | |
| Body Extra Width | 0.018 m | Added to the gap between the heads |
| Alternations Per Second | 4 | Without chart members |
| Alternation Strength | 0.6 | How far each head swings above or below the base glow |
| Switch After | 0.1 s | Chart trills |

---

## NoteLanes
**File:** [`NoteLanes.cs`](../../../Assets/Scripts/NoteLanes.cs) · static class

```csharp
float NoteLanes.OffsetX(Note note, int key, float fallbackSpacing = 0.035f)
```

Returns the local X offset from the note's own lane to `key`'s lane. Inside a [NoteSpawnerRig](note-spawner-rig.md) it uses the spawner positions, which follow the piano's uneven key layout. Else it assumes even spacing.

