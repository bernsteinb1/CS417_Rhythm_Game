using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace BrianRhythm
{
    public class Option
    {
        public string label;
        public float min, max;
        public bool toggle;
        public Func<float> get;
        public Action<float> set;
        public Func<float, string> format;
        public Action press;
        public Func<string> liveLabel;
        public Action<PreviewLines> preview;
    }

    public class OptionGroup
    {
        public string title;
        public readonly List<Option> options = new List<Option>();
        readonly object settings;

        public OptionGroup(string title, object settings = null)
        {
            this.title = title;
            this.settings = settings;
        }

        public OptionGroup Slider(string label, string setting, float min, float max, string unit, Action<PreviewLines> preview = null, Func<float> live = null)
        {
            FieldInfo field = settings.GetType().GetField(setting);
            float scale = unit == "cm" ? 100f : unit == "ms" ? 1000f : 1f;
            return Slider(label, min, max,
                () => (float)field.GetValue(settings) * scale,
                v => field.SetValue(settings, v / scale),
                v => $"{v:0.##} {unit}" + (live != null ? $"   last {live() * scale:0.##}" : ""),
                preview);
        }

        public OptionGroup Toggle(string label, string setting, Action<PreviewLines> preview = null)
        {
            FieldInfo field = settings.GetType().GetField(setting);
            return Toggle(label, () => (bool)field.GetValue(settings), v => field.SetValue(settings, v), preview);
        }

        public OptionGroup Slider(string label, float min, float max, Func<float> get, Action<float> set, Func<float, string> format, Action<PreviewLines> preview = null)
        {
            options.Add(new Option { label = label, min = min, max = max, get = get, set = set, format = format, preview = preview });
            return this;
        }

        public OptionGroup Toggle(string label, Func<bool> get, Action<bool> set, Action<PreviewLines> preview = null)
        {
            options.Add(new Option { label = label, toggle = true, get = () => get() ? 1f : 0f, set = v => set(v > 0.5f), preview = preview });
            return this;
        }

        public OptionGroup Button(string label, Action press, Func<string> liveLabel = null)
        {
            options.Add(new Option { label = label, press = press, liveLabel = liveLabel });
            return this;
        }
    }

    public class PreviewLines
    {
        readonly Transform parent;
        readonly Material material;
        readonly List<LineRenderer> lines = new List<LineRenderer>();
        int used;

        public PreviewLines(Transform parent)
        {
            this.parent = parent;
            material = new Material(Shader.Find("Sprites/Default"));
        }

        public void Begin()
        {
            used = 0;
        }

        public void Line(params Vector3[] points)
        {
            Draw(points, false);
        }

        public void Loop(params Vector3[] points)
        {
            Draw(points, true);
        }

        public void End()
        {
            for (int i = used; i < lines.Count; i++) lines[i].enabled = false;
        }

        void Draw(Vector3[] points, bool loop)
        {
            if (used == lines.Count)
            {
                var go = new GameObject("Preview Line");
                go.transform.SetParent(parent, false);
                LineRenderer lr = go.AddComponent<LineRenderer>();
                lr.material = material;
                lr.widthMultiplier = 0.003f;
                lr.startColor = lr.endColor = new Color(1f, 1f, 1f, 0.75f);
                lr.useWorldSpace = true;
                lines.Add(lr);
            }
            LineRenderer line = lines[used++];
            line.enabled = true;
            line.loop = loop;
            line.positionCount = points.Length;
            line.SetPositions(points);
        }
    }
}
