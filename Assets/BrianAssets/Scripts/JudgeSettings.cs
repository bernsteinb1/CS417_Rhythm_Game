using System;
using System.Reflection;

namespace BrianRhythm
{
    [Serializable]
    public class JudgeSettings
    {
        public float perfectWindow = 0.05f;
        public float greatWindow = 0.1f;
        public float goodWindow = 0.2f;
        public float badWindow = 0.3f;
        public float missWindow = 0.35f;
        public float holdReleaseWindow = 0.25f;
        public float holdGrace = 0.15f;
        public float slideWindow = 0.1f;
        public float slideLaneAllowance = 0.5f;
        public float noteSpeed = 1f;
        public float tapHue = 37f;
        public float holdHue = 192f;
        public float slideHue = 280f;
        public float pressAngle = 50f;
        public float minPressSpeed = 0.4f;
        public bool neighbourLeniency = true;
        public float edgePadding = 0.05f;
        public float slideHeight = 0.07f;
        public float repressLift = 0.07f;
        public float doublePressLockout = 0.06f;

        public const int Easy = 0, Normal = 1, Hard = 2, Expert = 3, Custom = 4;
        public static readonly string[] JudgeNames = { "Easy", "Normal", "Hard", "Expert", "Custom" };

        static readonly float[][] presets =
        {
            new[] { 0.075f, 0.15f, 0.25f, 0.35f, 0.4f },
            new[] { 0.05f, 0.1f, 0.2f, 0.3f, 0.35f },
            new[] { 0.03f, 0.06f, 0.12f, 0.2f, 0.25f },
            new[] { 0.02f, 0.04f, 0.08f, 0.15f, 0.2f },
        };

        static JudgeSettings current;
        static int preset = Easy;
        static float[] customWindows;

        static SaveState Store => Game.Instance != null ? Game.Instance.ss : null;

        static string Key(FieldInfo field) => "judge." + field.Name;

        public static JudgeSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = new JudgeSettings();
                    Load();
                }
                return current;
            }
        }

        public static int Preset
        {
            get
            {
                _ = Current;
                return preset;
            }
            set
            {
                _ = Current;
                preset = value;
                ApplyPreset();
                Save();
            }
        }

        public static bool Unlocked(int judge) => judge == Easy || judge == Custom || Unlocks.IsUnlocked(JudgeNames[judge]);

        public static int PerfectMs(int judge) => (int)Math.Round(presets[judge][0] * 1000f);

        public static void ApplyPreset()
        {
            SetWindows(Current, preset == Custom ? customWindows : presets[preset]);
        }

        static float[] Windows(JudgeSettings s) => new[] { s.perfectWindow, s.greatWindow, s.goodWindow, s.badWindow, s.missWindow };

        static void SetWindows(JudgeSettings s, float[] w)
        {
            s.perfectWindow = w[0];
            s.greatWindow = w[1];
            s.goodWindow = w[2];
            s.badWindow = w[3];
            s.missWindow = w[4];
        }

        static void Load()
        {
            customWindows = Windows(current);
            SaveState store = Store;
            if (store == null) return;
            foreach (FieldInfo field in typeof(JudgeSettings).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!store.HasSetting(Key(field))) continue;
                if (field.FieldType == typeof(bool)) field.SetValue(current, store.GetBool(Key(field)));
                else field.SetValue(current, (float)store.GetDouble(Key(field)));
            }
            for (int i = 0; i < customWindows.Length; i++)
                customWindows[i] = (float)store.GetDouble("judge.custom." + i, customWindows[i]);
            current.noteSpeed = Math.Max(1f, Math.Min(3f, current.noteSpeed));
            preset = store.GetInt("judge.preset", Easy);
            if (preset < Easy || preset > Custom || !Unlocked(preset)) preset = Easy;
            ApplyPreset();
        }

        public static void Save()
        {
            float[] windows = Windows(Current);
            if (preset != Custom && !Same(windows, presets[preset])) preset = Custom;
            if (preset == Custom) customWindows = windows;

            SaveState store = Store;
            if (store == null) return;
            foreach (FieldInfo field in typeof(JudgeSettings).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object value = field.GetValue(current);
                if (value is bool b) store.SetSetting(Key(field), b);
                else store.SetSetting(Key(field), (double)(float)value);
            }
            for (int i = 0; i < customWindows.Length; i++)
                store.SetSetting("judge.custom." + i, (double)customWindows[i]);
            store.SetSetting("judge.preset", preset);
        }

        static bool Same(float[] a, float[] b)
        {
            for (int i = 0; i < a.Length; i++)
                if (Math.Abs(a[i] - b[i]) > 0.0005f) return false;
            return true;
        }
    }
}
