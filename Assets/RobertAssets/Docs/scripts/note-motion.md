# NoteMotion

[← Back to contents](../README.md)

**File:** [`Assets/Scripts/NoteMotion.cs`](../../../Assets/Scripts/NoteMotion.cs)
**Namespace:** `PianoMasters.Notes`
**Requires:** [`Note`](note.md)
**Added by:** [NoteSpawnerRig](note-spawner-rig.md) at spawn time. It isn't saved on the prefabs.

Moves a spawned note and updates its passive stats each frame using Euler integration. Each frame it sets `transform.localPosition.y = Stats.height`, so the note sits Height metres above its spawner, which is on the hit line.

## Behaviour by type

### Tap and Chord (single press)
1. **Height** drops by **Fall Speed** each frame.
2. Once Height ≤ 0, **Hit Window** counts down while the note keeps falling past the line.
3. When the window closes, the [Miss Plane](miss-plane.md) catches it as it falls. With no active Miss Plane, or once it's `maxFallBelowLine` below the line, the note ends as `Missed`.

### Hold, Slide and Trill (duration)
1. Height drops until the head reaches the line. Leftover time from that frame is spent draining.
2. The head **stays on the line**. **Hold Remaining** drains, so the body shrinks into the line.
3. **Not engaged:** Hit Window counts down too. When it runs out the note is **dropped**: it lets go of the line and falls, body and all, into the Miss Plane.
4. **Engaged:** the note ends as `Completed` when Hold Remaining reaches 0.

### Slide position
While a Slide's head is on the line, **Slide Position** (lanes travelled toward the end key) rises:
- **With chart members** (`Note.MemberKeys`): the speed between two member keys is set so the head reaches the next key just as that note is due.
- **Without members:** a constant speed that covers the full span (`SlideSpan`) by the time Hold Remaining runs out.

[SlideNoteLayout](note-visuals.md#slidenotelayout) moves the head to match.

## Inspector

| Field | Default | Description |
|---|---|---|
| Max Fall Below Line | 1 m | Fallback: a missed note this far below the line is destroyed even if no Miss Plane caught it |

## Public API

| Member | Description |
|---|---|
| `float TimeOnLine` | Duration notes: seconds since the head reached the line (−1 before that) |
| `bool Dropped` | A duration note that wasn't started in time and is falling through the line |
| `void Drop()` | Gives up on an unengaged note so it falls into the Miss Plane. The rig calls this when the judge marks the note missed |
| `static bool HasDuration(NoteType)` | True for Hold, Slide and Trill |
| `static float SlideSpan(NoteStats)` | Lanes from start key to end key (4 if there's no end key) |

## Notes
- Hits are applied from outside the script through `Note.Engage()` and `Note.End(NoteEnd.Hit)`. NoteMotion only handles time passing.
- Stats are changed in place, so `Note.Stats` always holds the current values. The visual scripts read them in `LateUpdate`.
