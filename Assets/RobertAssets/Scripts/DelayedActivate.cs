using System.Collections;
using UnityEngine;

namespace PianoMasters.Testing
{
    /// <summary>
    /// Switches objects on once the scene has finished its load spike, then after a delay.
    /// Use it to hold back the Level (Level + LoadSong) so the chart and music don't start
    /// while Unity is still hitching: untick the Level object in the scene, put this on any
    /// other active object, and drag the Level object into Targets.
    /// </summary>
    public class DelayedActivate : MonoBehaviour
    {
        [Tooltip("Objects to switch on. Leave them unticked (inactive) in the scene.")]
        [SerializeField] GameObject[] targets = new GameObject[0];

        [Tooltip("Frames slower than this (seconds) count as still loading.")]
        [SerializeField, Min(0.005f)] float smoothFrameTime = 0.05f;

        [Tooltip("How long frames must stay smooth before the delay starts.")]
        [SerializeField, Min(0f)] float settleSeconds = 0.5f;

        [Tooltip("Extra seconds to wait after loading has settled.")]
        [SerializeField, Min(0f)] float delaySeconds = 2f;

        IEnumerator Start()
        {
            float smoothFor = 0f;
            while (smoothFor < settleSeconds)
            {
                yield return null;
                smoothFor = Time.unscaledDeltaTime <= smoothFrameTime ? smoothFor + Time.unscaledDeltaTime : 0f;
            }

            yield return new WaitForSecondsRealtime(delaySeconds);

            foreach (GameObject t in targets)
                if (t != null) t.SetActive(true);
        }
    }
}
