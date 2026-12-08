using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BrianRhythm
{
    public class PracticeOptions : MonoBehaviour
    {
        PressDetector detector;
        KeyboardRegions keyboard;
        OptionsWall wall;
        PreviewLines lines;
        float changedAt = -1f;
        float confirmUntil = -1f;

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

                new OptionGroup("Timing", S)
                    .Slider("Perfect window",       nameof(S.perfectWindow),      10,   150,  "ms")
                    .Slider("Great window",         nameof(S.greatWindow),        20,   200,  "ms")
                    .Slider("Good window",          nameof(S.goodWindow),         30,   300,  "ms")
                    .Slider("Bad window",           nameof(S.badWindow),          40,   400,  "ms")
                    .Slider("Miss window",          nameof(S.missWindow),         50,   500,  "ms"),

                new OptionGroup("Holds & slides", S)
                    .Slider("Slide / hold height",  nameof(S.slideHeight),        2,    15,   "cm",  ShowZone)
                    .Slider("Hold release window",  nameof(S.holdReleaseWindow),  0,    500,  "ms")
                    .Slider("Hold grace",           nameof(S.holdGrace),          0,    300,  "ms")
                    .Slider("Slide window",         nameof(S.slideWindow),        20,   300,  "ms")
                    .Slider("Slide lane allowance", nameof(S.slideLaneAllowance), 0,    1,    "lane"),

                new OptionGroup("Repeats", S)
                    .Slider("Re-press lift",        nameof(S.repressLift),        1,    15,   "cm",  ShowLift)
                    .Slider("Double-press lockout", nameof(S.doublePressLockout), 0,    200,  "ms",  live: () => detector.lastRepeat),

                new OptionGroup("Notes", S)
                    .Slider("Note speed",           nameof(S.noteSpeed),          1,    3,    "×")
                    .Slider("Tap colour",   0, 360, () => S.tapHue,   v => S.tapHue = v,   Hue)
                    .Slider("Hold colour",  0, 360, () => S.holdHue,  v => S.holdHue = v,  Hue)
                    .Slider("Slide colour", 0, 360, () => S.slideHue, v => S.slideHue = v, Hue),

                new OptionGroup("Practice room")
                    .Button("Reset to defaults",    ResetSettings)
                    .Button("Reset unlocks",        ResetUnlocks, () => Time.time < confirmUntil ? "Click again to reset" : "Reset unlocks")
                    .Button("Back to main menu",    () => SceneManager.LoadScene("MainScene")),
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

        static string Hue(float v) => $"<color=#{ColorUtility.ToHtmlStringRGB(NoteColors.Of(v, 0.8f))}>{v:0}°</color>";

        void OnDestroy()
        {
            if (changedAt >= 0f) JudgeSettings.Save();
        }

        void ResetUnlocks()
        {
            if (Time.time < confirmUntil)
            {
                Unlocks.ResetAll();
                confirmUntil = -1f;
            }
            else confirmUntil = Time.time + 3f;
        }

        void ResetSettings()
        {
            var defaults = new JudgeSettings();
            foreach (FieldInfo field in typeof(JudgeSettings).GetFields(BindingFlags.Public | BindingFlags.Instance))
                field.SetValue(S, field.GetValue(defaults));
            if (JudgeSettings.Preset != JudgeSettings.Custom) JudgeSettings.ApplyPreset();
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
