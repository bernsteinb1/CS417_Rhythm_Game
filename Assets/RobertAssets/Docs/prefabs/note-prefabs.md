# Note prefabs

[← Back to contents](../README.md)

**Location:** [`Assets/RobertAssets/Prefabs/Notes/`](../../../Assets/RobertAssets/Prefabs/Notes)

Every note that falls toward the hit line is one of these prefabs. These are not manually placed: [NoteSpawnerRig](../scripts/note-spawner-rig.md) instantiates them at runtime and overwrites their [NoteStats](../scripts/note.md#notestats) from the chart.

## Prefabs

| Prefab | `NoteType` | Scripts on the root | Extra children | How it's played |
|---|---|---|---|---|
| `Note_Tap` | Tap | `Note`, `NoteApproachGlow` | — | Press the key as the hit edge reaches the line |
| `Note_Hold` | Hold | `Note`, `NoteApproachGlow`, `HoldNoteBody` | `Hold body` | Press as the head lands, keep holding until the tail passes the line |
| `Note_Chord` | Chord | `Note`, `NoteApproachGlow`, `ChordNoteLayout` | `Head 2`, `Chord bar` | Press both keys together, one per hand |
| `Note_Slide` | Slide | `Note`, `NoteApproachGlow`, `SlideNoteLayout` | `End head`, `Ribbon` | Glide over the keys following the head (glissando) |
| `Note_Trill` | Trill | `Note`, `NoteApproachGlow`, `HoldNoteBody`, `TrillNoteLayout` | `Alternate head`, `Hold body` | Alternate between two keys, following the lit head |
| `Note_Tap_Black` | Tap | *(variant of `Note_Tap`)* | — | Same as Tap, on a black key |
| `Note_Hold_Black` | Hold | *(variant of `Note_Hold`)* | — | Same as Hold, on a black key |
| `Note_Chord_Black` | Chord | *(variant of `Note_Chord`)* | — | Same as Chord, when every key is black |

`NoteMotion` and `NoteHitbox` are added when the rig spawns a note. Prefab can be previewed in the editor without it falling.

## Basic Note Structure

Every note shares this core (the Tap note is just this):

```
Note_Tap                (root, pivot = bottom/leading edge of the head)
├── Flow surface        the note tile; material uses the UVDistortion note shader (_EmissionStrength)
├── Hit edge            thin bar on the leading edge — the part that should be on the line when you hit
├── Edge trail -1       TrailRenderer on the left edge
└── Edge trail 1        TrailRenderer on the right edge
```

- **Pivot:** the root's origin is the **bottom (leading) edge** of the head. `localPosition.y` equals the note's **Height** stat, so Height 0 means the hit edge is exactly on the line.
- **Fall direction:** notes fall along their spawner's **-Y**. Long notes (Hold, Slide, Trill) extend **upward (+Y)** from the pivot.
- **Size:** a head is 0.03 m wide (0.02 m for the `_Black` variants, as a visual affordance for the comparatively thinner black keys on the piano).
- **Tinting:** `Note.SetColor()` tints every renderer in the `visuals` list using a `MaterialPropertyBlock`, so no new materials are created.

## Type details

### Tap
The basic note. Once the head passes the line, it has **Hit Window** seconds to be hit before it keeps falling into the [Miss Plane](../scripts/miss-plane.md).

### Hold
Adds a translucent `Hold body` quad. [HoldNoteBody](../scripts/note-visuals.md#holdnotebody) stretches it to `Hold Remaining × Fall Speed` metres and moves the edge trails to its tail. When the head reaches the line it **stops there**, and the body shrinks into the line as Hold Remaining drains.

### Chord
Two heads (the root's own tile and `Head 2`) joined by a `Chord bar`. [ChordNoteLayout](../scripts/note-visuals.md#chordnotelayout) moves `Head 2` over `otherKeys[0]` and stretches the bar, hit edge and trails across both heads. Chords are limited to two keys because the player has one controller per hand (`NoteSpawnerRig.maxChordKeys`).

### Slide (glissando)
A slanted `Ribbon` from the start head (on the line) to the `End head` above the end key. While the note is on the line, its **Slide Position** stat rises and [SlideNoteLayout](../scripts/note-visuals.md#slidenotelayout) moves the start head and hit edge along the keys toward the end key. The player follows it by hovering over each key; no press is needed.

### Trill
Two heads sharing one `Hold body`, like a wide Hold. [TrillNoteLayout](../scripts/note-visuals.md#trillnotelayout) widens the body to cover both keys and makes the heads take turns glowing brighter. The bright head is the key to play next.

### Black-key variants
`Note_Tap_Black`, `Note_Hold_Black` and `Note_Chord_Black` are **prefab variants**. They only override:
- head, hit edge and hold body widths (0.02 m instead of 0.03 m), with the trails moved in to match,
- the darker materials in [`Assets/RobertAssets/Materials/`](../../../Assets/RobertAssets/Materials) (`NoteMaterial_*_Dark`),
- darker trail colour gradients,
- `headWidth` on `ChordNoteLayout` (Chord only).

The rig uses a black variant when the note's key is black. For a Chord, it uses the black variant only if **every** key in the chord is black (see [`NoteSpawnerRig.IsBlackKey`](../scripts/note-spawner-rig.md#public-api)). Slide and Trill don't have black variants.

## Default stats on the prefabs

These are only defaults. The rig replaces Fall Speed, Height, Hit Window, Target Key, Hold Remaining and Other Keys on every spawn (see [`NoteSpawnerRig.Spawn`](../scripts/note-spawner-rig.md#spawning-a-note)). **Point Value** (100) is the main default that carries through.

## Adding a note type

1. Add the value to [`NoteType`](../scripts/note.md#notetype).
2. Duplicate the closest prefab, set the `Note` component's **Type**, and add or adjust a layout script.
3. If the type lasts a duration, add it to `NoteMotion.HasDuration` ([NoteMotion](../scripts/note-motion.md)).
4. Give it a branch in `MissPlane.Catch` ([MissPlane](../scripts/miss-plane.md#collision-scripts)).
5. Add a prefab slot and a case in `NoteSpawnerRig.PrefabFor`, and decide how chart notes become this type (see [NoteGroups](../scripts/note-groups.md)).
