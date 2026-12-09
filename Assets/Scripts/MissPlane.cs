using System;
using TMPro;
using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Trigger volume just below the hit line. A note that falls into it was missed: the note is
    /// destroyed (NoteEnd.Missed) and the plane's stats go up. Collision scripts, one per note type:
    /// - Tap:    Miss Count +1, Points Lost + Point Value
    /// - Chord:  Miss Count + Keys Remaining (each unstruck key is a miss),
    ///           Points Lost + Point Value x Keys Remaining
    /// - Hold:   Miss Count +1, Points Lost + Point Value, Hold Time Lost + the note's Hold Remaining
    /// - Slide:  Miss Count +1, Points Lost + Point Value x the share of the slide not yet swept,
    ///           Slide Lanes Lost + the lanes between the head's Slide Position and the end key
    /// - Trill:  Miss Count + Trill Notes (each unplayed trill note is a miss),
    ///           Points Lost + Point Value, Trill Notes Lost + Trill Notes
    /// The plane flashes on every catch, and an optional readout under it shows the stats. The top face of the box is the plane: its local origin,
    /// with the box extending below (-Y) so fast notes can't skip through it.
    /// NoteSpawnerRig finds or creates one and fits it under its lanes.
    /// </summary>
    [DisallowMultipleComponent]
    public class MissPlane : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP
        static readonly int ColorId = Shader.PropertyToID("_Color");         // Built-in

        static int activeCount;

        /// <summary>True while any Miss Plane is enabled. Without one, notes time out on their Hit Window instead.</summary>
        public static bool AnyActive => activeCount > 0;

        [Header("Stats")]
        [Tooltip("Stat: notes missed (a chord counts each unstruck key).")]
        [SerializeField] int missCount;
        [Tooltip("Stat: Point Value of every note caught.")]
        [SerializeField] int pointsLost;
        [Tooltip("Stat: seconds of Hold notes that were never played.")]
        [SerializeField] float holdTimeLost;
        [Tooltip("Stat: lanes of Slide (glissando) notes that were never swept.")]
        [SerializeField] float slideLanesLost;
        [Tooltip("Stat: notes of Trills that were never played.")]
        [SerializeField] int trillNotesLost;

        [Header("Shape")]
        [Tooltip("How far the trigger box extends below the plane, in metres.")]
        [SerializeField, Min(0.01f)] float thickness = 0.1f;
        [Tooltip("Trigger box depth (towards / away from the player), in metres.")]
        [SerializeField, Min(0.01f)] float depth = 0.1f;

        [Header("Look")]
        [Tooltip("Renderers tinted by the plane. Left empty, a thin strip is created when the rig fits the plane.")]
        [SerializeField] Renderer[] visuals = new Renderer[0];
        [Tooltip("Height of the auto-created strip, in metres.")]
        [SerializeField, Min(0.001f)] float stripHeight = 0.004f;
        [SerializeField, ColorUsage(true, true)] Color restColor = new Color(0.35f, 0.03f, 0.05f, 1f);
        [Tooltip("Colour at the start of a flash. HDR: values above 1 glow with bloom.")]
        [SerializeField, ColorUsage(true, true)] Color flashColor = new Color(4f, 0.4f, 0.4f, 1f);
        [SerializeField, Min(0.01f)] float flashSeconds = 0.35f;

        [Header("Readout")]
        [Tooltip("Show the stats as a line of text under the plane (made when the rig fits the plane).")]
        [SerializeField] bool showReadout = true;
        [Tooltip("Optional text to write the stats into. Left empty, one is created under the plane.")]
        [SerializeField] TMP_Text readout;
        [SerializeField] Color readoutColor = new Color(1f, 0.55f, 0.55f, 0.85f);

        /// <summary>Raised when a note is caught, after the stats are updated and just before the note is destroyed (e.g. to lower health).</summary>
        public event Action<MissPlane, Note> NoteCaught;

        public int MissCount => missCount;
        public int PointsLost => pointsLost;
        public float HoldTimeLost => holdTimeLost;
        public float SlideLanesLost => slideLanesLost;
        public int TrillNotesLost => trillNotesLost;
        public float Width { get; private set; } = 0.5f;

        BoxCollider box;
        MaterialPropertyBlock block;
        float flash;            // 1 at a catch, decays to 0
        float lastAppliedFlash = -1f;

        void Awake()
        {
            box = GetComponent<BoxCollider>();
            if (box == null) box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            Width = Mathf.Max(box.size.x, 0.01f);
            ApplyShape();
        }

        void OnEnable() => activeCount++;
        void OnDisable() => activeCount--;

        /// <summary>Clears the stats (e.g. when a level restarts).</summary>
        public void ResetStats()
        {
            missCount = 0;
            pointsLost = 0;
            holdTimeLost = 0f;
            slideLanesLost = 0f;
            trillNotesLost = 0;
            RefreshReadout();
        }

        /// <summary>Sizes the plane to span <paramref name="width"/> metres along its local X.</summary>
        public void Fit(float width)
        {
            Width = Mathf.Max(width, 0.01f);
            ApplyShape();
            if (visuals == null || visuals.Length == 0) CreateStrip();
            else LayoutStrip();
            if (showReadout && readout == null) CreateReadout();
            if (readout != null && readout.name == "Miss Plane Readout")
                readout.rectTransform.sizeDelta = new Vector2(Width, 0.02f);
            RefreshReadout();
        }

        void ApplyShape()
        {
            if (box == null) return;
            box.center = new Vector3(0f, -thickness * 0.5f, 0f);
            box.size = new Vector3(Width, thickness, depth);
        }

        void OnTriggerEnter(Collider other)
        {
            Note note = other.GetComponentInParent<Note>();
            if (note == null || !note.IsAlive) return;

            Catch(note);
        }

        void Catch(Note note)
        {
            NoteStats s = note.Stats;
            switch (note.Type)
            {
                case NoteType.Chord:
                    int keys = Mathf.Max(1, s.keysRemaining);
                    missCount += keys;
                    pointsLost += s.pointValue * keys;
                    break;

                case NoteType.Hold:
                    missCount += 1;
                    pointsLost += s.pointValue;
                    holdTimeLost += s.holdRemaining;
                    break;

                case NoteType.Slide:
                    float span = NoteMotion.SlideSpan(s);
                    float unswept = Mathf.Max(0f, span - s.slidePosition);
                    missCount += 1;
                    pointsLost += span > 0f ? Mathf.CeilToInt(s.pointValue * unswept / span) : s.pointValue;
                    slideLanesLost += unswept;
                    break;

                case NoteType.Trill:
                    int notes = Mathf.Max(1, s.trillNotes);
                    missCount += notes;
                    pointsLost += s.pointValue;
                    trillNotesLost += notes;
                    break;

                default: // Tap
                    missCount += 1;
                    pointsLost += s.pointValue;
                    break;
            }

            flash = 1f;
            RefreshReadout();
            NoteCaught?.Invoke(this, note); // before End, so listeners still see the note in play
            note.End(NoteEnd.Missed);
        }

        void Update()
        {
            if (flash > 0f) flash = Mathf.Max(0f, flash - Time.deltaTime / flashSeconds);
            if (Mathf.Approximately(flash, lastAppliedFlash)) return;
            lastAppliedFlash = flash;
            ApplyColor(Color.Lerp(restColor, flashColor, flash * flash));
        }

        void ApplyColor(Color c)
        {
            if (visuals == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var r in visuals)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, c);
                block.SetColor(ColorId, c);
                r.SetPropertyBlock(block);
            }
        }

        // A thin unlit quad along the top of the plane, facing the player like the note tiles.
        void CreateStrip()
        {
            var strip = GameObject.CreatePrimitive(PrimitiveType.Quad);
            strip.name = "Miss Plane Strip";
            Destroy(strip.GetComponent<Collider>());
            strip.transform.SetParent(transform, false);

            var r = strip.GetComponent<Renderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader != null) r.sharedMaterial = new Material(shader) { name = "Miss Plane (runtime)" };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            visuals = new[] { r };
            LayoutStrip();
            lastAppliedFlash = -1f;
        }

        void LayoutStrip()
        {
            if (visuals == null || visuals.Length != 1 || visuals[0] == null || visuals[0].name != "Miss Plane Strip") return;
            Transform t = visuals[0].transform;
            t.localPosition = new Vector3(0f, -stripHeight * 0.5f, 0.004f); // just behind the note tiles
            t.localRotation = Quaternion.identity;
            t.localScale = new Vector3(Width, stripHeight, 1f);
        }

        void RefreshReadout()
        {
            if (readout == null) return;
            readout.text = $"Missed {missCount}   Points lost {pointsLost}   Hold lost {holdTimeLost:0.0} s   " +
                           $"Slide lost {slideLanesLost:0.#} lanes   Trill lost {trillNotesLost} notes";
        }

        // A single line of small text under the strip, facing the player like the strip.
        void CreateReadout()
        {
            var go = new GameObject("Miss Plane Readout");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, -stripHeight - 0.015f, 0.004f);
            go.transform.localRotation = Quaternion.identity;

            var text = go.AddComponent<TextMeshPro>();
            text.rectTransform.sizeDelta = new Vector2(Width, 0.02f);
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.01f;
            text.fontSizeMax = 0.12f;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = readoutColor;
            readout = text;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Vector3 size = box != null ? box.size : new Vector3(Width, thickness, depth);
            Gizmos.DrawWireCube(new Vector3(0f, -thickness * 0.5f, 0f), size);
        }
    }
}
