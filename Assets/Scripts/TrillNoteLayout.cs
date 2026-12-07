using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Trill note: two heads (the note's own key and Stats.otherKeys[0]) sharing one body that
    /// lasts the trill's duration, like a wide Hold. The heads take turns glowing brighter to show
    /// the back-and-forth: for a trill from a chart, the head of the next note to play is the bright
    /// one, switching as each note comes due; otherwise they swap at a fixed rate.
    /// The body's length is handled by HoldNoteBody; this sets the widths.
    /// Runs after NoteApproachGlow so the alternation sits on top of the approach glow.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Note))]
    public class TrillNoteLayout : MonoBehaviour
    {
        static readonly int EmissionStrengthId = Shader.PropertyToID("_EmissionStrength");

        [SerializeField] Renderer mainHead;
        [SerializeField] Renderer alternateHead;
        [SerializeField] Transform body;
        [SerializeField] Transform hitEdge;
        [SerializeField] Transform leftTrail;
        [SerializeField] Transform rightTrail;

        [SerializeField, Min(0f)] float headWidth = 0.03f;
        [Tooltip("Body width added on top of the gap between the two heads.")]
        [SerializeField, Min(0f)] float bodyExtraWidth = 0.018f;
        [SerializeField, Min(0.001f)] float fallbackLaneSpacing = NoteLanes.DefaultSpacing;

        [Header("Alternation")]
        [Tooltip("Back-and-forth cycles per second, for trills without chart notes.")]
        [SerializeField, Min(0f)] float alternationsPerSecond = 4f;
        [Tooltip("How far each head's glow swings above and below the approach glow (0-1).")]
        [SerializeField, Range(0f, 1f)] float alternationStrength = 0.6f;
        [Tooltip("Chart trills: seconds after a note is due before the glow moves to the next one.")]
        [SerializeField, Min(0f)] float switchAfter = 0.1f;

        Note note;
        NoteApproachGlow glow;
        NoteMotion motion;
        MaterialPropertyBlock block;

        void OnEnable()
        {
            note = GetComponent<Note>();
            glow = GetComponent<NoteApproachGlow>();
            motion = GetComponent<NoteMotion>();
        }

        void LateUpdate()
        {
            if (note == null) return;
            int[] others = note.Stats.otherKeys;
            float alt = others != null && others.Length > 0
                ? NoteLanes.OffsetX(note, others[0], fallbackLaneSpacing)
                : fallbackLaneSpacing;

            float min = Mathf.Min(0f, alt), max = Mathf.Max(0f, alt);
            float centre = (min + max) * 0.5f;

            if (alternateHead != null) SetX(alternateHead.transform, alt);
            if (body != null) { SetX(body, centre); SetWidth(body, max - min + bodyExtraWidth); }
            if (hitEdge != null) { SetX(hitEdge, centre); SetWidth(hitEdge, max - min + headWidth + 0.003f); }
            if (leftTrail != null) SetX(leftTrail, min - headWidth * 0.5f);
            if (rightTrail != null) SetX(rightTrail, max + headWidth * 0.5f);
            ClearTrailsOnFirstFrame();

            Alternate();
        }

        void Alternate()
        {
            if (mainHead == null || alternateHead == null) return;
            float baseEmission = glow != null ? glow.CurrentEmission : 2f;
            float wave;
            int[] keys = note.MemberKeys;
            if (Application.isPlaying && keys.Length > 0)
            {
                float t = motion != null ? motion.TimeOnLine : -1f;
                int k = 0;
                while (k < keys.Length - 1 && t > note.MemberOffsets[k] + switchAfter) k++;
                wave = keys[k] == note.Stats.targetKey ? 1f : -1f;
            }
            else wave = Mathf.Sin((Application.isPlaying ? Time.time : 0f) * alternationsPerSecond * 2f * Mathf.PI);
            SetEmission(mainHead, baseEmission * (1f + alternationStrength * wave));
            SetEmission(alternateHead, baseEmission * (1f - alternationStrength * wave));
        }

        void SetEmission(Renderer r, float value)
        {
            if (block == null) block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetFloat(EmissionStrengthId, value);
            r.SetPropertyBlock(block);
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

        static void SetWidth(Transform t, float width)
        {
            var s = t.localScale;
            if (!Mathf.Approximately(s.x, width)) t.localScale = new Vector3(width, s.y, s.z);
        }
    }
}
