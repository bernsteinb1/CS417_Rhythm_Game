# NoteSpawnerRig and NoteSpawner

[← Back to contents](../README.md)

**Files:** [`Assets/Scripts/NoteSpawnerRig.cs`](../../../Assets/Scripts/NoteSpawnerRig.cs), [`Assets/Scripts/NoteSpawner.cs`](../../../Assets/Scripts/NoteSpawner.cs)
**Namespace:** `PianoMasters.Notes`
**Lives on:** the `NoteSpawner` prefab inside [Piano Assembly](../prefabs/piano-assembly.md)

The rig connects the chart to the notes. It:
1. builds one **NoteSpawner** per piano key on the hit line,
2. reads upcoming chart notes from Bryce's `Level` and queues them on the right spawner,
3. instantiates the right [note prefab](../prefabs/note-prefabs.md) when a spawner's timer runs out,
4. mirrors the judge's hit and miss calls onto the live notes,
5. sets up and positions the [Miss Plane](miss-plane.md).

## NoteSpawnerRig

### Inspector

**Scene** (each is found automatically if left empty)

| Field | Description |
|---|---|
| Level | Chart source and song clock. If there isn't one, the rig runs [demo mode](#demo-mode) |
| Piano | Gives the lane count (`Piano.keys.Length`) |
| Keyboard | `KeyboardRegions` on PianoBase; gives each key's position |
| Hit Line | Notes land on this. Defaults to the scene's `HitLineCountdown`, otherwise this object |

**Prefabs**

| Field | Fallback if empty |
|---|---|
| Tap Prefab | required |
| Hold Prefab | Tap |
| Tap Black Prefab | Tap |
| Hold Black Prefab | Hold |
| Chord Prefab | Tap |
| Chord Black Prefab | Chord (used only if every key is black) |
| Max Chord Keys (2) | extra chord keys are dropped |
| Slide Prefab | Hold |
| Trill Prefab | Hold |
| Hit Effect / Miss Effect | `ParticleSystem` played where a note ends (optional) |

**Miss Plane**

| Field | Default | Description |
|---|---|---|
| Miss Plane | auto | Found in the scene, or created |
| Fit Miss Plane | on | Moves and sizes the plane to sit under the lanes |
| Miss Plane Margin | 0.03 m | Extra width on each side |
| Misses Cost Health | off | Notes caught by the plane call `Level.MissNote()` |

**Timing**

| Field | Default | Description |
|---|---|---|
| Spawn Height | 0.6 m | Height above the line where notes appear |
| Fall Speed | 0.4 m/s | |
| Hit Window | 0.15 s | With a Level, the judge's Bad window is used if it's larger |
| Min Hold Seconds | 0.5 s | Chart notes at least this long become Holds |
| Queue Ahead | 1 s | How early notes are queued on their spawner |

**Without a Piano:** `Fallback Lanes` (13) evenly spaced `Fallback Lane Spacing` (0.035 m) apart.

**Demo:** see [demo mode](#demo-mode).

### Public API

| Member | Description |
|---|---|
| `event Action<Note> NoteSpawned` | Raised for every spawned note |
| `float LeadTime` | `spawnHeight / fallSpeed`: seconds from spawn to the line |
| `double SongTime` | `Level.SongTime`, or the demo clock |
| `IReadOnlyList<NoteSpawner> Spawners` | One per key, indexed by key |
| `MissPlane MissPlane` | |
| `void RegisterGroups(IEnumerable<NoteGroup>)` | Show groups of chart notes as single Chord, Slide or Trill notes. **Call it in the same frame the notes are added to the Level**, before they're queued. Groups registered too late are shown as separate notes, with a warning |
| `bool IsBlackKey(int key)` | From `KeyboardRegions` if available, otherwise assuming key 0 is a C |
| `void Spawn(NoteSpawner, SpawnRequest, float lateBy)` | Called by a spawner when its timer runs out |

### Lanes
At `Start`, the rig creates a `Note Lanes` object that copies the hit line's position and rotation (not its scale, so notes keep their prefab size). It adds one `NoteSpawner` child per key at the key's X position projected onto the line. Notes fall along the lanes' −Y.

Key index *i* is semitone *i* from the lowest key, the same index as `Piano.keys` and the chart's `audioIdx`.

### Feeding notes (with a Level)
Each frame (once the Level has been active for a frame, so its `Start` has set the clock):
- `Level.GetUpcomingNotes(LeadTime + queueAhead)` gives chart notes. Each one is queued once.
- If a note belongs to a registered [group](note-groups.md), only the **leader** queues one Chord, Slide or Trill request and the other members spawn nothing. Otherwise the note becomes a **Tap** or **Hold** depending on `minHoldSeconds`.

### Spawning a note
`Spawn()` picks the prefab (`PrefabFor` plus a black-key swap), then:
1. clones the prefab's stats and sets `fallSpeed`, `hitWindow`, `targetKey`, `holdRemaining` (duration types only) and `otherKeys`,
2. sets `height = spawnHeight − lateBy × fallSpeed`, so a late spawn starts lower and still lands on time,
3. cuts chord keys down to `maxChordKeys`, and sets `trillNotes` from the group size,
4. instantiates the note under the spawner and calls `Note.Initialize`, then adds `NoteMotion` and `NoteHitbox` if they're missing,
5. for Slide and Trill, calls `Note.SetMembers` with the group's keys and offsets,
6. subscribes to `Note.Ended` for hit and miss particles, and raises `NoteSpawned`.

### Mirroring hits and misses
ComboJudge marks chart notes `hit` or `missed`, and the rig copies that onto the live notes:

| Note | Chart says hit | Chart says missed |
|---|---|---|
| Tap | `End(Hit)` | `Drop()`, then it falls into the Miss Plane |
| Hold | `Engage()`, then it latches and drains | `Drop()` |
| Chord | `keysRemaining` drops per key; `End(Hit)` when all keys are struck | any key missed → `Drop()` |
| Slide / Trill | leader hit → `Engage()`; Trill's `trillNotes` tracks unplayed members | leader missed → `Drop()` |

### Demo mode
If there's no Level and **Demo When No Level** is on, the rig plays a looping up-and-down scale:

| Field | Default | Description |
|---|---|---|
| Demo Interval | 0.5 s | Gap between notes |
| Demo Hold Every | 4 | Every Nth note is a Hold |
| Demo Keys | 0 (all) | How many keys the scale covers, from the lowest |
| Demo Hit Rate | 0.75 | Share of notes auto-played; the rest fall into the Miss Plane |

## NoteSpawner

One per key, created by the rig. You don't add these yourself.

It holds a time-sorted queue of `SpawnRequest`s and a **Spawn Timer** stat. Each frame the timer counts down. When it passes 0, the front request is spawned, and the timer **resets** to the gap until the next note plus any overshoot, so timing doesn't drift. Several notes can come due in one frame, such as a fast trill on one key.

| Member | Description |
|---|---|
| `int KeyIndex` | The key this spawner sits above |
| `float SpawnTimer` | Seconds until the next spawn (∞ if the queue is empty). Shown in the Inspector for debugging |
| `int Pending` | Requests queued |
| `void Enqueue(SpawnRequest)` | Inserts the request in time order; restarts the timer if it's now first |
| `void Clear()` | Empties the queue |

### SpawnRequest

| Field | Description |
|---|---|
| `double hitTime` | Song time when the hit edge should reach the line |
| `double holdSeconds` | Length (0 for taps) |
| `NoteType type`, `int keyIndex`, `int[] otherKeys` | What to spawn and where |
| `object source` | The `LoadSong.Note` or `NoteGroup` it came from |
| `bool demoAutoPlay` | Demo only: the rig plays it itself |
