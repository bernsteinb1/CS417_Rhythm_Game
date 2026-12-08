using System.Collections.Generic;
using UnityEngine;

namespace BrianRhythm
{
    public class KeyRegion
    {
        public int note;
        public bool black;
        public Transform key;
        public float left, right, front, back, top, center, width, far;
        public KeyRegion lower, upper;

        public bool Contains(Vector3 p, float padding)
        {
            float l = lower == null ? left - padding : left;
            float r = upper == null ? right + padding : right;
            float f = black ? front : front - padding;
            float b = black ? back + padding : back;
            return p.x >= l && p.x <= r && p.z >= f && p.z <= b;
        }
    }

    public class KeyboardRegions : MonoBehaviour
    {
        public Transform piano;
        public bool lanes;

        public readonly List<KeyRegion> keys = new List<KeyRegion>();
        public float whiteTop, blackTop;

        Vector3 origin, axisRight, axisUp, axisBack;

        static readonly int[] whiteSteps = { 0, 2, 4, 5, 7, 9, 11 };
        static readonly int[] blackSteps = { 1, 3, 6, 8, 10 };

        void Awake()
        {
            if (piano == null) piano = transform.parent;
            if (piano == null)
            {
                Debug.LogError("[KeyboardRegions] Needs to sit inside the PianoBase prefab.");
                return;
            }
            Build();
        }

        public Vector3 ToLocal(Vector3 world)
        {
            Vector3 d = world - origin;
            return new Vector3(Vector3.Dot(d, axisRight), Vector3.Dot(d, axisUp), Vector3.Dot(d, axisBack));
        }

        public Vector3 ToWorld(Vector3 local)
        {
            return origin + axisRight * local.x + axisUp * local.y + axisBack * local.z;
        }

        public KeyRegion RegionAt(Vector3 local, float padding)
        {
            foreach (KeyRegion k in keys)
                if (k.Contains(local, padding)) return k;
            return null;
        }

        public KeyRegion Note(int note)
        {
            foreach (KeyRegion k in keys)
                if (k.note == note) return k;
            return null;
        }

        void Build()
        {
            if (lanes)
            {
                BuildLanes();
                return;
            }
            var whites = new List<BoxCollider>();
            var blacks = new List<BoxCollider>();
            foreach (BoxCollider c in piano.GetComponentsInChildren<BoxCollider>())
            {
                string group = c.transform.parent != null ? c.transform.parent.name : "";
                if (group == "White Keys") whites.Add(c);
                else if (group == "Black Keys") blacks.Add(c);
            }

            axisUp = piano.up;
            BoxCollider c0 = whites.Find(c => c.name == "C");
            BoxCollider d0 = whites.Find(c => c.name == "D" && c.transform.parent == c0.transform.parent);
            axisRight = Vector3.ProjectOnPlane(Center(d0) - Center(c0), axisUp).normalized;
            axisBack = Vector3.Cross(axisRight, axisUp);

            whites.Sort((a, b) => Vector3.Dot(Center(a), axisRight).CompareTo(Vector3.Dot(Center(b), axisRight)));
            blacks.Sort((a, b) => Vector3.Dot(Center(a), axisRight).CompareTo(Vector3.Dot(Center(b), axisRight)));

            origin = Center(whites[0]);
            if (Vector3.Dot(Center(blacks[0]) - origin, axisBack) < 0f) axisBack = -axisBack;

            if (whites.Count != 15 || blacks.Count != 10)
                Debug.LogWarning($"[KeyboardRegions] Expected 15 white and 10 black keys, found {whites.Count} and {blacks.Count}.");

            Vector3 whiteSize = Size(whites[0]);
            Vector3 blackSize = Size(blacks[0]);
            Vector3 w0 = ToLocal(Center(whites[0]));
            Vector3 b0 = ToLocal(Center(blacks[0]));

            whiteTop = w0.y + whiteSize.y / 2f;
            blackTop = b0.y + blackSize.y / 2f;
            float keyboardFront = w0.z - whiteSize.z / 2f;
            float keyboardBack = w0.z + whiteSize.z / 2f;
            float rowSplit = b0.z - blackSize.z / 2f;
            float keyboardLeft = w0.x - whiteSize.x / 2f;
            float keyboardRight = ToLocal(Center(whites[whites.Count - 1])).x + whiteSize.x / 2f;

            keys.Clear();
            List<KeyRegion> whiteRow = MakeRow(whites, whiteSteps, 7, false, keyboardFront, rowSplit, whiteTop, whiteSize.x, keyboardLeft, keyboardRight);
            List<KeyRegion> blackRow = MakeRow(blacks, blackSteps, 5, true, rowSplit, keyboardBack, blackTop, 0f, keyboardLeft, keyboardRight);
            keys.AddRange(whiteRow);
            keys.AddRange(blackRow);
            keys.Sort((a, b) => a.note.CompareTo(b.note));
        }

        void BuildLanes()
        {
            var colliders = new List<BoxCollider>();
            foreach (BoxCollider c in piano.GetComponentsInChildren<BoxCollider>())
                if (c.transform.parent != null && c.transform.parent.name == "Lanes") colliders.Add(c);
            if (colliders.Count == 0) return;

            axisUp = piano.up;
            axisRight = piano.right;
            axisBack = piano.forward;
            colliders.Sort((a, b) => Vector3.Dot(Center(a), axisRight).CompareTo(Vector3.Dot(Center(b), axisRight)));
            origin = Center(colliders[0]);

            Vector3 size = Size(colliders[0]);
            Vector3 first = ToLocal(Center(colliders[0]));
            whiteTop = blackTop = first.y + size.y / 2f;

            keys.Clear();
            for (int i = 0; i < colliders.Count; i++)
            {
                Vector3 c = ToLocal(Center(colliders[i]));
                Vector3 s = Size(colliders[i]);
                keys.Add(new KeyRegion
                {
                    note = i,
                    key = colliders[i].transform,
                    center = c.x,
                    width = s.x,
                    far = c.z + s.z / 2f,
                    front = c.z - s.z / 2f,
                    back = c.z + s.z / 2f,
                    top = whiteTop,
                });
            }
            for (int i = 0; i < keys.Count; i++)
            {
                KeyRegion k = keys[i];
                k.lower = i > 0 ? keys[i - 1] : null;
                k.upper = i < keys.Count - 1 ? keys[i + 1] : null;
                k.left = k.lower != null ? (k.lower.center + k.center) / 2f : k.center - k.width / 2f;
                k.right = k.upper != null ? (k.center + k.upper.center) / 2f : k.center + k.width / 2f;
            }
        }

        List<KeyRegion> MakeRow(List<BoxCollider> colliders, int[] steps, int perOctave, bool black,
            float front, float back, float top, float ownWidth, float keyboardLeft, float keyboardRight)
        {
            var row = new List<KeyRegion>();
            for (int i = 0; i < colliders.Count; i++)
            {
                Vector3 c = ToLocal(Center(colliders[i]));
                Vector3 size = Size(colliders[i]);
                row.Add(new KeyRegion
                {
                    note = i / perOctave * 12 + steps[i % perOctave],
                    black = black,
                    key = colliders[i].transform,
                    center = c.x,
                    width = size.x,
                    far = c.z + size.z / 2f,
                    front = front,
                    back = back,
                    top = top,
                });
            }

            for (int i = 0; i < row.Count; i++)
            {
                KeyRegion k = row[i];
                if (i > 0)
                {
                    k.lower = row[i - 1];
                    k.left = (row[i - 1].center + k.center) / 2f;
                }
                else
                {
                    k.left = black ? keyboardLeft : k.center - ownWidth / 2f;
                }

                if (i < row.Count - 1)
                {
                    k.upper = row[i + 1];
                    k.right = (k.center + row[i + 1].center) / 2f;
                }
                else
                {
                    k.right = black ? keyboardRight : k.center + ownWidth / 2f;
                }
            }
            return row;
        }

        static Vector3 Center(BoxCollider c)
        {
            return c.transform.TransformPoint(c.center);
        }

        static Vector3 Size(BoxCollider c)
        {
            Vector3 s = Vector3.Scale(c.size, c.transform.lossyScale);
            return new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
        }

        void OnDrawGizmos()
        {
            if (keys.Count == 0) return;
            foreach (KeyRegion k in keys)
            {
                Gizmos.color = k.black ? new Color(0.3f, 0.5f, 1f) : new Color(1f, 0.8f, 0.2f);
                Vector3 a = ToWorld(new Vector3(k.left, k.top, k.front));
                Vector3 b = ToWorld(new Vector3(k.right, k.top, k.front));
                Vector3 c = ToWorld(new Vector3(k.right, k.top, k.back));
                Vector3 d = ToWorld(new Vector3(k.left, k.top, k.back));
                Gizmos.DrawLine(a, b);
                Gizmos.DrawLine(b, c);
                Gizmos.DrawLine(c, d);
                Gizmos.DrawLine(d, a);
            }
        }
    }
}
