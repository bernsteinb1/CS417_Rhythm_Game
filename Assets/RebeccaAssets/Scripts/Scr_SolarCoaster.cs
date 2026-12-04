using UnityEngine;

public class Scr_SolarCoaster : MonoBehaviour
{
    public float scrollSpeed = 1f;

    private Renderer rend;
    private Vector2 offset;

    void Start()
    {
        rend = GetComponent<Renderer>();
    }

    void Update()
    {
        offset.x += scrollSpeed * Time.deltaTime;

        rend.material.mainTextureOffset = offset;
    }
}
