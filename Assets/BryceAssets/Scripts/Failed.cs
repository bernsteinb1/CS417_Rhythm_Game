using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Failed : MonoBehaviour
{
    public Button retry, mainMenu;

    void Start()
    {
        retry.onClick.AddListener(Retry);
        mainMenu.onClick.AddListener(MainMenu);
    }

    void Retry()
    {
        SceneManager.LoadScene(Game.Instance.lastLevelScene);
    }

    void MainMenu()
    {
        SceneManager.LoadScene("MainScene");
    }
}
