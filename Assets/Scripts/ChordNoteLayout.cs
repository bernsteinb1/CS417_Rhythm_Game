using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Chord note: one head per key (the note's own key plus Stats.otherKeys), linked by a bar.
    /// With one controller per hand, chords are two keys, so the prefab has two heads; keys beyond
    /// the number of heads are ignored (with a warning). Unused heads are hidden. The hit edge and
    /// the edge trails span every head, so the chord reads as one note that lands at once.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Note))]
    public class ChordNoteLayout : MonoBehaviour
    {
        [Tooltip("Head 0 sits on the note's own key; the rest follow Stats.otherKeys in order.")]
        [SerializeField] Transform[] heads = new Transform[0];

        [Tooltip("Quad behind the heads, stretched between the outermost ones.")]
        [SerializeField] Transform bar;

        [SerializeField] Transform hitEdge;
        [Tooltip("Left and right edge trails; moved to the outermost heads.")]
        [SerializeField] Transform leftTrail;
        [SerializeField] Transform rightTrail;

        [Tooltip("Width of one head; the hit edge and trails extend this far past the outer heads' centres.")]
        [SerializeField, Min(0f)] float headWidth = 0.03f;
        [Tooltip("Lane spacing used when the note isn't on a NoteSpawnerRig (e.g. prefab preview).")]
        [SerializeField, Min(0.001f)] float fallbackLaneSpacing = NoteLanes.DefaultSpacing;

        Note note;
        bool warnedTooManyKeys;

        void OnEnable() => note = GetComponent<Note>();

        void LateUpdate()
        {
            if (note == null) return;
            int[] others = note.Stats.otherKeys ?? new int[0];
            if (others.Length >= heads.Length && !warnedTooManyKeys && Application.isPlaying)
            {
                warnedTooManyKeys = true;
                Debug.LogWarning($"Chord has {others.Length + 1} keys but only {heads.Length} heads; extra keys are not shown.", this);
            }

            float min = 0f, max = 0f;
            for (int i = 0; i < heads.Length; i++)
            {
                if (heads[i] == null) continue;
                bool used = i == 0 || i - 1 < others.Length;
                if (heads[i].gameObject.activeSelf != used) heads[i].gameObject.SetActive(used);
                if (!used) continue;

                float x = i == 0 ? 0f : NoteLanes.OffsetX(note, others[i - 1], fallbackLaneSpacing);
                SetX(heads[i], x);
                min = Mathf.Min(min, x);
                max = Mathf.Max(max, x);
            }

            float half = headWidth * 0.5f;
            float centre = (min + max) * 0.5f;
            if (bar != null)
            {
                SetX(bar, centre);
                SetWidth(bar, Mathf.Max(max - min, 0.0001f));
            }
            if (hitEdge != null)
            {
                SetX(hitEdge, centre);
                SetWidth(hitEdge, max - min + headWidth + 0.003f); // same overhang as the single-key notes
            }
            if (leftTrail != null) SetX(leftTrail, min - half);
            if (rightTrail != null) SetX(rightTrail, max + half);
            ClearTrailsOnFirstFrame();
        }

        static void SetWidth(Transform t, float width)
        {
            var s = t.localScale;
            if (!Mathf.Approximately(s.x, width)) t.localScale = new Vector3(width, s.y, s.z);
        }

        bool laidOut;

        // The trails jump from their prefab position to the real lanes on the first frame; don't draw that.
        void ClearTrailsOnFirstFrame()
        {
            if (laidOut || !Application.isPlaying) return;
            laidOut = true;
            foreach (var t in new[] { leftTrail, rightTrail })
            {
                var trail = t != null ? t.GetComponent<TrailRenderer>() : null;
                if (trail != null) trail.Clear();
            }
        }

        static void SetX(Transform t, float x)
        {
            var p = t.localPosition;
            if (!Mathf.Approximately(p.x, x)) t.localPosition = new Vector3(x, p.y, p.z);
        }
    }
}
