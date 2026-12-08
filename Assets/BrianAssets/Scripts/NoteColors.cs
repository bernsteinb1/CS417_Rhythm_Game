using PianoMasters.Notes;
using UnityEngine;

namespace BrianRhythm
{
    public class NoteColors : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public Material slideMaterial;

        NoteSpawnerRig rig;
        MaterialPropertyBlock block;

        void Start()
        {
            rig = FindAnyObjectByType<NoteSpawnerRig>();
            if (rig != null) rig.NoteSpawned += Paint;
            block = new MaterialPropertyBlock();
        }

        void OnDestroy()
        {
            if (rig != null) rig.NoteSpawned -= Paint;
        }

        public static Color Of(float hue, float saturation) => Color.HSVToRGB(hue / 360f % 1f, saturation, 1f);

        public static float HueFor(Note note, LoadSong.Note source)
        {
            JudgeSettings s = JudgeSettings.Current;
            if (note.Type == NoteType.Slide || source?.kind == "slide") return s.slideHue;
            if (note.Type == NoteType.Hold || note.Type == NoteType.Trill) return s.holdHue;
            return s.tapHue;
        }

        void Paint(Note note)
        {
            LoadSong.Note source = rig.SourceOf(note);
            float hue = HueFor(note, source);

            if (slideMaterial != null && source?.kind == "slide")
                foreach (Renderer r in note.GetComponentsInChildren<Renderer>())
                    if (!(r is TrailRenderer) && r.sharedMaterial != null && r.sharedMaterial.shader == slideMaterial.shader) r.sharedMaterial = slideMaterial;

            var trail = new Gradient();
            trail.SetKeys(
                new[] { new GradientColorKey(Of(hue, 0.4f), 0f), new GradientColorKey(Of(hue, 0.8f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            foreach (TrailRenderer t in note.GetComponentsInChildren<TrailRenderer>()) t.colorGradient = trail;

            foreach (NoteApproachGlow glow in note.GetComponentsInChildren<NoteApproachGlow>()) glow.tint = Of(hue, 0.5f);

            HoldNoteBody hold = note.GetComponent<HoldNoteBody>();
            Renderer bar = hold != null && hold.Body != null ? hold.Body.GetComponent<Renderer>() : null;
            if (bar == null) return;
            Color c = Of(hue, 0.34f);
            c.a = 0.6f;
            bar.GetPropertyBlock(block);
            block.SetColor(BaseColor, c);
            bar.SetPropertyBlock(block);
        }
    }
}
