using System.Collections;
using UnityEngine;

namespace PianoMasters.Testing
{
    /// <summary>
    /// Holds objects back until the scene has finished its load spike, then switches them on.
    /// Used to delay the Level (Level + LoadSong) so the chart and music don't start while
    /// Unity is still hitching.
    ///
    /// With Find Level on, this can live in a prefab: in Awake it finds the scene's Level and
    /// switches it off before Level.Start can run, so nothing needs unticking per scene.
    /// Objects can also be listed in Targets (leave those unticked in the scene).
    /// </summary>
    public class DelayedActivate : MonoBehaviour
    {
        [Tooltip("Find the scene's Level and hold it back automatically.")]
        [SerializeField] bool findLevel = true;

        [Tooltip("Extra objects to switch on. Leave them unticked (inactive) in the scene.")]
        [SerializeField] GameObject[] targets = new GameObject[0];

        [Tooltip("Frames slower than this (seconds) count as still loading.")]
        [SerializeField, Min(0.005f)] float smoothFrameTime = 0.05f;

        [Tooltip("How long frames must stay smooth before the delay starts.")]
        [SerializeField, Min(0f)] float settleSeconds = 0.5f;

        [Tooltip("Extra seconds to wait after loading has settled.")]
        [SerializeField, Min(0f)] float delaySeconds = 1f;

        [Tooltip("Start anyway after this many seconds, even if frames never settle.")]
        [SerializeField, Min(0f)] float maxWaitSeconds = 8f;

        GameObject heldLevel;

        void Awake()
        {
            // Every Awake in the scene runs before any Start, so switching the Level off here
            // stops Level.Start (which starts the song clock) until we switch it back on.
            if (!findLevel) return;
            Level level = FindAnyObjectByType<Level>();
            if (level == null) return;
            heldLevel = level.gameObject;
            heldLevel.SetActive(false);
        }

        IEnumerator Start()
        {
            float waited = 0f;
            float smoothFor = 0f;
            while (smoothFor < settleSeconds && waited < maxWaitSeconds)
            {
                yield return null;
                float dt = Time.unscaledDeltaTime;
                waited += dt;
                smoothFor = dt <= smoothFrameTime ? smoothFor + dt : 0f;
            }

            yield return new WaitForSecondsRealtime(delaySeconds);

            if (heldLevel != null) heldLevel.SetActive(true);
            foreach (GameObject t in targets)
                if (t != null) t.SetActive(true);
        }
    }
}
