using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrianRhythm
{
    [RequireComponent(typeof(KeyboardRegions))]
    public class PressDetector : MonoBehaviour
    {
        public JudgeSettings settings => JudgeSettings.Current;
        public Vector3 tipOffset = new Vector3(0f, 0f, 0.06f);
        public List<Transform> hands = new List<Transform>();

        public event Action<KeyPress> Pressed;
        public event Action<Transform, KeyRegion> Swept;

        public KeyRegion lastKey { get; private set; }
        public float lastSpeed, lastAngle, lastRepeat;

        class HandState
        {
            public Vector3 last;
            public KeyRegion over;
            public bool armed = true;
            public float liftTo;
        }

        KeyboardRegions keyboard;
        readonly Dictionary<Transform, HandState> states = new Dictionary<Transform, HandState>();
        readonly Dictionary<KeyRegion, double> lastPress = new Dictionary<KeyRegion, double>();
        double lastTime;

        void Start()
        {
            keyboard = GetComponent<KeyboardRegions>();
        }

        public Vector3 TipOf(Transform hand)
        {
            return hand.TransformPoint(tipOffset);
        }

        public List<KeyRegion> Span(KeyRegion key)
        {
            var span = new List<KeyRegion> { key };
            if (settings.neighbourLeniency && !keyboard.lanes)
            {
                if (key.lower != null) span.Add(key.lower);
                if (key.upper != null) span.Add(key.upper);
            }
            return span;
        }

        public KeyRegion KeyUnder(Transform hand)
        {
            return Over(keyboard.ToLocal(TipOf(hand)));
        }

        KeyRegion Over(Vector3 p)
        {
            KeyRegion key = keyboard.RegionAt(p, settings.edgePadding);
            if (key == null || p.y > key.top + settings.slideHeight || p.y < key.top - settings.slideHeight) return null;
            return key;
        }

        public bool IsOver(Transform hand, int note)
        {
            KeyRegion key = KeyUnder(hand);
            return key != null && Span(key).Exists(k => k.note == note);
        }

        public bool IsNear(Transform hand, int note, float lanes)
        {
            KeyRegion key = keyboard.Note(note);
            if (key == null) return false;
            Vector3 p = keyboard.ToLocal(TipOf(hand));
            float reach = (key.right - key.left) * lanes;
            return p.x >= key.left - reach && p.x <= key.right + reach
                && p.z >= key.front - settings.edgePadding && p.z <= key.back + settings.edgePadding
                && p.y >= key.top - settings.slideHeight && p.y <= key.top + settings.slideHeight;
        }

        public bool Lanes => keyboard != null && keyboard.lanes;

        void Update()
        {
            if (keyboard == null || keyboard.keys.Count == 0) return;
            if (hands.Count == 0) FindHands();

            double now = Time.timeAsDouble;
            foreach (Transform hand in hands)
            {
                Vector3 p = keyboard.ToLocal(TipOf(hand));
                if (!states.TryGetValue(hand, out HandState state))
                {
                    states[hand] = new HandState { last = p };
                    continue;
                }

                if (!state.armed && p.y > state.liftTo) state.armed = true;
                if (!TryPress(hand, state, state.last, p, keyboard.blackTop, true, now))
                    TryPress(hand, state, state.last, p, keyboard.whiteTop, false, now);
                CheckSweep(hand, state, p, now);
                state.last = p;
            }
            lastTime = now;
        }

        void CheckSweep(Transform hand, HandState state, Vector3 p, double now)
        {
            KeyRegion over = Over(p);
            double dt = now - lastTime;
            if (over != null && state.over != null && over != state.over && over.black == state.over.black && dt > 0.0)
            {
                Vector3 v = (p - state.last) / (float)dt;
                float sideways = Mathf.Sqrt(v.x * v.x + v.z * v.z);
                if (sideways >= settings.minPressSpeed && Mathf.Abs(v.y) < sideways)
                {
                    bool up = over.center > state.over.center;
                    KeyRegion k = state.over;
                    for (int i = 0; i < 4 && k != over && k != null; i++)
                    {
                        k = up ? k.upper : k.lower;
                        if (k != null) Swept?.Invoke(hand, k);
                    }
                }
            }
            state.over = over;
        }

        bool TryPress(Transform hand, HandState state, Vector3 a, Vector3 b, float top, bool black, double now)
        {
            if (a.y <= top || b.y > top) return false;

            float t = (a.y - top) / (a.y - b.y);
            Vector3 crossing = Vector3.Lerp(a, b, t);
            KeyRegion key = keyboard.RegionAt(crossing, settings.edgePadding);
            if (key == null || key.black != black) return false;

            lastKey = key;
            if (!state.armed) return true;
            state.armed = false;
            state.liftTo = key.top + settings.repressLift;

            double dt = now - lastTime;
            if (dt <= 0.0) return true;
            double time = lastTime + t * dt;

            Vector3 velocity = (b - a) / (float)dt;
            float speed = velocity.magnitude;
            float angle = Vector3.Angle(velocity, Vector3.down);
            lastSpeed = speed;
            lastAngle = angle;

            bool repeated = lastPress.TryGetValue(key, out double previous);
            if (repeated) lastRepeat = (float)(time - previous);

            if (speed < settings.minPressSpeed) return true;
            if (angle > settings.pressAngle) return true;
            if (repeated && time - previous < settings.doublePressLockout) return true;
            lastPress[key] = time;

            Pressed?.Invoke(new KeyPress
            {
                hand = hand,
                key = key,
                candidates = Span(key),
                time = time,
                point = keyboard.ToWorld(crossing),
                speed = speed,
                angle = angle,
                offset = crossing.x - key.center,
            });
            return true;
        }

        void FindHands()
        {
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t.name == "Left Controller" || t.name == "Right Controller")
                    hands.Add(t);
        }

        public static string KeyName(int note)
        {
            string[] names = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };
            return names[note % 12] + (note / 12 + 3);
        }
    }
}
