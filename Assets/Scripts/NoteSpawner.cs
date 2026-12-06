using System;
using System.Collections.Generic;
using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>One chart note waiting to be spawned.</summary>
    public class SpawnRequest
    {
        /// <summary>Song time (seconds) at which the note's hit edge reaches the hit line.</summary>
        public double hitTime;
        /// <summary>Hold length in seconds (0 for taps).</summary>
        public double holdSeconds;
        public NoteType type;
        public int keyIndex;
        /// <summary>Chord: the other keys. Slide: the end key. Trill: the alternate key.</summary>
        public int[] otherKeys;
        /// <summary>Whatever the chart source uses for this note (e.g. a LoadSong.Note). Optional.</summary>
        public object source;
        /// <summary>Demo only: the rig plays this note itself when it reaches the line.</summary>
        public bool demoAutoPlay;
    }

    /// <summary>
    /// Sits on the hit line above one piano key. Its Spawn Timer stat counts down every frame
    /// (Euler integration). When the timer clears 0 the next queued note is spawned and the
    /// timer resets to the gap until the following note.
    /// </summary>
    public class NoteSpawner : MonoBehaviour
    {
        [Tooltip("Stat: seconds until the next queued note spawns. Read-only at runtime; shown for debugging.")]
        [SerializeField] float spawnTimer = float.PositiveInfinity;

        readonly List<SpawnRequest> queue = new List<SpawnRequest>(); // sorted by hitTime
        NoteSpawnerRig rig;

        public int KeyIndex { get; private set; }
        public float SpawnTimer => spawnTimer;
        public int Pending => queue.Count;

        public void Setup(NoteSpawnerRig owner, int keyIndex)
        {
            rig = owner;
            KeyIndex = keyIndex;
            name = $"NoteSpawner {keyIndex}";
        }

        public void Enqueue(SpawnRequest request)
        {
            int i = queue.Count;
            while (i > 0 && queue[i - 1].hitTime > request.hitTime) i--;
            queue.Insert(i, request);

            // A new front-of-queue note: start the timer from the song clock.
            if (i == 0) spawnTimer = TimeUntilSpawn(request);
        }

        public void Clear()
        {
            queue.Clear();
            spawnTimer = float.PositiveInfinity;
        }

        void Update()
        {
            if (rig == null || queue.Count == 0) return;

            spawnTimer -= Time.deltaTime;

            // Several notes can come due in one frame (e.g. a fast trill on one key).
            while (queue.Count > 0 && spawnTimer <= 0f)
            {
                SpawnRequest due = queue[0];
                queue.RemoveAt(0);

                // How late this spawn is; the rig starts the note lower to make up for it.
                float overshoot = -spawnTimer;
                rig.Spawn(this, due, overshoot);

                // Reset: carry the overshoot into the gap until the next note.
                spawnTimer = queue.Count > 0
                    ? spawnTimer + (float)(queue[0].hitTime - due.hitTime)
                    : float.PositiveInfinity;
            }
        }

        float TimeUntilSpawn(SpawnRequest r)
        {
            return (float)(r.hitTime - rig.LeadTime - rig.SongTime);
        }
    }
}
