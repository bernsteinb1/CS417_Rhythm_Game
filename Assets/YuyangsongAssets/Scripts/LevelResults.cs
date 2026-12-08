using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

public class LevelResults : MonoBehaviour
{
    [SerializeField] private GameObject resultsPrefab;
    [SerializeField] private AudienceSpawner audience;
    private bool finishing;
    private IDisposable anyButtonListener;

    public static void ShowResults(LevelResults results, double score, string rank, string hits, string releases, int maxCombo, bool passed, bool highScore, Action onComplete)
    {
        if (results == null)
        {
            onComplete();
            return;
        }

        if (results.finishing) return;
        results.finishing = true;
        results.StartCoroutine(results.ShowResultsAndFinish(score, rank, hits, releases, maxCombo, passed, highScore, onComplete));
    }

    private IEnumerator ShowResultsAndFinish(double score, string rank, string hits, string releases, int maxCombo, bool passed, bool highScore, Action onComplete)
    {
        yield return ShowResults(score, rank, hits, releases, maxCombo, passed, highScore);
        onComplete();
    }

    public IEnumerator ShowResults(double score, string rank, string hits, string releases, int maxCombo, bool passed, bool highScore)
    {
        yield return new WaitForSecondsRealtime(1f);

        Transform board = Instantiate(resultsPrefab, transform).transform;
        board.Find("Score").GetComponent<TMP_Text>().text = score.ToString("#,0.##");
        board.Find("Grade").GetComponent<TMP_Text>().text = rank;
        board.Find("Hits").GetComponent<TMP_Text>().text = hits;
        board.Find("Releases").GetComponent<TMP_Text>().text = releases;
        board.Find("Combo").GetComponent<TMP_Text>().SetText("Max Combo: {0}", maxCombo);
        if (passed) board.Find("Completed").GetComponent<AudioSource>().Play();
        if (highScore) board.Find("High Score").GetComponent<AudioSource>().PlayScheduled(AudioSettings.dspTime + 1.0);

        var properties = new MaterialPropertyBlock();
        properties.SetFloat("_SpawnTime", Time.time);
        board.Find("Blast Quad").GetComponent<Renderer>().SetPropertyBlock(properties);

        yield return new WaitForSecondsRealtime(1f);

        if (audience != null) foreach (AudienceExpression member in audience.Audience)
        {
            if (passed)
            {
                member.ShowSmile();
                member.GetComponent<Animator>().SetTrigger("Clap");
            }
            else
                member.ShowFrown();
        }

        yield return WaitForContinue();
    }

    // Waits until any real button on any device (controller, keyboard, gamepad, ...) is pressed.
    private IEnumerator WaitForContinue()
    {
        bool pressed = false;
        anyButtonListener = InputSystem.onAnyButtonPress
            .Where(IsRealPress)
            .CallOnce(control =>
            {
                Debug.Log($"LevelResults: continuing after press on {control.path}", this);
                pressed = true;
            });
        while (!pressed)
            yield return null;
        anyButtonListener = null;
    }

    // XR devices report some sensors as buttons that change without the player pressing anything:
    // capacitive touch (finger resting on the trigger/thumbstick), tracking state, and headset presence.
    private static bool IsRealPress(InputControl control)
    {
        string name = control.name.ToLowerInvariant();
        return !name.Contains("touch")
            && !name.Contains("tracked")
            && !name.Contains("presence");
    }

    void OnDestroy()
    {
        // Stop listening if the scene unloads while the results screen is still waiting.
        anyButtonListener?.Dispose();
    }
}
