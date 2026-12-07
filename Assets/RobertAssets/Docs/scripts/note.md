# Note, NoteStats, NoteType

[← Back to contents](../README.md)

**Files:** [`Assets/Scripts/Note.cs`](../../../Assets/Scripts/Note.cs), [`NoteStats.cs`](../../../Assets/Scripts/NoteStats.cs), [`NoteType.cs`](../../../Assets/Scripts/NoteType.cs)
**Namespace:** `PianoMasters.Notes`

## Note

`Note` is the root component on every [note prefab](../prefabs/note-prefabs.md). It stores the note's type and stats, tracks whether the note is alive or engaged, and announces when it leaves play. It doesn't move the note ([NoteMotion](note-motion.md)) or judge it (ComboJudge, mirrored onto the note by [NoteSpawnerRig](note-spawner-rig.md)).

**Attach to:** the root of a note prefab. `[DisallowMultipleComponent]`.

### Inspector

| Field | Type | Description |
|---|---|---|
| Type | `NoteType` | Which kind of note this prefab is |
| Stats | `NoteStats` | Default stats; replaced from the chart when spawned |
| Visuals | `Renderer[]` | Renderers tinted by `SetColor()` |

### Public API

| Member | Description |
|---|---|
| `NoteType Type` | The prefab's type |
| `NoteStats Stats` | This instance's live stats. Other scripts read and write these every frame |
| `bool IsAlive` | Starts True, set to False once `End()` has been called |
| `bool Engaged` | Hold, Slide and Trill: true once the player has started the note on the line |
| `void Initialize(NoteStats chartStats)` | Called by the rig right after `Instantiate`. Clones the stats and sets up the type-specific ones (see below) |
| `void Engage()` | Marks a duration note as started. Ignored after the note has ended |
| `void End(NoteEnd reason, float destroyDelay = 0)` | **Death.** Raises `Ended` once, then destroys the GameObject |
| `void SetColor(Color c)` | Tints the `visuals` renderers using a `MaterialPropertyBlock` (`_BaseColor` and `_Color`) |
| `void SetMembers(int[] keys, float[] offsets)` | Slide and Trill made from several chart notes: each member's key and its time offset from the head |
| `int[] MemberKeys`, `float[] MemberOffsets` | Read back by NoteMotion (Slide) and TrillNoteLayout |
| `const float DefaultTrillRate = 8` | Notes per second assumed when a Trill's note count isn't known |

### Events

| Event | When |
|---|---|
| `Action<Note, NoteEnd> Ended` | Once, just before the note is destroyed. Use it for hit and miss feedback. The rig uses it to spawn hit or miss particles |

### `Initialize` details
- **Chord:** `keysRemaining = 1 + otherKeys.Length`
- **Slide:** `slidePosition = 0`
- **Trill:** if `trillNotes` isn't set, it becomes `max(2, round(holdRemaining × 8))`

### NoteEnd

| Value | Meaning |
|---|---|
| `Hit` | The judge called it a hit (taps and chords end this way) |
| `Missed` | Its Hit Window ran out, or the [Miss Plane](miss-plane.md) caught it |
| `Completed` | An engaged duration note whose Hold Remaining drained to 0 |

## NoteStats

`[Serializable]` plain C# class holding the stats of one note. The values on the prefab are defaults. The rig overwrites them on spawn, and [NoteMotion](note-motion.md) and the rig change them while the note is in play.

| Stat | Unit | Used by | Changed by |
|---|---|---|---|
| `height` | metres above the line | all | NoteMotion (falls at `fallSpeed`) |
| `fallSpeed` | m/s | all | set on spawn |
| `holdRemaining` | seconds | Hold, Slide, Trill | NoteMotion (drains while on the line) |
| `hitWindow` | seconds | all | NoteMotion (counts down once at the line) |
| `pointValue` | points | all | — (read by MissPlane for Points Lost) |
| `targetKey` | key index (0 = lowest key) | all | set on spawn |
| `otherKeys` | key indices | Chord (other keys), Slide (end key), Trill (alternate key) | set on spawn |
| `keysRemaining` | count | Chord | rig (drops as each key is struck) |
| `slidePosition` | lanes from the start key | Slide | NoteMotion (rises while on the line) |
| `trillNotes` | count | Trill | rig (unplayed trill notes) |

`NoteStats Clone()` makes a deep copy, including `otherKeys`.

Some stats aren't on the note itself. **Spawn Timer** is on [NoteSpawner](note-spawner-rig.md#notespawner), and **Miss Count**, **Points Lost**, **Hold Time Lost**, **Slide Lanes Lost** and **Trill Notes Lost** are on [MissPlane](miss-plane.md).

## NoteType

```csharp
public enum NoteType { Tap, Hold, Chord, Slide, Trill }
```

Note: "Glissando" in the design docs is **Slide** here, to match with ComboJudge syntax.

## Example: reacting to a note ending

```csharp
rig.NoteSpawned += note =>
{
    note.Ended += (n, reason) =>
    {
        if (reason == NoteEnd.Hit) Debug.Log($"Hit {n.Type} on key {n.Stats.targetKey}");
    };
};
```

