using System.Collections.Generic;
using UnityEngine;

namespace BrianRhythm
{
    public class KeyHitDisplay : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color pressedColor = new Color(0.55f, 0.7f, 0.95f);

        PressDetector detector;
        MaterialPropertyBlock block;
        readonly Dictionary<Renderer, float> glow = new Dictionary<Renderer, float>();
        readonly Dictionary<Transform, Transform> markers = new Dictionary<Transform, Transform>();

        void Start()
        {
            detector = FindAnyObjectByType<PressDetector>();
            if (detector == null) return;
            detector.Pressed += Show;
            detector.Swept += ShowSweep;
            block = new MaterialPropertyBlock();
        }

        void OnDestroy()
        {
            if (detector != null)
            {
                detector.Pressed -= Show;
                detector.Swept -= ShowSweep;
            }
        }

        void ShowSweep(Transform hand, KeyRegion key)
        {
            glow[key.key.GetComponent<Renderer>()] = 0.6f;
        }

        void Show(KeyPress press)
        {
            foreach (KeyRegion k in press.candidates)
                glow[k.key.GetComponent<Renderer>()] = k == press.key ? 1f : 0.45f;
        }

        void Update()
        {
            if (detector == null) return;
            foreach (Renderer r in new List<Renderer>(glow.Keys))
            {
                float amount = glow[r] - Time.deltaTime / 0.4f;
                if (amount <= 0f)
                {
                    glow.Remove(r);
                    r.SetPropertyBlock(null);
                    continue;
                }
                glow[r] = amount;
                Color baseColor = r.sharedMaterial.HasProperty(BaseColor) ? r.sharedMaterial.GetColor(BaseColor) : Color.white;
                block.SetColor(BaseColor, Color.Lerp(baseColor, pressedColor, amount));
                r.SetPropertyBlock(block);
            }

            foreach (Transform hand in detector.hands)
            {
                if (!markers.TryGetValue(hand, out Transform marker))
                {
                    GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(sphere.GetComponent<Collider>());
                    sphere.transform.localScale = Vector3.one * 0.015f;
                    marker = sphere.transform;
                    markers[hand] = marker;
                }
                marker.position = detector.TipOf(hand);
            }
        }
    }
}
