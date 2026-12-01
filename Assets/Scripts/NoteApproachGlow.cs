using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Makes it clear when a note should be hit:
    /// the note's glow and its leading "hit edge" bar brighten as the note nears the hit line,
    /// peaking when it reaches the line (Height = 0) and staying there for the hit window.
    /// Driven by the note's Height and Fall Speed stats, so it works with any movement script.
    /// Runs in edit mode too: change Height in the Inspector to preview it.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Note))]
    public class NoteApproachGlow : MonoBehaviour
    {
        static readonly int EmissionStrengthId = Shader.PropertyToID("_EmissionStrength"); // UVDistortion note shader
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Renderers whose material has _EmissionStrength (the note tile).")]
        [SerializeField] Renderer[] glowRenderers = new Renderer[0];

        [Tooltip("Thin bar on the note's leading edge: the part that should be on the line when you hit.")]
        [SerializeField] Renderer hitEdge;

        [Tooltip("The glow starts ramping up this many seconds before the note reaches the line.")]
        [SerializeField, Min(0.01f)] float rampSeconds = 0.75f;

        [Tooltip("Emission strength at the line. The material's own value is used when far away.")]
        [SerializeField, Min(0f)] float peakEmission = 6f;

        [SerializeField] Color edgeFarColor = new Color(1f, 1f, 1f, 0.3f);
        [SerializeField] Color edgeAtLineColor = new Color(1f, 1f, 1f, 1f);

        Note note;
        MaterialPropertyBlock block;
        float baseEmission = 2f;
        float lastProximity = -1f;

        /// <summary>0 when the note is far from the line, 1 when it is on the line.</summary>
        public float Proximity { get; private set; }

        void OnEnable()
        {
            note = GetComponent<Note>();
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
            float secondsToLine = s.fallSpeed > 0f ? s.height / s.fallSpeed : 0f;
            float t = 1f - Mathf.Clamp01(secondsToLine / rampSeconds);
            Proximity = t * t; // ease in: stays calm, then brightens sharply right before the line

            if (Mathf.Approximately(Proximity, lastProximity)) return;
            lastProximity = Proximity;
            Apply(Proximity);
        }

        void Apply(float p)
        {
            if (block == null) block = new MaterialPropertyBlock();

            float emission = Mathf.Lerp(baseEmission, peakEmission, p);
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
                block.SetColor(BaseColorId, Color.Lerp(edgeFarColor, edgeAtLineColor, p));
                hitEdge.SetPropertyBlock(block);
            }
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
