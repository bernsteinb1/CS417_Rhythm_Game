using UnityEngine;
using System.Collections;

public class Scr_SolarBlast : MonoBehaviour
{
    public float scrollSpeed = 1f;
    public float blastDuration = 1.5f;

    private Renderer rend;
    private Material materialInstance;

    void Awake()
    {
        rend = GetComponent<Renderer>();
        materialInstance = rend.material;
    }

    void Start()
    {
        StartCoroutine(Blast());
    }

    IEnumerator Blast()
    {
        float elapsed = 0f;

        while (elapsed < blastDuration)
        {
            float offset = elapsed * scrollSpeed;

            materialInstance.mainTextureOffset =
                new Vector2(offset, offset);

            elapsed += Time.deltaTime;

            yield return null;
        }
    }
}
