using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Passive stat changes for a spawned note (Euler integration, once per frame):
    /// - Height drops by Fall Speed. The note sits at localPosition.y = Height on its spawner,
    ///   which is on the hit line, so Height 0 means the hit edge is on the line.
    /// - Tap (and other single-press notes): once Height reaches 0 the Hit Window counts down
    ///   while the note keeps falling past the line. At 0 the note is missed and destroyed.
    /// - Hold, Slide and Trill: the head stops on the line and Hold Remaining (the note's duration)
    ///   drains, so the body shrinks into the line. At 0 the note is complete and destroyed.
    /// Hits are applied from outside with Note.End(NoteEnd.Hit).
    /// </summary>
    [RequireComponent(typeof(Note))]
    public class NoteMotion : MonoBehaviour
    {
        Note note;

        void Awake()
        {
            note = GetComponent<Note>();
        }

        void Update()
        {
            if (!note.IsAlive) return;

            NoteStats s = note.Stats;
            float dt = Time.deltaTime;

            if (HasDuration(note.Type))
                StepHold(s, dt);
            else
                StepSingle(s, dt);

            Vector3 p = transform.localPosition;
            transform.localPosition = new Vector3(p.x, s.height, p.z);
        }

        /// <summary>Note types that stay on the line for a duration (Hold Remaining).</summary>
        public static bool HasDuration(NoteType type) =>
            type == NoteType.Hold || type == NoteType.Slide || type == NoteType.Trill;

        void StepSingle(NoteStats s, float dt)
        {
            s.height -= s.fallSpeed * dt;
            if (s.height > 0f) return;

            s.hitWindow -= dt;
            if (s.hitWindow <= 0f)
            {
                s.hitWindow = 0f;
                note.End(NoteEnd.Missed);
            }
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

            s.holdRemaining -= dt;
            if (s.holdRemaining <= 0f)
            {
                s.holdRemaining = 0f;
                note.End(NoteEnd.Completed);
            }
        }
    }
}
