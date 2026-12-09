using System;
using System.Collections.Generic;
using BrianRhythm;
using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Builds one NoteSpawner per piano key on the hit line and feeds them chart notes.
    ///
    /// Chart source: Bryce's Level (GetUpcomingNotes + SongTime). If the scene has no Level,
    /// a looping demo pattern is played instead so the notes can be tested on their own.
    /// Chart notes are Taps or Holds unless RegisterGroups() has grouped them into a Chord, Slide
    /// or Trill (see NoteGroups); a group spawns one note and follows its members' hits and misses.
    ///
    /// Lanes: each spawner sits on the hit line, directly above its key (the key's top centre,
    /// from KeyboardRegions, projected onto the hit line's local X axis). Notes fall along the
    /// hit line's -Y axis. Without KeyboardRegions, evenly spaced fallback lanes are used.
    ///
    /// Miss Plane: placed under the lanes where a falling note's Hit Window runs out
    /// (Hit Window x Fall Speed below the line) and as wide as the lanes, so missed notes fall into it.
    /// </summary>
    public class NoteSpawnerRig : MonoBehaviour
    {
        [Header("Scene (found automatically if left empty)")]
        [SerializeField] Level level;
        [SerializeField] Piano piano;
        [Tooltip("Key geometry (Brian's KeyboardRegions on PianoBase). Piano.keys are sound objects that all sit at the Piano's origin, so lanes are placed from this instead.")]
        [SerializeField] KeyboardRegions keyboard;
        [Tooltip("Notes land on this line. Defaults to the HitLine in the scene, or this object.")]
        [SerializeField] Transform hitLine;

        [Header("Prefabs")]
        [SerializeField] Note tapPrefab;
        [SerializeField] Note holdPrefab;
        [Tooltip("Optional. Tap notes on black keys (narrower, darker); falls back to the Tap prefab.")]
        [SerializeField] Note tapBlackPrefab;
        [Tooltip("Optional. Hold notes on black keys; falls back to the Hold prefab.")]
        [SerializeField] Note holdBlackPrefab;
        [Tooltip("Optional. Used for Chord requests; falls back to Tap.")]
        [SerializeField] Note chordPrefab;
        [Tooltip("Optional. Chords whose keys are all black keys (narrower, darker); falls back to the Chord prefab.")]
        [SerializeField] Note chordBlackPrefab;
        [Tooltip("Most keys in one chord (one per controller). Extra chart keys are dropped.")]
        [SerializeField, Min(1)] int maxChordKeys = 2;
        [Tooltip("Optional. Used for Slide (glissando) requests; falls back to Hold.")]
        [SerializeField] Note slidePrefab;
        [Tooltip("Optional. Used for Trill requests; falls back to Hold.")]
        [SerializeField] Note trillPrefab;
        [SerializeField] ParticleSystem hitEffect;
        [SerializeField] ParticleSystem missEffect;

        [Header("Miss Plane")]
        [Tooltip("Catches missed notes. Found in the scene, or created if left empty.")]
        [SerializeField] MissPlane missPlane;
        [Tooltip("Move and size the Miss Plane to sit under the lanes where the Hit Window runs out.")]
        [SerializeField] bool fitMissPlane = true;
        [Tooltip("Extra width past the outer lanes on each side, in metres.")]
        [SerializeField, Min(0f)] float missPlaneMargin = 0.03f;
        [Tooltip("Chart notes caught by the Miss Plane call Level.MissNote() (costs health). Leave off until hits reach Level.HitNote, or every note counts as a miss.")]
        [SerializeField] bool missesCostHealth = false;
        [Tooltip("A Hold released too early (a Missed Release) lets go of the line and falls into the Miss Plane.")]
        [SerializeField] bool dropOnEarlyRelease = true;

        [Header("Path")]
        [Tooltip("Waterfall path the notes follow (Path Following). Uses the one on this GameObject, adding one with default settings if there is none. Disable it for a straight drop.")]
        [SerializeField] NotePath path;

        [Header("Timing")]
        [Tooltip("Metres above the hit line where notes appear, when there is no active Note Path (with one, notes spawn at the start of the path).")]
        [SerializeField, Min(0.05f)] float spawnHeight = 0.6f;
        [Tooltip("Metres per second.")]
        [SerializeField, Min(0.01f)] float fallSpeed = 0.4f;
        [Tooltip("Seconds a note can still be hit after reaching the line.")]
        [SerializeField, Min(0f)] float hitWindow = 0.15f;
        [Tooltip("Chart notes at least this long (seconds) become Hold notes; shorter ones are Taps.")]
        [SerializeField, Min(0f)] float minHoldSeconds = 0.5f;
        [Tooltip("Notes are queued on their spawner this many seconds before they need to spawn.")]
        [SerializeField, Min(0.1f)] float queueAhead = 1f;

        [Header("Without a Piano")]
        [SerializeField, Min(1)] int fallbackLanes = 13;
        [SerializeField, Min(0.001f)] float fallbackLaneSpacing = 0.035f;

        [Header("Demo (only when there is no Level)")]
        [SerializeField] bool demoWhenNoLevel = true;
        [Tooltip("Seconds between demo notes.")]
        [SerializeField, Min(0.05f)] float demoInterval = 0.5f;
        [Tooltip("Every Nth demo note is a hold.")]
        [SerializeField, Min(1)] int demoHoldEvery = 4;
        [Tooltip("How many keys (from the lowest) the demo scale runs over. 0 = every key.")]
        [SerializeField, Min(0)] int demoKeys = 0;
        [Tooltip("Share of demo notes played automatically (taps hit, holds started on the line). The rest fall into the Miss Plane.")]
        [SerializeField, Range(0f, 1f)] float demoHitRate = 0.75f;

        /// <summary>Raised whenever a note is spawned.</summary>
        public event Action<Note> NoteSpawned;

        float Speed => fallSpeed * JudgeSettings.Current.noteSpeed;
        public float LeadTime => SpawnDistance / Speed;

        /// <summary>The active Note Path, or null when notes fall straight down.</summary>
        public NotePath Path => path != null && path.isActiveAndEnabled ? path : null;

        /// <summary>Metres a note travels from where it spawns to the hit line.</summary>
        public float SpawnDistance => Path != null ? Path.Length : spawnHeight;
        public double SongTime => level != null ? level.SongTime : Time.timeAsDouble - demoStart;
        public IReadOnlyList<NoteSpawner> Spawners => spawners;
        public LoadSong.Note SourceOf(Note note) => live.TryGetValue(note, out LoadSong.Note src) ? src : null;
        public MissPlane MissPlane => missPlane;

        readonly List<NoteSpawner> spawners = new List<NoteSpawner>();
        readonly HashSet<LoadSong.Note> queued = new HashSet<LoadSong.Note>();
        readonly Dictionary<Note, LoadSong.Note> live = new Dictionary<Note, LoadSong.Note>();
        readonly Dictionary<LoadSong.Note, NoteGroup> groupOf = new Dictionary<LoadSong.Note, NoteGroup>();
        readonly Dictionary<Note, NoteGroup> liveGroups = new Dictionary<Note, NoteGroup>();
        readonly List<Note> toEnd = new List<Note>();
        readonly HashSet<Note> demoAutoPlay = new HashSet<Note>();
        readonly List<Note> toMiss = new List<Note>();
        Transform lanes;
        double demoStart;
        int demoCount;
        bool warnedKeyRange;
        int levelActiveFrame = -1;

        void Start()
        {
            // Include inactive: the Level may be switched on later (e.g. by DelayedActivate).
            if (level == null) level = FindAnyObjectByType<Level>(FindObjectsInactive.Include);
            if (piano == null) piano = FindAnyObjectByType<Piano>();
            if (keyboard == null) keyboard = FindAnyObjectByType<KeyboardRegions>();
            if (hitLine == null)
            {
                var line = FindAnyObjectByType<HitLineCountdown>();
                hitLine = line != null ? line.transform : transform;
            }

            if (path == null) path = GetComponent<NotePath>();
            if (path == null) path = gameObject.AddComponent<NotePath>();

            BuildLanes();
            SetUpMissPlane();
            missPlane.NoteCaught += OnNoteCaught;
            demoStart = Time.timeAsDouble + 1.0; // same 1 s lead-in Level uses
        }

        void BuildLanes()
        {
            // Copy the hit line's pose (not its scale) so notes keep their prefab size.
            lanes = new GameObject("Note Lanes").transform;
            lanes.SetParent(transform, false);
            lanes.SetPositionAndRotation(hitLine.position, hitLine.rotation);

            int count;
            if (keyboard != null && keyboard.keys.Count > 0) count = keyboard.keys.Count;
            else if (piano != null && piano.keys != null && piano.keys.Length > 0) count = piano.keys.Length;
            else count = fallbackLanes;

            for (int i = 0; i < count; i++)
            {
                float x;
                if (TryKeyPosition(i, out Vector3 world))
                    x = lanes.InverseTransformPoint(world).x;
                else
                    x = (i - (count - 1) * 0.5f) * fallbackLaneSpacing;

                var spawner = new GameObject().AddComponent<NoteSpawner>();
                spawner.transform.SetParent(lanes, false);
                spawner.transform.localPosition = new Vector3(x, 0f, 0f);
                spawner.Setup(this, i);
                spawners.Add(spawner);
            }
        }

        void SetUpMissPlane()
        {
            if (missPlane == null) missPlane = FindAnyObjectByType<MissPlane>();
            if (missPlane == null)
            {
                missPlane = new GameObject("Miss Plane").AddComponent<MissPlane>();
                fitMissPlane = true;
            }
            if (!fitMissPlane || spawners.Count == 0) return;

            float minX = float.MaxValue, maxX = float.MinValue;
            foreach (NoteSpawner s in spawners)
            {
                float x = s.transform.localPosition.x;
                minX = Mathf.Min(minX, x);
                maxX = Mathf.Max(maxX, x);
            }

            // In lane space: centred under the lanes, at the depth a note reaches when its Hit Window closes.
            // With a Level, that's the judge's Bad window, so a note can't be caught while it can still be hit.
            float window = level != null ? Mathf.Max(hitWindow, JudgeSettings.Current.badWindow) : hitWindow;
            Transform t = missPlane.transform;
            t.SetParent(lanes, false);
            t.localPosition = new Vector3((minX + maxX) * 0.5f, -window * Speed, 0f);
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            missPlane.Fit(maxX - minX + 2f * missPlaneMargin);
        }

        void OnDestroy()
        {
            if (missPlane != null) missPlane.NoteCaught -= OnNoteCaught;
        }

        void OnNoteCaught(MissPlane plane, Note note)
        {
            if (missesCostHealth && level != null && (live.ContainsKey(note) || liveGroups.ContainsKey(note)))
                level.MissNote();
        }

        /// <summary>
        /// Shows each group's chart notes as one Chord, Slide or Trill note. Call in the same frame
        /// the notes are added to the Level (e.g. right after Level.AppendChart), before they are queued.
        /// </summary>
        public void RegisterGroups(IEnumerable<NoteGroup> groups)
        {
            foreach (NoteGroup g in groups)
            {
                if (g == null || g.members.Count < 2) continue;
                if (g.members.Exists(m => queued.Contains(m) || groupOf.ContainsKey(m)))
                {
                    Debug.LogWarning($"NoteSpawnerRig: a {g.type} group was registered after its notes were queued; showing them separately.", this);
                    continue;
                }
                foreach (LoadSong.Note m in g.members) groupOf[m] = g;
            }
        }

        // Lane i = semitone i from the lowest key, the same index as Piano.keys and the chart's audioIdx.
        bool TryKeyPosition(int index, out Vector3 world)
        {
            KeyRegion region = keyboard != null ? keyboard.Note(index) : null;
            if (region != null)
            {
                world = keyboard.ToWorld(new Vector3(region.center, region.top, (region.front + region.back) * 0.5f));
                return true;
            }

            world = default;
            return false;
        }

        void Update()
        {
            if (level != null)
            {
                if (!LevelRunning()) return;
                FeedFromLevel();
                ApplyLevelHits();
            }
            else if (demoWhenNoLevel)
            {
                FeedDemo();
                ApplyDemoHits();
            }
        }

        // Waits while the Level is switched off, plus one frame after it turns on so its Start()
        // (which sets the song's start time) has run before SongTime is read.
        bool LevelRunning()
        {
            if (!level.isActiveAndEnabled)
            {
                levelActiveFrame = -1;
                return false;
            }
            if (levelActiveFrame < 0) levelActiveFrame = Time.frameCount;
            return Time.frameCount > levelActiveFrame;
        }

        void FeedFromLevel()
        {
            foreach (LoadSong.Note n in level.GetUpcomingNotes(LeadTime + queueAhead))
            {
                if (!queued.Add(n)) continue;

                // Grouped notes: the leader spawns the group's note, the rest spawn nothing.
                if (groupOf.TryGetValue(n, out NoteGroup group))
                {
                    if (n == group.Leader) EnqueueGroup(group);
                    continue;
                }

                if (n.audioIdx < 0 || n.audioIdx >= spawners.Count)
                {
                    if (!warnedKeyRange)
                        Debug.LogWarning($"NoteSpawnerRig: chart key {n.audioIdx} has no spawner ({spawners.Count} lanes).", this);
                    warnedKeyRange = true;
                    continue;
                }

                spawners[n.audioIdx].Enqueue(new SpawnRequest
                {
                    hitTime = n.startTime,
                    holdSeconds = n.holdTime,
                    type = n.kind == "hold" ? NoteType.Hold : n.kind == "tap" || n.kind == "slide" ? NoteType.Tap
                        : n.holdTime >= minHoldSeconds ? NoteType.Hold : NoteType.Tap,
                    keyIndex = n.audioIdx,
                    source = n,
                });
            }
        }

        void EnqueueGroup(NoteGroup g)
        {
            int key = g.Leader.audioIdx;
            int[] others = g.OtherKeys();
            if (key < 0 || key >= spawners.Count || Array.Exists(others, k => k < 0 || k >= spawners.Count))
            {
                if (!warnedKeyRange)
                    Debug.LogWarning($"NoteSpawnerRig: a {g.type} group uses a key with no spawner ({spawners.Count} lanes).", this);
                warnedKeyRange = true;
                return;
            }

            spawners[key].Enqueue(new SpawnRequest
            {
                hitTime = g.StartTime,
                holdSeconds = g.Duration(),
                type = g.type,
                keyIndex = key,
                otherKeys = others,
                source = g,
            });
        }

        // Up-and-down scale over the first demoKeys lanes (all by default); every Nth note is a hold.
        void FeedDemo()
        {
            int lanesUsed = demoKeys > 0 ? Mathf.Min(demoKeys, spawners.Count) : spawners.Count;
            if (lanesUsed == 0) return;

            double horizon = SongTime + LeadTime + queueAhead;
            while (demoCount * demoInterval <= horizon)
            {
                int cycle = Mathf.Max(1, lanesUsed * 2 - 2);
                int step = demoCount % cycle;
                int key = step < lanesUsed ? step : cycle - step;
                bool hold = demoCount % demoHoldEvery == demoHoldEvery - 1;

                spawners[key].Enqueue(new SpawnRequest
                {
                    hitTime = demoCount * demoInterval,
                    holdSeconds = hold ? demoInterval * 2 : 0,
                    type = hold ? NoteType.Hold : NoteType.Tap,
                    keyIndex = key,
                    demoAutoPlay = UnityEngine.Random.value < demoHitRate,
                });
                demoCount++;
            }
        }

        // Level marks a note hit=true when it is hit and missed=true when it is missed.
        void ApplyLevelHits()
        {
            double now = SongTime;
            foreach (var pair in live)
            {
                LoadSong.Note src = pair.Value;
                if (src.missed)
                {
                    // Let missed notes fall into the Miss Plane instead of vanishing where they are
                    // (holds would otherwise die sitting on the hit line).
                    if (MissPlane.AnyActive) pair.Key.GetComponent<NoteMotion>()?.Drop();
                    else toMiss.Add(pair.Key);
                }
                else if (src.hit)
                {
                    // Taps end on the hit; Hold / Slide / Trill latch onto the line and drain.
                    if (!NoteMotion.HasDuration(pair.Key.Type)) toEnd.Add(pair.Key);
                    else if (!src.released) pair.Key.Engage();
                    else if (dropOnEarlyRelease && MissPlane.AnyActive && ReleasedTooEarly(src, now))
                        pair.Key.GetComponent<NoteMotion>()?.LetGo();
                }
            }
            foreach (var pair in liveGroups) ApplyGroupHits(pair.Key, pair.Value, now);
            foreach (Note n in toEnd) n.End(NoteEnd.Hit);
            foreach (Note n in toMiss) n.End(NoteEnd.Missed);
            toEnd.Clear();
            toMiss.Clear();
        }

        // Same test as ComboJudge's Missed Release. The judge reports a release Hold Grace after the
        // hand left the key, so add that back to estimate when it actually let go.
        static bool ReleasedTooEarly(LoadSong.Note src, double now)
        {
            JudgeSettings j = JudgeSettings.Current;
            double early = src.startTime + src.holdTime - now + j.holdGrace - j.holdReleaseWindow;
            return early > j.badWindow;
        }

        // Chord: Keys Remaining counts the unstruck keys; all struck = hit, any key missed = the chord falls.
        // Slide / Trill: the first note starts it (it latches onto the line and drains); missing the
        // first note drops it. Trill Notes counts the trill notes not yet played.
        void ApplyGroupHits(Note note, NoteGroup g, double now)
        {
            if (!note.IsAlive) return;
            NoteStats s = note.Stats;
            int unplayed = g.members.FindAll(m => !m.hit).Count;

            if (g.type == NoteType.Chord)
            {
                s.keysRemaining = Mathf.Min(unplayed, s.keysRemaining);
                if (unplayed == 0) toEnd.Add(note);
                else if (g.members.Exists(m => m.missed)) MissGroup(note);
                return;
            }

            if (note.Type == NoteType.Trill) s.trillNotes = unplayed;

            if (note.Engaged) return;
            if (g.Leader.missed) MissGroup(note);
            else if (g.Leader.hit && now <= g.EndTime)
            {
                if (NoteMotion.HasDuration(note.Type)) note.Engage();
                else toEnd.Add(note);
            }
        }

        void MissGroup(Note note)
        {
            if (MissPlane.AnyActive) note.GetComponent<NoteMotion>()?.Drop();
            else toMiss.Add(note);
        }

        // Demo stand-in for a player: plays the chosen notes the moment they reach the line.
        void ApplyDemoHits()
        {
            foreach (Note n in demoAutoPlay)
            {
                if (!n.IsAlive || n.Stats.height > 0f) continue;
                if (NoteMotion.HasDuration(n.Type)) n.Engage();
                else toEnd.Add(n);
            }
            foreach (Note n in toEnd) n.End(NoteEnd.Hit);
            toEnd.Clear();
        }

        /// <summary>Called by a NoteSpawner when its Spawn Timer clears.</summary>
        public void Spawn(NoteSpawner spawner, SpawnRequest request, float lateBy)
        {
            Note prefab = PrefabFor(request.type);
            if (IsBlackKey(request.keyIndex))
            {
                if (prefab == tapPrefab && tapBlackPrefab != null) prefab = tapBlackPrefab;
                else if (prefab == holdPrefab && holdBlackPrefab != null) prefab = holdBlackPrefab;
                else if (prefab == chordPrefab && chordBlackPrefab != null && AllBlack(request.otherKeys)) prefab = chordBlackPrefab;
            }
            if (prefab == null)
            {
                Debug.LogWarning("NoteSpawnerRig: no prefab assigned for " + request.type, this);
                return;
            }

            NoteStats stats = prefab.Stats.Clone();
            stats.fallSpeed = Speed;
            stats.height = SpawnDistance - lateBy * Speed;
            stats.hitWindow = level != null ? Mathf.Max(hitWindow, JudgeSettings.Current.badWindow) : hitWindow;
            stats.targetKey = request.keyIndex;
            stats.holdRemaining = NoteMotion.HasDuration(prefab.Type) ? (float)request.holdSeconds : 0f;
            if (request.otherKeys != null) stats.otherKeys = (int[])request.otherKeys.Clone();
            if (prefab.Type == NoteType.Chord && stats.otherKeys.Length > maxChordKeys - 1)
                Array.Resize(ref stats.otherKeys, maxChordKeys - 1); // Initialize() sets Keys Remaining from this
            if (prefab.Type == NoteType.Trill && request.source is NoteGroup trill)
                stats.trillNotes = trill.members.Count;

            Note note = Instantiate(prefab, spawner.transform);
            note.transform.localPosition = new Vector3(0f, stats.height, 0f);
            note.transform.localRotation = Quaternion.identity;
            if (Path != null) Path.Place(note.transform, stats.height);
            note.Initialize(stats);
            if (note.GetComponent<NoteMotion>() == null) note.gameObject.AddComponent<NoteMotion>();
            if (note.GetComponent<NoteHitbox>() == null) note.gameObject.AddComponent<NoteHitbox>();
            if (note.GetComponent<NoteFlagCue>() == null) note.gameObject.AddComponent<NoteFlagCue>();

            if (request.source is NoteGroup members && (prefab.Type == NoteType.Slide || prefab.Type == NoteType.Trill))
                note.SetMembers(members.MemberKeys(), members.MemberOffsets());

            if (request.source is LoadSong.Note src)
                live[note] = src;
            else if (request.source is NoteGroup group)
                liveGroups[note] = group;
            if (request.demoAutoPlay)
                demoAutoPlay.Add(note);
            note.Ended += OnNoteEnded;

            NoteSpawned?.Invoke(note);
        }

        bool AllBlack(int[] keys)
        {
            if (keys == null) return true;
            foreach (int k in keys) if (!IsBlackKey(k)) return false;
            return true;
        }

        static readonly bool[] BlackInOctave = { false, true, false, true, false, false, true, false, true, false, true, false };

        /// <summary>True if the key is a black key: from KeyboardRegions when available, else assuming key 0 is a C.</summary>
        public bool IsBlackKey(int key)
        {
            KeyRegion region = keyboard != null ? keyboard.Note(key) : null;
            if (region != null) return region.black;
            return key >= 0 && BlackInOctave[key % 12];
        }

        Note PrefabFor(NoteType type)
        {
            switch (type)
            {
                case NoteType.Hold: return holdPrefab != null ? holdPrefab : tapPrefab;
                case NoteType.Chord: return chordPrefab != null ? chordPrefab : tapPrefab;
                case NoteType.Slide: return slidePrefab != null ? slidePrefab : PrefabFor(NoteType.Hold);
                case NoteType.Trill: return trillPrefab != null ? trillPrefab : PrefabFor(NoteType.Hold);
                default: return tapPrefab;
            }
        }

        void OnNoteEnded(Note note, NoteEnd reason)
        {
            live.Remove(note);
            liveGroups.Remove(note); // groupOf keeps the members, so late ones of a dropped group never spawn alone
            demoAutoPlay.Remove(note);

            ParticleSystem effect = reason switch
            {
                NoteEnd.Hit => hitEffect,
                NoteEnd.Completed when note.Type == NoteType.Hold => hitEffect,
                NoteEnd.Missed => missEffect,
                _ => null
            };
            if (effect == null) return;

            Instantiate(effect, note.transform.position, effect.transform.rotation).Play();
        }
    }
}
