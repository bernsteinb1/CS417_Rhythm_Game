using System.Collections;
using UnityEngine;

public class LevelResultsTest : MonoBehaviour
{
    [SerializeField, Min(0f)] private float testDelay = 3f;
    [SerializeField] private double testScore = 98450;
    [SerializeField] private string testRank = "S";
    [SerializeField] private bool testPass = true;

    private IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(testDelay);
        yield return GetComponent<LevelResults>().ShowResults(testScore, testRank, testPass);
    }
}
