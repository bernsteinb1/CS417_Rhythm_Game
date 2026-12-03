using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace BrianRhythm
{
    public class PracticeOptions : MonoBehaviour
    {
        PressDetector detector;
        KeyboardRegions keyboard;
        OptionsWall wall;
        PreviewLines lines;
        float changedAt = -1f;

        JudgeSettings S => JudgeSettings.Current;

        void Start()
        {
            detector = FindAnyObjectByType<PressDetector>();
            keyboard = detector.GetComponent<KeyboardRegions>();
            wall = FindAnyObjectByType<OptionsWall>();
            lines = new PreviewLines(transform);

            var groups = new List<OptionGroup>
            {
                new OptionGroup("Hitting", S)
                    .Slider("Press angle",          nameof(S.pressAngle),         10,   90,   "°",   ShowAngle)
                    .Slider("Minimum press speed",  nameof(S.minPressSpeed),      0.1f, 1.5f, "m/s", live: () => detector.lastSpeed)
                    .Slider("Edge padding",         nameof(S.edgePadding),        0,    15,   "cm",  ShowPadding)
                    .Toggle("Neighbour leniency",   nameof(S.neighbourLeniency)),

                new OptionGroup("Repeats & holds", S)
                    .Slider("Re-press lift",        nameof(S.repressLift),        1,    15,   "cm",  ShowLift)
                    .Slider("Double-press lockout", nameof(S.doublePressLockout), 0,    200,  "ms",  live: () => detector.lastRepeat)
                    .Slider("Slide / hold height",  nameof(S.slideHeight),        2,    15,   "cm",  ShowZone)
                    .Button("Reset to defaults",    ResetSettings),
            };

            if (wall == null) return;
            wall.Build(groups);
            wall.Changed += () => changedAt = Time.time;
        }

        void Update()
        {
            if (changedAt >= 0f && Time.time - changedAt > 0.5f)
            {
                JudgeSettings.Save();
                changedAt = -1f;
            }

            lines.Begin();
            if (wall != null) wall.Selected?.preview?.Invoke(lines);
            lines.End();
        }

        void ResetSettings()
        {
            var defaults = new JudgeSettings();
            foreach (FieldInfo field in typeof(JudgeSettings).GetFields())
                field.SetValue(S, field.GetValue(defaults));
        }

        KeyRegion Target => detector.lastKey ?? keyboard.Note(12);

        Vector3 W(float x, float y, float z) => keyboard.ToWorld(new Vector3(x, y, z));

        void Rect(KeyRegion k, float y)
        {
            lines.Loop(W(k.left, y, k.front), W(k.right, y, k.front), W(k.right, y, k.back), W(k.left, y, k.back));
        }

        void ShowAngle(PreviewLines l)
        {
            KeyRegion k = Target;
            Vector3 c = new Vector3(k.center, k.top, (k.front + k.back) / 2f);
            float a = S.pressAngle * Mathf.Deg2Rad;
            const float length = 0.15f;
            var tips = new Vector3[4];
            Vector3[] directions = { Vector3.right, Vector3.forward, Vector3.left, Vector3.back };
            for (int i = 0; i < 4; i++)
            {
                tips[i] = keyboard.ToWorld(c + (directions[i] * Mathf.Sin(a) + Vector3.up * Mathf.Cos(a)) * length);
                l.Line(keyboard.ToWorld(c), tips[i]);
            }
            l.Loop(tips);
        }

        void ShowPadding(PreviewLines l)
        {
            float left = float.MaxValue, right = float.MinValue, front = float.MaxValue, back = float.MinValue;
            foreach (KeyRegion k in keyboard.keys)
            {
                left = Mathf.Min(left, k.left);
                right = Mathf.Max(right, k.right);
                front = Mathf.Min(front, k.front);
                back = Mathf.Max(back, k.back);
            }
            float p = S.edgePadding;
            float y = keyboard.whiteTop;
            l.Loop(W(left - p, y, front - p), W(right + p, y, front - p), W(right + p, y, back + p), W(left - p, y, back + p));
        }

        void ShowLift(PreviewLines l)
        {
            KeyRegion k = Target;
            Rect(k, k.top + S.repressLift);
            float z = (k.front + k.back) / 2f;
            l.Line(W(k.center, k.top, z), W(k.center, k.top + S.repressLift, z));
        }

        void ShowZone(PreviewLines l)
        {
            KeyRegion k = Target;
            float low = k.top - S.slideHeight, high = k.top + S.slideHeight;
            Rect(k, low);
            Rect(k, high);
            l.Line(W(k.left, low, k.front), W(k.left, high, k.front));
            l.Line(W(k.right, low, k.front), W(k.right, high, k.front));
            l.Line(W(k.right, low, k.back), W(k.right, high, k.back));
            l.Line(W(k.left, low, k.back), W(k.left, high, k.back));
        }
    }
}
