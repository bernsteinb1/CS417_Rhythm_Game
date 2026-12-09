using System.Collections.Generic;
using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Path Following: the designer-defined "waterfall" path every note travels along.
    ///
    /// Seen from the side (the player is on the -Z side of the lanes, notes face them):
    ///
    ///     spawn ●────────╮      Run: rises away from the player at Run Tilt, coming toward them
    ///                     ╲     Bend: an arc of Bend Radius over the lip
    ///                      │    Drop: straight down onto the hit line (Drop Length)
    ///     hit line ────────┼──
    ///                      ▼    past the line: keeps falling straight down into the Miss Plane
    ///
    /// Distances are measured along the path. A note's Height stat is its distance left to travel
    /// before the hit line, so speed, timing and the Hit Window are unchanged; only where the note
    /// is drawn (and how it is turned) comes from here. Notes turn with the path: their local +Y
    /// (toward the tail) always points back along the path, so they lie along the run and tip
    /// over the lip like water. Positions are in a lane's space (the hit line's pose), X = across
    /// the lanes, so lane offsets pass through unchanged.
    ///
    /// NoteSpawnerRig uses the NotePath on its own GameObject (adding one with these defaults if
    /// there is none). Disable the component to go back to the straight vertical drop.
    /// </summary>
    [DisallowMultipleComponent]
    public class NotePath : MonoBehaviour
    {
        [Tooltip("Straight vertical drop above the hit line, in metres (the part the player hits from).")]
        [SerializeField, Min(0.05f)] float dropLength = 0.6f;

        [Tooltip("Radius of the curve over the lip, in metres.")]
        [SerializeField, Min(0.01f)] float bendRadius = 0.1f;

        [Tooltip("Length of the run before the lip, in metres.")]
        [SerializeField, Min(0f)] float runLength = 0.4f;

        [Tooltip("Degrees the run rises above horizontal going away from the player. 0 = flat; 90 = no bend (straight drop).")]
        [SerializeField, Range(0f, 90f)] float runTilt = 20f;

        [Header("Gizmo")]
        [Tooltip("Optional: draws the path from this transform's pose. Defaults to the HitLine in the scene.")]
        [SerializeField] Transform previewFrame;

        /// <summary>Straight vertical drop above the hit line, in metres.</summary>
        public float DropLength => dropLength;

        /// <summary>Total path length from spawn to the hit line, in metres (where notes spawn).</summary>
        public float Length => dropLength + BendLength + runLength;

        float BendAngle => (90f - runTilt) * Mathf.Deg2Rad;
        float BendLength => bendRadius * BendAngle;

        /// <summary>
        /// Lane-space position and rotation of a point <paramref name="s"/> metres before the hit
        /// line along the path (negative = past the line, straight down).
        /// </summary>
        public void Pose(float s, out Vector3 position, out Quaternion rotation)
        {
            float angle; // radians the note is turned about X; 0 = upright, falling along -Y
            if (s <= dropLength)
            {
                position = new Vector3(0f, s, 0f);
                angle = 0f;
            }
            else
            {
                float theta = BendAngle;
                float bendEnd = dropLength + bendRadius * theta;
                if (s <= bendEnd)
                {
                    float phi = (s - dropLength) / bendRadius;
                    position = new Vector3(0f, dropLength + bendRadius * Mathf.Sin(phi), bendRadius * (1f - Mathf.Cos(phi)));
                    angle = phi;
                }
                else
                {
                    // Run: straight on from the end of the bend, along the bend's last direction.
                    Vector3 lip = new Vector3(0f, dropLength + bendRadius * Mathf.Sin(theta), bendRadius * (1f - Mathf.Cos(theta)));
                    Vector3 back = new Vector3(0f, Mathf.Cos(theta), Mathf.Sin(theta));
                    position = lip + back * (s - bendEnd);
                    angle = theta;
                }
            }
            // Rotating about X by angle maps local +Y to (0, cos, sin): the direction back along the path.
            rotation = Quaternion.Euler(angle * Mathf.Rad2Deg, 0f, 0f);
        }

        /// <summary>
        /// For a note whose pivot is at <paramref name="height"/>: the note-local position of the point
        /// <paramref name="along"/> metres further back along the path (toward the tail), offset by
        /// <paramref name="x"/> across the lanes and <paramref name="z"/> along that point's facing.
        /// With a straight path this is just (x, along, z).
        /// </summary>
        public Vector3 NoteLocal(float height, float along, float x, float z)
        {
            Pose(height, out Vector3 p0, out Quaternion r0);
            Pose(height + along, out Vector3 p1, out Quaternion r1);
            Vector3 lane = p1 + r1 * new Vector3(x, 0f, z);
            return Quaternion.Inverse(r0) * (lane - p0);
        }

        /// <summary>Note-local rotation of the path <paramref name="along"/> metres behind a note at <paramref name="height"/>.</summary>
        public Quaternion NoteLocalRotation(float height, float along)
        {
            Pose(height, out _, out Quaternion r0);
            Pose(height + along, out _, out Quaternion r1);
            return Quaternion.Inverse(r0) * r1;
        }

        /// <summary>Puts a note at its Height on the path (keeps its X in the lane).</summary>
        public void Place(Transform note, float height)
        {
            Pose(height, out Vector3 p, out Quaternion r);
            note.localPosition = new Vector3(note.localPosition.x, p.y, p.z);
            note.localRotation = r;
        }

        static readonly List<Vector3> stripVerts = new List<Vector3>();
        static readonly List<Vector3> stripNormals = new List<Vector3>();
        static readonly List<Vector2> stripUVs = new List<Vector2>();
        static readonly List<int> stripTris = new List<int>();

        /// <summary>
        /// Fills <paramref name="mesh"/> with a strip that follows the path behind a note at
        /// <paramref name="height"/>: from <paramref name="from"/> to <paramref name="to"/> metres back
        /// along the path, centred across the lanes at <paramref name="xFrom"/> → <paramref name="xTo"/>,
        /// <paramref name="halfWidth"/> to each side, <paramref name="z"/> along the facing.
        /// Vertices are note-local points mapped through <paramref name="noteToMesh"/> (e.g. into the
        /// renderer's own space). Laid out like Unity's Quad (front faces the player, UV v runs from → to).
        /// </summary>
        public void BuildStrip(Mesh mesh, float height, float from, float to, float xFrom, float xTo,
                               float halfWidth, float z, Matrix4x4 noteToMesh)
        {
            int segments = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(to - from) / 0.02f), 1, 128);
            stripVerts.Clear(); stripNormals.Clear(); stripUVs.Clear(); stripTris.Clear();

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float along = Mathf.Lerp(from, to, t);
                float x = Mathf.Lerp(xFrom, xTo, t);
                Vector3 normal = noteToMesh.MultiplyVector(NoteLocalRotation(height, along) * Vector3.back).normalized;

                stripVerts.Add(noteToMesh.MultiplyPoint3x4(NoteLocal(height, along, x - halfWidth, z)));
                stripVerts.Add(noteToMesh.MultiplyPoint3x4(NoteLocal(height, along, x + halfWidth, z)));
                stripNormals.Add(normal); stripNormals.Add(normal);
                stripUVs.Add(new Vector2(0f, t)); stripUVs.Add(new Vector2(1f, t));

                if (i == 0) continue;
                int bl = 2 * (i - 1), br = bl + 1, tl = bl + 2, tr = bl + 3;
                stripTris.Add(bl); stripTris.Add(tr); stripTris.Add(br); // same winding as Unity's Quad
                stripTris.Add(tr); stripTris.Add(bl); stripTris.Add(tl);
            }

            mesh.Clear();
            mesh.SetVertices(stripVerts);
            mesh.SetNormals(stripNormals);
            mesh.SetUVs(0, stripUVs);
            mesh.SetTriangles(stripTris, 0);
            mesh.RecalculateBounds();
        }

        void OnDrawGizmosSelected()
        {
            Transform frame = previewFrame;
            if (frame == null)
            {
                var line = FindAnyObjectByType<HitLineCountdown>();
                frame = line != null ? line.transform : transform;
            }

            // Pose only, like the lanes (they copy the hit line's position and rotation, not its scale).
            Gizmos.matrix = Matrix4x4.TRS(frame.position, frame.rotation, Vector3.one);
            Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.9f);
            const int steps = 48;
            float total = Length;
            Vector3 prev = Vector3.zero;
            for (int i = 0; i <= steps; i++)
            {
                Pose(total * i / steps, out Vector3 p, out _);
                if (i > 0) Gizmos.DrawLine(prev, p);
                prev = p;
            }
            Gizmos.DrawWireSphere(prev, 0.015f); // spawn point
            Gizmos.color = new Color(1f, 1f, 1f, 0.5f);
            Gizmos.DrawLine(new Vector3(-0.1f, 0f, 0f), new Vector3(0.1f, 0f, 0f)); // hit line
        }
    }
}
