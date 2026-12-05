using System.Collections.Generic;
using UnityEngine;

namespace BrianRhythm
{
    public class KeyHitDisplay : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color pressedColor = new Color(0.55f, 0.7f, 0.95f);

        public float pressDepth = 0.015f;
        public float returnSpeed = 8f;

        PressDetector detector;
        MaterialPropertyBlock block;
        readonly Dictionary<Renderer, float> glow = new Dictionary<Renderer, float>();
        readonly Dictionary<Transform, Transform> markers = new Dictionary<Transform, Transform>();

        readonly Dictionary<Transform, Vector3> originalPositions = new Dictionary<Transform, Vector3>();
        readonly Dictionary<Transform, float> keyPressAmount = new Dictionary<Transform, float>();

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

            if (press.key != null && press.key.key != null)
            {
                Transform keyTransform = press.key.key;

                if (!originalPositions.ContainsKey(keyTransform))
                    originalPositions[keyTransform] = keyTransform.localPosition;

                keyPressAmount[keyTransform] = 1f;
            }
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

            foreach (Transform key in new List<Transform>(keyPressAmount.Keys))
            {
                if (key == null)
                {
                    keyPressAmount.Remove(key);
                    continue;
                }

                float amount = Mathf.MoveTowards(
                    keyPressAmount[key],
                    0f,
                    returnSpeed * Time.deltaTime
                );

                keyPressAmount[key] = amount;

                Vector3 originalPosition = originalPositions[key];

                key.localPosition = originalPosition + Vector3.down * pressDepth * amount;

                if (amount <= 0f)
                {
                    key.localPosition = originalPosition;
                    keyPressAmount.Remove(key);
                }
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
