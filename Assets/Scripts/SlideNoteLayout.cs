using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Slide (glissando) note: a slanted ribbon from the note's own key up to an end head over
    /// Stats.otherKeys[0], as tall as the slide lasts (Hold Remaining x Fall Speed).
    /// Once the start head reaches the line it travels along the line toward the end key, following
    /// the Slide Position stat (integrated by NoteMotion), so the player can follow it across the keys.
    /// Slide Position counts lanes from the start key; the head is placed between the real key positions.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Note))]
    public class SlideNoteLayout : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Head that sits on the line; slides toward the end key during the glissando.")]
        [SerializeField] Transform startHead;
        [SerializeField] Transform endHead;
        [Tooltip("Quad stretched and rotated between the two heads.")]
        [SerializeField] Transform ribbon;
        [SerializeField] Transform hitEdge;
        [Tooltip("Edge trails that follow the end head's left and right corners.")]
        [SerializeField] TrailRenderer leftTrail;
        [SerializeField] TrailRenderer rightTrail;

        [SerializeField, Min(0f)] float headWidth = 0.03f;
        [Tooltip("Start head's local Y (centre of the tile above the pivot).")]
        [SerializeField] float headCentreY = 0.0105f;
        [SerializeField, Min(0.001f)] float fallbackLaneSpacing = NoteLanes.DefaultSpacing;
        [SerializeField] Color ribbonColor = new Color(0.906f, 0.714f, 1f, 0.6f);

        Note note;
        MaterialPropertyBlock block;
        bool laidOut;

        void OnEnable()
        {
            note = GetComponent<Note>();
            laidOut = false;
            ApplyColor();
        }

        void OnValidate() => ApplyColor();

        void LateUpdate()
        {
            if (note == null) return;
            var s = note.Stats;

            int[] others = s.otherKeys;
            float endX = others != null && others.Length > 0
                ? NoteLanes.OffsetX(note, others[0], fallbackLaneSpacing)
                : 4f * fallbackLaneSpacing;

            bool firstFrame = !laidOut;
            laidOut = true;
            float span = NoteMotion.SlideSpan(s);
            float progress = Application.isPlaying && span > 0f ? Mathf.Clamp01(s.slidePosition / span) : 0f;

            float startX = others != null && others.Length > 0 ? LaneX(s, others[0], s.slidePosition) : endX * progress;
            float remainingHeight = Mathf.Max(s.holdRemaining * s.fallSpeed, 0f);

            Vector3 a = new Vector3(startX, headCentreY, 0f);
            Vector3 b = new Vector3(endX, headCentreY + remainingHeight, 0f);

            if (startHead != null) SetXY(startHead, a.x, startHead.localPosition.y);
            if (hitEdge != null) SetXY(hitEdge, a.x, hitEdge.localPosition.y);
            if (endHead != null) SetXY(endHead, b.x, b.y);

            float half = headWidth * 0.5f;
            if (leftTrail != null) SetXY(leftTrail.transform, b.x - half, b.y);
            if (rightTrail != null) SetXY(rightTrail.transform, b.x + half, b.y);
            if (firstFrame && Application.isPlaying)
            {
                // The trails just jumped from their prefab position; don't draw that jump.
                if (leftTrail != null) leftTrail.Clear();
                if (rightTrail != null) rightTrail.Clear();
            }

            if (ribbon != null)
            {
                Vector3 v = b - a;
                float length = v.magnitude;
                var p = ribbon.localPosition;
                ribbon.localPosition = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, p.z);
                ribbon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-v.x, v.y) * Mathf.Rad2Deg);
                var sc = ribbon.localScale;
                ribbon.localScale = new Vector3(sc.x, Mathf.Max(length, 0.0001f), sc.z);
            }
        }

        // X of a fractional lane position counted from the note's own key toward the end key.
        float LaneX(NoteStats s, int endKey, float lanes)
        {
            if (!Application.isPlaying) return 0f;
            int dir = endKey >= s.targetKey ? 1 : -1;
            lanes = Mathf.Clamp(lanes, 0f, Mathf.Abs(endKey - s.targetKey));
            int lo = Mathf.FloorToInt(lanes);
            float xLo = NoteLanes.OffsetX(note, s.targetKey + dir * lo, fallbackLaneSpacing);
            float frac = lanes - lo;
            if (frac <= 0f) return xLo;
            float xHi = NoteLanes.OffsetX(note, s.targetKey + dir * (lo + 1), fallbackLaneSpacing);
            return Mathf.Lerp(xLo, xHi, frac);
        }

        void ApplyColor()
        {
            if (ribbon == null) return;
            var r = ribbon.GetComponent<Renderer>();
            if (r == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, ribbonColor);
            r.SetPropertyBlock(block);
        }

        static void SetXY(Transform t, float x, float y)
        {
            var p = t.localPosition;
            if (!Mathf.Approximately(p.x, x) || !Mathf.Approximately(p.y, y))
                t.localPosition = new Vector3(x, y, p.z);
        }
    }
}
