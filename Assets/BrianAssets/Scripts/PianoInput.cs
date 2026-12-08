using System.Collections.Generic;
using UnityEngine;

namespace BrianRhythm
{
    [RequireComponent(typeof(PressDetector))]
    public class PianoInput : MonoBehaviour
    {
        PressDetector detector;
        Piano piano;
        readonly List<(Transform hand, int note)> sounding = new List<(Transform, int)>();

        void Start()
        {
            detector = GetComponent<PressDetector>();
            piano = FindPiano(transform);
            detector.Pressed += OnPressed;
            detector.Swept += OnSwept;
        }

        public static Piano FindPiano(Transform from)
        {
            Piano own = from.root.GetComponentInChildren<Piano>();
            return own != null ? own : FindAnyObjectByType<Piano>(FindObjectsInactive.Include);
        }

        void OnDestroy()
        {
            if (detector == null) return;
            detector.Pressed -= OnPressed;
            detector.Swept -= OnSwept;
        }

        void OnPressed(KeyPress press)
        {
            if (GetComponent<KeyboardRegions>().lanes) return;
            if (piano == null || press.key.note >= piano.keys.Length) return;
            piano.keys[press.key.note].Hit(press);
            sounding.Add((press.hand, press.key.note));
        }

        void OnSwept(Transform hand, KeyRegion key)
        {
            if (GetComponent<KeyboardRegions>().lanes) return;
            if (piano == null) return;
            piano.Play(key.note, hand);
            sounding.Add((hand, key.note));
        }

        void Update()
        {
            if (piano == null) return;
            for (int i = sounding.Count - 1; i >= 0; i--)
            {
                (Transform hand, int note) = sounding[i];
                KeyRegion under = detector.KeyUnder(hand);
                if (under != null && under.note == note) continue;
                piano.keys[note].Release(hand);
                sounding.RemoveAt(i);
            }
        }
    }
}
