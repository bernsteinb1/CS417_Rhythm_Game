using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PopUp : MonoBehaviour
{
    // Set these in the inspector on the single PopUp in the scene
    public InputActionReference close;
    public TextMeshProUGUI text;
    [Tooltip("Seconds after opening during which the close input is ignored")]
    public float closeDelay = 0.5f;

    static PopUp instance;
    float openedAt;

    // Finds the PopUp even if its GameObject starts inactive (Awake wouldn't run in that case)
    static PopUp Instance
    {
        get
        {
            if (instance == null)
                instance = FindAnyObjectByType<PopUp>(FindObjectsInactive.Include);
            return instance;
        }
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning("Multiple PopUps in scene; only one will be used.");
            return;
        }
        instance = this;
        Instance.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void OnEnable()
    {
        close.action.performed += CloseMenu;
    }

    void OnDisable()
    {
        close.action.performed -= CloseMenu;
    }

    public static void LoadMenu(string t)
    {
        Instance.close.action.Enable();
        Instance.gameObject.SetActive(true);
        Instance.text.text = t;
        Instance.openedAt = Time.unscaledTime;
    }

    public static void CloseMenu()
    {
        Instance.gameObject.SetActive(false);
        // Instance.close.action.Disable();
    }

    static void CloseMenu(InputAction.CallbackContext ctx)
    {
        // Ignore presses right after opening so the player doesn't dismiss it by accident
        if (Time.unscaledTime - Instance.openedAt < Instance.closeDelay)
            return;
        CloseMenu();
    }

    public static bool IsOpen()
    {
        return Instance != null && Instance.gameObject.activeInHierarchy;
    }
}
