using System.Collections.Generic;
using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Flag Content: shows the moment one of the note's flags is thrown (Note.FlagThrown).
    /// - Engaged (Hold / Slide / Trill started): the note's glow pulses once and its tinted parts
    ///   (hit edge, body, trails, ribbon) lock to a bright colour while it sits on the line.
    /// - Dropped (missed, or a Hold let go of too early): the note shudders, its glow dies out and
    ///   the tinted parts turn grey as it falls into the Miss Plane.
    /// Optional sounds play for each flag. Added to spawned notes by NoteSpawnerRig if the prefab
    /// doesn't have it; add it to a prefab to tune it.
    /// Runs after NoteApproachGlow and TrillNoteLayout so the cue sits on top of their glow.
    /// </summary>
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(Note))]
    public class NoteFlagCue : MonoBehaviour
    {
        static readonly int EmissionStrengthId = Shader.PropertyToID("_EmissionStrength");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Header("Engaged")]
        [Tooltip("Colour the hit edge, body and trails lock to while the note is engaged. HDR: values above 1 glow with bloom.")]
        [SerializeField, ColorUsage(true, true)] Color engagedColor = new Color(3f, 2.6f, 1.2f, 1f);
        [Tooltip("Glow multiplier at the start of the pulse (1 = no pulse).")]
        [SerializeField, Min(1f)] float pulseStrength = 3f;
        [SerializeField, Min(0.01f)] float pulseSeconds = 0.25f;
        [SerializeField] AudioClip engagedSound;

        [Header("Dropped")]
        [Tooltip("Colour the hit edge, body and trails fade to once the note is dropped.")]
        [SerializeField] Color droppedColor = new Color(0.25f, 0.25f, 0.25f, 0.6f);
        [SerializeField, Min(0.01f)] float fadeSeconds = 0.12f;
        [Tooltip("Side-to-side shudder when dropped, in metres (0 = none).")]
        [SerializeField, Min(0f)] float shakeAmount = 0.004f;
        [SerializeField, Min(0.01f)] float shakeSeconds = 0.25f;
        [SerializeField] AudioClip droppedSound;
        [SerializeField, Range(0f, 1f)] float soundVolume = 0.6f;
        [Tooltip("Log each flag to the Console (for testing).")]
        [SerializeField] bool logFlags;

        Note note;
        MaterialPropertyBlock block;
        readonly List<Renderer> glowRenderers = new List<Renderer>();  // note tiles (_EmissionStrength)
        readonly List<Renderer> tintRenderers = new List<Renderer>();  // edge, body, trails (_BaseColor)
        float[] glowBase, glowWritten;
        Color[] tintStart;

        string flag;      // last flag thrown, or null
        float flagTime;
        float restX;      // local x before the shudder

        void Awake()
        {
            note = GetComponent<Note>();
            block = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial;
                if (m == null) continue;
                if (m.HasProperty(EmissionStrengthId)) glowRenderers.Add(r);
                else if (m.HasProperty(BaseColorId)) tintRenderers.Add(r);
            }
            glowBase = new float[glowRenderers.Count];
            glowWritten = new float[glowRenderers.Count];
            tintStart = new Color[tintRenderers.Count];
        }

        void OnEnable() => note.FlagThrown += OnFlagThrown;
        void OnDisable() => note.FlagThrown -= OnFlagThrown;

        void OnFlagThrown(Note n, string thrown)
        {
            if (logFlags) Debug.Log($"{name}: {thrown}", this);
            if (flag == Note.FlagDropped) transform.localPosition = WithX(restX); // end any shudder in progress
            flag = thrown;
            flagTime = Time.time;
            restX = transform.localPosition.x;
            for (int i = 0; i < glowRenderers.Count; i++)
                glowBase[i] = glowWritten[i] = ReadEmission(glowRenderers[i]);
            for (int i = 0; i < tintRenderers.Count; i++)
                tintStart[i] = ReadColor(tintRenderers[i]);

            AudioClip clip = thrown == Note.FlagEngaged ? engagedSound : droppedSound;
            if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, soundVolume);
        }

        void LateUpdate()
        {
            if (flag == null) return;
            float t = Time.time - flagTime;

            if (flag == Note.FlagEngaged)
            {
                float k = 1f - Mathf.Clamp01(t / pulseSeconds);
                float boost = 1f + (pulseStrength - 1f) * k * k;
                for (int i = 0; i < glowRenderers.Count; i++)
                    WriteEmission(i, Base(i) * boost);
                for (int i = 0; i < tintRenderers.Count; i++)
                {
                    Color c = engagedColor;
                    c.a = tintStart[i].a; // keep each part's own transparency
                    WriteColor(tintRenderers[i], c);
                }
            }
            else if (flag == Note.FlagDropped)
            {
                float k = Mathf.Clamp01(t / fadeSeconds);
                for (int i = 0; i < glowRenderers.Count; i++)
                    WriteEmission(i, Mathf.Lerp(glowBase[i], 0f, k));
                for (int i = 0; i < tintRenderers.Count; i++)
                    WriteColor(tintRenderers[i], Color.Lerp(tintStart[i], droppedColor, k));

                // NoteMotion only moves y (and z on a path), so the shudder owns x.
                float s = Mathf.Clamp01(t / shakeSeconds);
                float x = restX + shakeAmount * (1f - s) * Mathf.Sin(t * 40f * Mathf.PI);
                transform.localPosition = WithX(s < 1f ? x : restX);
            }
        }

        Vector3 WithX(float x)
        {
            Vector3 p = transform.localPosition;
            return new Vector3(x, p.y, p.z);
        }

        // The glow scripts only rewrite emission when it changes (NoteApproachGlow) or every frame
        // (TrillNoteLayout). Take a fresh value as the new base; otherwise keep the last one.
        float Base(int i)
        {
            float current = ReadEmission(glowRenderers[i]);
            if (!Mathf.Approximately(current, glowWritten[i])) glowBase[i] = current;
            return glowBase[i];
        }

        void WriteEmission(int i, float value)
        {
            var r = glowRenderers[i];
            r.GetPropertyBlock(block);
            block.SetFloat(EmissionStrengthId, value);
            r.SetPropertyBlock(block);
            glowWritten[i] = value;
        }

        float ReadEmission(Renderer r)
        {
            r.GetPropertyBlock(block);
            return block.HasFloat(EmissionStrengthId) ? block.GetFloat(EmissionStrengthId)
                                                      : r.sharedMaterial.GetFloat(EmissionStrengthId);
        }

        Color ReadColor(Renderer r)
        {
            r.GetPropertyBlock(block);
            return block.HasColor(BaseColorId) ? block.GetColor(BaseColorId)
                                               : r.sharedMaterial.GetColor(BaseColorId);
        }

        void WriteColor(Renderer r, Color c)
        {
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            r.SetPropertyBlock(block);
        }
    }
}
