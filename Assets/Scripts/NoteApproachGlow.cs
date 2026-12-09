using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Makes it clear when a note should be hit:
    /// the note's glow and its "hit edge" bar brighten as the note nears the hit line,
    /// peak when the hit edge is on the line, then fade over the hit window once it has passed.
    ///
    /// Distance to the line is measured from the note's pivot (its bottom, leading edge) to the
    /// hit line along the note's up axis (notes fall along -Y). If no hit line is assigned, the
    /// nearest HitLine in the scene is used; if there is none, the Height stat is used instead.
    /// Runs in edit mode too: move the note up and down in the Scene view to preview it.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Note))]
    public class NoteApproachGlow : MonoBehaviour
    {
        static readonly int EmissionStrengthId = Shader.PropertyToID("_EmissionStrength"); // UVDistortion note shader
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Optional. Leave empty to use the nearest HitLine in the scene.")]
        [SerializeField] Transform hitLine;

        [Tooltip("Renderers whose material has _EmissionStrength (the note tile).")]
        [SerializeField] Renderer[] glowRenderers = new Renderer[0];

        [Tooltip("Thin bar on the note's leading edge: the part that should be on the line when you hit.")]
        [SerializeField] Renderer hitEdge;

        public Color tint = Color.white;

        [Tooltip("The glow starts ramping up this many seconds before the note reaches the line.")]
        [SerializeField, Min(0.01f)] float rampSeconds = 0.75f;

        [Tooltip("Emission strength at the line. The material's own value is used when far away.")]
        [SerializeField, Min(0f)] float peakEmission = 10f;

        [Tooltip("Hit edge colour far from the line. HDR: values above 1 glow with bloom.")]
        [SerializeField, ColorUsage(true, true)] Color edgeFarColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        [Tooltip("Hit edge colour on the line. HDR: values above 1 glow with bloom.")]
        [SerializeField, ColorUsage(true, true)] Color edgeAtLineColor = new Color(4f, 4f, 4f, 1f);

        Note note;
        NotePath path;
        MaterialPropertyBlock block;
        float baseEmission = 2f;
        float lastProximity = -1f;

        /// <summary>0 when the note is far from the line, 1 when its hit edge is on the line.</summary>
        public float Proximity { get; private set; }

        /// <summary>Emission strength last applied to the glow renderers (for effects layered on top, e.g. trills).</summary>
        public float CurrentEmission { get; private set; } = 2f;

        /// <summary>Metres from the hit edge to the line along the fall direction (negative once past it).</summary>
        public float DistanceToLine
        {
            get
            {
                // Up on the run or the bend the note is turned, so "up" isn't the fall direction: use Height.
                if (path != null && note != null && note.Stats.height > path.DropLength)
                    return note.Stats.height;
                if (hitLine != null)
                    return Vector3.Dot(transform.position - hitLine.position, transform.up);
                return note != null ? note.Stats.height : 0f;
            }
        }

        void OnEnable()
        {
            note = GetComponent<Note>();
            var rig = Application.isPlaying ? GetComponentInParent<NoteSpawnerRig>() : null;
            path = rig != null ? rig.Path : null;
            if (hitLine == null) hitLine = FindNearestHitLine();
            baseEmission = ReadBaseEmission();
            lastProximity = -1f;
        }

        void OnValidate()
        {
            lastProximity = -1f;
        }

        void LateUpdate()
        {
            if (note == null) return;

            var s = note.Stats;
            float speed = Mathf.Max(s.fallSpeed, 0.0001f);
            float seconds = DistanceToLine / speed; // > 0 before the line, < 0 after it

            float p;
            if (seconds >= 0f)
            {
                float t = 1f - Mathf.Clamp01(seconds / rampSeconds);
                p = t * t; // ease in: stays calm, then brightens sharply right before the line
            }
            else
            {
                p = 1f - Mathf.Clamp01(-seconds / Mathf.Max(s.hitWindow, 0.01f)); // fade out over the hit window
            }
            Proximity = p;

            if (Mathf.Approximately(p, lastProximity)) return;
            lastProximity = p;
            Apply(p);
        }

        void Apply(float p)
        {
            if (block == null) block = new MaterialPropertyBlock();

            float emission = Mathf.Lerp(baseEmission, peakEmission, p);
            CurrentEmission = emission;
            foreach (var r in glowRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetFloat(EmissionStrengthId, emission);
                r.SetPropertyBlock(block);
            }

            if (hitEdge != null)
            {
                hitEdge.GetPropertyBlock(block);
                block.SetColor(BaseColorId, Color.Lerp(edgeFarColor, edgeAtLineColor, p) * tint);
                hitEdge.SetPropertyBlock(block);
            }
        }

        Transform FindNearestHitLine()
        {
            Transform best = null;
            float bestDist = float.MaxValue;
            foreach (var line in FindObjectsByType<HitLineCountdown>(FindObjectsInactive.Exclude))
            {
                float d = (line.transform.position - transform.position).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = line.transform; }
            }
            return best;
        }

        float ReadBaseEmission()
        {
            foreach (var r in glowRenderers)
            {
                if (r == null) continue;
                var m = r.sharedMaterial;
                if (m != null && m.HasProperty(EmissionStrengthId))
                    return m.GetFloat(EmissionStrengthId);
            }
            return baseEmission;
        }
    }
}
