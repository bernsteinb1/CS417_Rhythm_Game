
using System.Collections.Generic;
using UnityEngine;

namespace BrianRhythm
{
    public class Scr_KeyHitDisplay : MonoBehaviour
    {
        public float pressDepth = 0.04f;
        public float pressSpeed = 20f;
        public float holdDuration = 0.1f;
        public float returnSpeed = 12f;

        public ParticleSystem keyPressParticles;
        public Vector3 particleOffset = new Vector3(0f, 0.08f, 0f);

        PressDetector detector;

        class KeyAnimation
        {
            public Vector3 originalPosition;
            public float amount;
            public float holdTimer;
            public bool releasing;
        }

        readonly Dictionary<Transform, KeyAnimation> keys =
            new Dictionary<Transform, KeyAnimation>();

        void Start()
        {
            detector = FindAnyObjectByType<PressDetector>();
            if (detector == null) return;

            detector.Pressed += Show;
        }

        void OnDestroy()
        {
            if (detector != null) detector.Pressed -= Show;
        }

        void Show(KeyPress press)
        {
            if (press.key == null || press.key.key == null)
                return;

            Transform keyTransform = press.key.key;

            // Spawn particles
            if (keyPressParticles != null)
            {
                ParticleSystem particles = Instantiate(
                    keyPressParticles,
                    keyTransform.position + particleOffset,
                    Quaternion.identity
                );

                particles.Play();

                Destroy(particles.gameObject, 2f);
            }

            // Remember og position
            if (!keys.ContainsKey(keyTransform))
            {
                keys[keyTransform] = new KeyAnimation
                {
                    originalPosition = keyTransform.localPosition,
                    amount = 0f
                };
            }

            // Start/extend key press
            KeyAnimation animation = keys[keyTransform];

            animation.holdTimer = holdDuration;
            animation.releasing = false;
        }

        void Update()
        {
            foreach (Transform key in new List<Transform>(keys.Keys))
            {
                if (key == null)
                {
                    keys.Remove(key);
                    continue;
                }

                KeyAnimation animation = keys[key];

                if (!animation.releasing)
                {
                    // Move key downward.
                    animation.amount = Mathf.MoveTowards(
                        animation.amount,
                        1f,
                        pressSpeed * Time.deltaTime
                    );

                    // Keep key pressed briefly.
                    if (animation.amount >= 1f)
                    {
                        animation.holdTimer -= Time.deltaTime;

                        if (animation.holdTimer <= 0f)
                            animation.releasing = true;
                    }
                }
                else
                {
                    // Return key to og position.
                    animation.amount = Mathf.MoveTowards(
                        animation.amount,
                        0f,
                        returnSpeed * Time.deltaTime
                    );
                }

                key.localPosition = animation.originalPosition + Vector3.down * pressDepth * animation.amount;

                // Stop tracking
                if (animation.releasing && animation.amount <= 0f)
                {
                    key.localPosition = animation.originalPosition;
                    keys.Remove(key);
                }
            }
        }
    }
}
