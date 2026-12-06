using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class LevelResults : MonoBehaviour
{
    [SerializeField] private GameObject resultsPrefab;
    [SerializeField] private AudienceSpawner audience;
    private bool finishing;

    public static void ShowResults(LevelResults results, double score, string rank, bool passed, Action onComplete)
    {
        if (results == null)
        {
            onComplete();
            return;
        }

        if (results.finishing) return;
        results.finishing = true;
        results.StartCoroutine(results.ShowResultsAndFinish(score, rank, passed, onComplete));
    }

    private IEnumerator ShowResultsAndFinish(double score, string rank, bool passed, Action onComplete)
    {
        yield return ShowResults(score, rank, passed);
        onComplete();
    }

    public IEnumerator ShowResults(double score, string rank, bool passed)
    {
        yield return new WaitForSecondsRealtime(1f);

        Transform board = Instantiate(resultsPrefab, transform).transform;
        board.Find("Score").GetComponent<TMP_Text>().text = score.ToString("#,0.##");
        board.Find("Grade").GetComponent<TMP_Text>().text = rank;

        var properties = new MaterialPropertyBlock();
        properties.SetFloat("_SpawnTime", Time.time);
        board.Find("Blast Quad").GetComponent<Renderer>().SetPropertyBlock(properties);

        yield return new WaitForSecondsRealtime(1f);

        foreach (AudienceExpression member in audience.Audience)
        {
            if (passed)
            {
                member.ShowSmile();
                member.GetComponent<Animator>().SetTrigger("Clap");
            }
            else
                member.ShowFrown();
        }

        yield return new WaitForSecondsRealtime(2f);
    }
}
