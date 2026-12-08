using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Passive stat changes for a spawned note (Euler integration, once per frame):
    /// - Height drops by Fall Speed. The note sits at localPosition.y = Height on its spawner,
    ///   which is on the hit line, so Height 0 means the hit edge is on the line.
    /// - Tap (and other single-press notes): once Height reaches 0 the Hit Window counts down
    ///   while the note keeps falling past the line. A missed note falls into the Miss Plane,
    ///   which destroys it (see MissPlane).
    /// - Hold, Slide and Trill: the head stops on the line and Hold Remaining (the note's duration)
    ///   drains, so the body shrinks into the line. If the note isn't engaged (started) before its
    ///   Hit Window runs out, it drops through the line, body and all, into the Miss Plane.
    ///   An engaged note is complete and destroyed when Hold Remaining reaches 0.
    /// - Slide: while its head is on the line, Slide Position (lanes travelled toward the end key)
    ///   rises at a constant rate, so the head reaches the end key just as Hold Remaining runs out.
    ///   SlideNoteLayout moves the head to match.
    /// Without an active Miss Plane, missed notes are destroyed when their Hit Window runs out.
    /// Hits are applied from outside with Note.End(NoteEnd.Hit) or Note.Engage().
    /// Path Following: Height is the distance left along the rig's NotePath (the waterfall), so the
    /// note is placed and turned by the path; without one it is simply localPosition.y.
    /// </summary>
    [RequireComponent(typeof(Note))]
    public class NoteMotion : MonoBehaviour
    {
        [Tooltip("Safety net: a missed note this far below the line (metres) is destroyed even if no Miss Plane caught it.")]
        [SerializeField, Min(0.05f)] float maxFallBelowLine = 1f;

        Note note;
        NotePath path;
        float slideRate = -1f; // lanes per second; set when a Slide's head reaches the line

        /// <summary>Duration notes: seconds since the head reached the line (-1 before).</summary>
        public float TimeOnLine { get; private set; } = -1f;

        /// <summary>A duration note that wasn't started in time and is falling through the line.</summary>
        public bool Dropped { get; private set; }

        void Awake()
        {
            note = GetComponent<Note>();
            var rig = GetComponentInParent<NoteSpawnerRig>();
            path = rig != null ? rig.Path : null;
        }

        void Update()
        {
            if (!note.IsAlive) return;

            NoteStats s = note.Stats;
            float dt = Time.deltaTime;

            if (HasDuration(note.Type) && !Dropped)
                StepHold(s, dt);
            else
                StepFalling(s, dt);

            if (path != null)
            {
                path.Place(transform, s.height);
                return;
            }
            Vector3 p = transform.localPosition;
            transform.localPosition = new Vector3(p.x, s.height, p.z);
        }

        /// <summary>
        /// Gives up on the note: a Hold / Slide / Trill lets go of the line and falls into the Miss
        /// Plane. Taps already fall on their own. Used when the judge calls the note missed.
        /// </summary>
        public void Drop()
        {
            if (!note.IsAlive || note.Engaged || Dropped) return;
            note.Stats.hitWindow = 0f;
            SetDropped();
        }

        /// <summary>
        /// An engaged Hold the player let go of too early: it leaves the line and falls into the
        /// Miss Plane with the rest of its body (counted as Hold Time Lost). Used by NoteSpawnerRig.
        /// </summary>
        public void LetGo()
        {
            if (!note.IsAlive || !note.Engaged || Dropped) return;
            note.Disengage();
            note.Stats.hitWindow = 0f;
            SetDropped();
        }

        // Sets the Dropped flag and announces it (Note.FlagThrown) so NoteFlagCue can show it.
        void SetDropped()
        {
            Dropped = true;
            note.ThrowFlag(Note.FlagDropped);
        }

        /// <summary>Note types that stay on the line for a duration (Hold Remaining).</summary>
        public static bool HasDuration(NoteType type) =>
            type == NoteType.Hold || type == NoteType.Slide || type == NoteType.Trill;

        /// <summary>Slide: lanes from the start key to the end key (4 if the note has no end key).</summary>
        public static float SlideSpan(NoteStats s) =>
            s.otherKeys != null && s.otherKeys.Length > 0 ? Mathf.Abs(s.otherKeys[0] - s.targetKey) : 4f;

        // Single-press notes, and dropped duration notes.
        void StepFalling(NoteStats s, float dt)
        {
            s.height -= s.fallSpeed * dt;
            if (s.height > 0f) return;

            if (s.hitWindow > 0f)
            {
                s.hitWindow = Mathf.Max(0f, s.hitWindow - dt);
                if (s.hitWindow > 0f) return;
            }

            // Window closed: the Miss Plane takes it from here. Without one, the note dies now.
            if (!MissPlane.AnyActive || s.height < -maxFallBelowLine)
                note.End(NoteEnd.Missed);
        }

        void StepHold(NoteStats s, float dt)
        {
            if (s.height > 0f)
            {
                s.height -= s.fallSpeed * dt;
                if (s.height > 0f) return;

                // The head reached the line partway through this frame: drain the rest of it.
                dt = -s.height / Mathf.Max(s.fallSpeed, 0.0001f);
                s.height = 0f;
            }

            TimeOnLine = Mathf.Max(TimeOnLine, 0f) + dt;
            if (note.Type == NoteType.Slide) StepSlide(s, dt);

            s.holdRemaining -= dt;
            if (s.holdRemaining <= 0f)
            {
                s.holdRemaining = 0f;
                note.End(note.Engaged ? NoteEnd.Completed : NoteEnd.Missed);
                return;
            }

            if (note.Engaged) return;

            s.hitWindow -= dt;
            if (s.hitWindow > 0f) return;

            // Not started in time: let go of the line and fall into the Miss Plane.
            s.hitWindow = 0f;
            SetDropped();
            if (!MissPlane.AnyActive) note.End(NoteEnd.Missed);
        }

        // Slide Position: Euler step. With the chart's member notes, the rate between two of them is the one
        // that reaches the next key just as it is due; otherwise it is constant over the slide's duration.
        void StepSlide(NoteStats s, float dt)
        {
            float span = SlideSpan(s);
            int[] keys = note.MemberKeys;
            float[] offsets = note.MemberOffsets;
            if (keys.Length >= 2)
            {
                int k = 0;
                while (k < keys.Length - 2 && TimeOnLine >= offsets[k + 1]) k++;
                float from = Mathf.Abs(keys[k] - s.targetKey), to = Mathf.Abs(keys[k + 1] - s.targetKey);
                float rate = (to - from) / Mathf.Max(offsets[k + 1] - offsets[k], 0.0001f);
                s.slidePosition = Mathf.Min(span, Mathf.Clamp(s.slidePosition + rate * dt, from, to));
                return;
            }
            if (slideRate < 0f)
                slideRate = Mathf.Max(span - s.slidePosition, 0f) / Mathf.Max(s.holdRemaining, 0.0001f);
            s.slidePosition = Mathf.Min(span, s.slidePosition + slideRate * dt);
        }
    }
}
