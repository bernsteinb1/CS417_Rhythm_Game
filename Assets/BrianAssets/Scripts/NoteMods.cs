using System.Collections.Generic;
using PianoMasters.Notes;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrianRhythm
{
    public class NoteMods : MonoBehaviour
    {
        const float hiddenBelow = 0.2f;
        const float suddenAbove = 0.35f;

        class Tracked
        {
            public float start;
            public List<Renderer> head = new List<Renderer>();
            public HoldNoteBody hold;
            public Renderer bar;
            public List<TrailRenderer> trails = new List<TrailRenderer>();
            public HashSet<TrailRenderer> waiting = new HashSet<TrailRenderer>();
        }

        NoteSpawnerRig rig;
        bool hidden, sudden;
        readonly Dictionary<Note, Tracked> notes = new Dictionary<Note, Tracked>();

        void Start()
        {
            hidden = Unlocks.ModOn("Hidden");
            sudden = Unlocks.ModOn("Sudden");
            if (!hidden && !sudden) return;
            rig = FindAnyObjectByType<NoteSpawnerRig>();
            if (rig == null) return;
            rig.NoteSpawned += Add;
            RenderPipelineManager.beginContextRendering += Apply;
        }

        void OnDestroy()
        {
            if (rig == null) return;
            rig.NoteSpawned -= Add;
            RenderPipelineManager.beginContextRendering -= Apply;
        }

        void Add(Note note)
        {
            var t = new Tracked { start = Mathf.Max(note.Stats.height, 0.01f), hold = note.GetComponent<HoldNoteBody>() };
            if (t.hold != null && t.hold.Body != null) t.bar = t.hold.Body.GetComponent<Renderer>();
            foreach (Renderer r in note.GetComponentsInChildren<Renderer>())
            {
                if (r is TrailRenderer trail) t.trails.Add(trail);
                else if (r != t.bar) t.head.Add(r);
            }
            notes[note] = t;
            note.Ended += (n, end) => notes.Remove(n);
        }

        void Apply(ScriptableRenderContext context, List<Camera> cameras)
        {
            foreach (KeyValuePair<Note, Tracked> pair in notes)
            {
                Tracked t = pair.Value;
                float low = hidden ? t.start * hiddenBelow : float.NegativeInfinity;
                float high = sudden ? t.start * suddenAbove : float.PositiveInfinity;
                float h = pair.Key.Stats.height;

                bool headShown = h >= low && h <= high;
                foreach (Renderer r in t.head)
                    if (r != null) r.enabled = headShown;

                foreach (TrailRenderer trail in t.trails)
                {
                    if (trail == null) continue;
                    float end = h + trail.transform.localPosition.y;
                    if (end > high)
                    {
                        trail.emitting = false;
                        trail.enabled = false;
                        t.waiting.Add(trail);
                        continue;
                    }
                    if (t.waiting.Remove(trail))
                    {
                        trail.Clear();
                        trail.emitting = true;
                    }
                    trail.enabled = end >= low;
                }

                if (t.hold == null) continue;
                float length = t.hold.Length;
                float from = Mathf.Clamp(low - h, 0f, length);
                float to = Mathf.Clamp(high - h, 0f, length);
                if (t.bar != null)
                {
                    t.bar.enabled = to > from;
                    if (to > from)
                    {
                        Transform body = t.hold.Body;
                        Vector3 p = body.localPosition;
                        body.localPosition = new Vector3(p.x, (from + to) * 0.5f, p.z);
                        Vector3 s = body.localScale;
                        body.localScale = new Vector3(s.x, to - from, s.z);
                    }
                }
            }
        }
    }
}
