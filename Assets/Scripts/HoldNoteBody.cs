using UnityEngine;
using UnityEngine.Rendering;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Stretches a Hold note's body so its tail sits (Hold Remaining x Fall Speed) behind the head,
    /// and keeps the edge trails on the tail. The body shrinks on its own as Hold Remaining drains.
    /// Layout: notes fall straight down. The pivot is the note's bottom (leading) edge, so the body extends up (+Y).
    /// With a NotePath (play mode), the body transform still describes the straight layout (so other scripts,
    /// e.g. the Hidden/Sudden mods, can trim it), but the body is drawn as a strip bent along the path: its
    /// local Y range is read as distance back along the path when each camera renders. The tail trails sit
    /// on the path too.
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

        // Path Following (play mode only)
        bool pathChecked;
        NotePath path;
        Renderer bodyRenderer;
        Mesh bentMesh;
        float[] trailZ = new float[0];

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
            if (bentMesh != null) RenderPipelineManager.beginCameraRendering += DrawBent;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= DrawBent;
        }

        void OnDestroy()
        {
            if (bentMesh != null) Destroy(bentMesh);
        }

        void SetUpPath()
        {
            pathChecked = true;
            var rig = GetComponentInParent<NoteSpawnerRig>();
            path = rig != null ? rig.Path : null;
            if (path == null || body == null) return;

            var filter = body.GetComponent<MeshFilter>();
            bodyRenderer = body.GetComponent<Renderer>();
            if (filter != null)
            {
                bentMesh = new Mesh { name = "Hold body (path)" };
                bentMesh.MarkDynamic();
                filter.sharedMesh = bentMesh;
                RenderPipelineManager.beginCameraRendering += DrawBent;
            }

            trailZ = new float[tailTrails.Length];
            for (int i = 0; i < tailTrails.Length; i++)
                if (tailTrails[i] != null) trailZ[i] = tailTrails[i].transform.localPosition.z;
        }

        // After every script (including render-time ones like the Hidden/Sudden mods) has set the body transform.
        void DrawBent(ScriptableRenderContext context, Camera camera)
        {
            if (bentMesh == null || note == null || body == null) return;
            if (bodyRenderer != null && !bodyRenderer.enabled) return;

            Vector3 p = body.localPosition, sc = body.localScale;
            Matrix4x4 noteToBody = body.worldToLocalMatrix * transform.localToWorldMatrix;
            path.BuildStrip(bentMesh, note.Stats.height, p.y - sc.y * 0.5f, p.y + sc.y * 0.5f,
                            p.x, p.x, sc.x * 0.5f, p.z, noteToBody);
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
            if (Application.isPlaying && !pathChecked) SetUpPath();

            float length = Length;
            // On a path the tail moves relative to the head as the note travels, so lay out every frame.
            if (path == null && Mathf.Approximately(length, lastLength)) return;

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

            for (int i = 0; i < tailTrails.Length; i++)
            {
                var t = tailTrails[i];
                if (t == null) continue;
                var tp = t.transform.localPosition;
                t.transform.localPosition = path != null
                    ? path.NoteLocal(note.Stats.height, length, tp.x, i < trailZ.Length ? trailZ[i] : tp.z)
                    : new Vector3(tp.x, length, tp.z);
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
