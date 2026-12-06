using System;
using UnityEngine;

namespace BrianRhythm
{
    public class HitBurst : MonoBehaviour
    {
        static readonly Color slightlyEarly = new Color(0.45f, 0.65f, 1f);
        static readonly Color veryEarly = new Color(0.2f, 0.4f, 1f);
        static readonly Color slightlyLate = new Color(1f, 0.7f, 0.35f);
        static readonly Color veryLate = new Color(1f, 0.45f, 0.1f);

        PressDetector detector;
        KeyboardRegions keyboard;
        ComboJudge judge;
        ParticleSystem bursts;
        float streamCarry;

        void Start()
        {
            detector = GetComponent<PressDetector>();
            keyboard = GetComponent<KeyboardRegions>();
            judge = GetComponent<ComboJudge>();
            detector.Pressed += OnPress;
            if (judge != null)
            {
                judge.NoteHit += Burst;
                judge.HoldReleased += ReleaseBurst;
            }
            bursts = Build();
        }

        void OnDestroy()
        {
            if (detector != null) detector.Pressed -= OnPress;
            if (judge != null)
            {
                judge.NoteHit -= Burst;
                judge.HoldReleased -= ReleaseBurst;
            }
        }

        void OnPress(KeyPress press)
        {
            if (judge == null || !judge.HasLevel) Burst(press, 0);
        }

        void Burst(KeyPress press, double offset)
        {
            JudgeSettings s = JudgeSettings.Current;
            double off = Math.Abs(offset);
            Color color;
            int count;
            float speed;
            if (off <= s.perfectWindow)
            {
                color = Color.white;
                count = 60;
                speed = 0.5f;
            }
            else if (off <= s.greatWindow)
            {
                color = offset < 0 ? slightlyEarly : slightlyLate;
                count = 45;
                speed = 0.4f;
            }
            else
            {
                color = offset < 0 ? veryEarly : veryLate;
                count = 30;
                speed = 0.3f;
            }

            EmitLine(press.key, color, count, speed, 0.02f);
        }

        void ReleaseBurst(KeyPress press, double early)
        {
            JudgeSettings s = JudgeSettings.Current;
            if (early <= 0) EmitLine(press.key, Color.white, 60, 0.5f, 0.02f);
            else if (early <= s.greatWindow) EmitLine(press.key, slightlyEarly, 45, 0.4f, 0.02f);
            else if (early <= s.badWindow) EmitLine(press.key, veryEarly, 30, 0.3f, 0.02f);
        }

        void Update()
        {
            if (judge == null || bursts == null) return;
            streamCarry += 80f * Time.deltaTime;
            int count = (int)streamCarry;
            streamCarry -= count;
            foreach (JudgeNote n in judge.Holds)
                if (n.leftAt < 0) EmitLine(n.press.key, Color.white, count, 0.3f, 0.02f);
        }

        void EmitLine(KeyRegion key, Color color, int count, float speed, float size)
        {
            Vector3 a = keyboard.ToWorld(new Vector3(key.center - key.width / 2f, key.top, key.far));
            Vector3 b = keyboard.ToWorld(new Vector3(key.center + key.width / 2f, key.top, key.far));
            Vector3 up = keyboard.ToWorld(new Vector3(0f, 1f, 0f)) - keyboard.ToWorld(Vector3.zero);
            Vector3 back = keyboard.ToWorld(new Vector3(0f, 0f, 1f)) - keyboard.ToWorld(Vector3.zero);

            var emit = new ParticleSystem.EmitParams { startColor = color, startSize = size, applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                emit.position = Vector3.Lerp(a, b, UnityEngine.Random.value);
                emit.velocity = (up + back * UnityEngine.Random.Range(-0.15f, 0.15f)) * speed * UnityEngine.Random.Range(0.5f, 1f);
                bursts.Emit(emit, 1);
            }
        }

        ParticleSystem Build()
        {
            var go = new GameObject("Hit Bursts");
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.45f;
            main.startSpeed = 0f;
            main.startSize = 0.02f;
            main.maxParticles = 600;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;

            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            ParticleSystem.SizeOverLifetimeModule shrink = system.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Sprites/Default")) { mainTexture = Dot() };

            system.Play();
            return system;
        }

        static Texture2D Dot()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x - size / 2f + 0.5f, y - size / 2f + 0.5f).magnitude / (size / 2f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d)));
                }
            texture.Apply();
            return texture;
        }
    }
}
