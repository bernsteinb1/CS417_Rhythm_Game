using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Stretches a Hold note's body so its tail sits (Hold Remaining x Fall Speed) behind the head,
    /// and keeps the edge trails on the tail. The body shrinks on its own as Hold Remaining drains.
    /// Layout: notes fall straight down. The pivot is the note's bottom (leading) edge, so the body extends up (+Y).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Note))]
    public class HoldNoteBody : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Quad facing the player, stretched upward (+Y) to show the hold length.")]
        [SerializeField] Transform body;

        [Tooltip("Trails that follow the end of the hold.")]
        [SerializeField] TrailRenderer[] tailTrails = new TrailRenderer[0];

        [Tooltip("The body is never shorter than the head, so the trails stay behind it.")]
        [SerializeField, Min(0f)] float headLength = 0.029f;

        [Tooltip("Tint for the body (the trail material is white).")]
        [SerializeField] Color bodyColor = new Color(0.66f, 0.93f, 1f, 0.6f);

        Note note;
        MaterialPropertyBlock block;
        float lastLength = -1f;

        public Transform Body => body;
        public TrailRenderer[] TailTrails => tailTrails;

        /// <summary>Current body length in metres.</summary>
        public float Length
        {
            get
            {
                if (note == null) note = GetComponent<Note>();
                var s = note.Stats;
                return Mathf.Max(headLength, s.holdRemaining * s.fallSpeed);
            }
        }

        void OnEnable()
        {
            note = GetComponent<Note>();
            lastLength = -1f;
            ApplyColor();
        }

        void OnValidate()
        {
            lastLength = -1f;
            ApplyColor();
        }

        // LateUpdate so a spawner's Initialize() in the same frame is picked up before the first layout.
        void LateUpdate()
        {
            if (body == null) return;

            float length = Length;
            if (Mathf.Approximately(length, lastLength)) return;

            bool firstLayout = lastLength < 0f;
            Layout(length);
            lastLength = length;

            // Moving the trails to the tail would otherwise draw a streak from the head.
            if (firstLayout && Application.isPlaying)
                foreach (var t in tailTrails)
                    if (t != null) t.Clear();
        }

        void Layout(float length)
        {
            var p = body.localPosition;
            body.localPosition = new Vector3(p.x, length * 0.5f, p.z);
            var s = body.localScale;
            body.localScale = new Vector3(s.x, length, s.z);

            foreach (var t in tailTrails)
            {
                if (t == null) continue;
                var tp = t.transform.localPosition;
                t.transform.localPosition = new Vector3(tp.x, length, tp.z);
            }
        }

        void ApplyColor()
        {
            if (body == null) return;
            var r = body.GetComponent<Renderer>();
            if (r == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, bodyColor);
            r.SetPropertyBlock(block);
        }
    }
}
