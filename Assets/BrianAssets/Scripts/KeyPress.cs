using System.Collections.Generic;
using UnityEngine;

namespace BrianRhythm
{
    public class KeyPress
    {
        public Transform hand;
        public KeyRegion key;
        public List<KeyRegion> candidates;
        public double time;
        public Vector3 point;
        public float speed;
        public float angle;
        public float offset;
    }
}
