using UnityEngine;
using UnityEngine.SceneManagement;

public class ButtonResponse : MonoBehaviour
{
    public void LoadScene(string scene) => SceneManager.LoadScene(scene);

    public void Quit() {
        // this is for if we are not in a level; just fully close the app
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif

        // TODO react differently when in a level
    }
}
