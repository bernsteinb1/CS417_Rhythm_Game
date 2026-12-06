using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    public InputActionReference menuButton;
    public Button resume, restart, quit;
    // double pauseStart;
    
    void Awake()
    {
        gameObject.SetActive(false);
        menuButton.action.Enable();
        menuButton.action.performed += OpenMenu;
        resume.onClick.AddListener(() => CloseMenu(new InputAction.CallbackContext()));
        restart.onClick.AddListener(RestartLevel);
        quit.onClick.AddListener(Quit);
    }

    void OpenMenu(InputAction.CallbackContext ctx)
    {
        menuButton.action.performed -= OpenMenu;
        menuButton.action.performed += CloseMenu;
        // pauseStart = AudioSettings.dspTime;
        gameObject.SetActive(true);
    }

    private void CloseMenu(InputAction.CallbackContext context)
    {
        menuButton.action.performed += OpenMenu;
        menuButton.action.performed -= CloseMenu;
        // double pauseDuration = AudioSettings.dspTime - pauseStart;
        gameObject.SetActive(false);
        // Game.Instance.GetLevel().ResetStartTime(pauseDuration);
    }

    void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void Quit()
    {
        Game.Instance.SetLevel(null);
        SceneManager.LoadScene("MainScene");
    }

    void OnDestroy()
    {
        menuButton.action.performed -= OpenMenu;
        menuButton.action.performed -= CloseMenu;
    }
}
