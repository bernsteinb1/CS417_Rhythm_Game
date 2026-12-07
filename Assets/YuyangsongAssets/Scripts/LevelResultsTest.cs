using System.Collections;
using UnityEngine;

public class LevelResultsTest : MonoBehaviour
{
    [SerializeField, Min(0f)] private float testDelay = 3f;
    [SerializeField] private double testScore = 98450;
    [SerializeField] private string testRank = "S";
    [SerializeField] private bool testPass = true;
    [SerializeField, Min(0)] private int testMaxCombo = 0;
    [SerializeField, Min(0)] private bool testHighScore = true;
    [SerializeField, TextArea] private string testHits = "Perfect Hits: 0\nGreat Hits: 0\nOK Hits: 0\nBad Hits: 0\nMisses: 0";
    [SerializeField, TextArea] private string testReleases = "Perfect Releases: 0\nGreat Releases: 0\nOK Releases: 0\nBad Releases: 0\nMissed Releases: 0";

    private IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(testDelay);
        yield return GetComponent<LevelResults>().ShowResults(testScore, testRank, testHits, testReleases, testMaxCombo, testPass, testHighScore);
    }
}
