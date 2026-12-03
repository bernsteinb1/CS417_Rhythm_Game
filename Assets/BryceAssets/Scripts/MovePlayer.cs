/*using UnityEngine;

public class MovePlayer : MonoBehaviour
{
    public Vector3 targetLocation;

    void Awake()
    {
        Game.Instance.rig.transform.position = targetLocation;
    }
}*/


using System.Collections;
using UnityEngine;

public class MovePlayer : MonoBehaviour
{
    public Vector3 targetLocation;

    IEnumerator Start()
    {
        // Wait for the new scene and XR tracking to initialize.
        yield return null;

        Transform rig = Game.Instance.rig.transform;

        Camera headsetCamera = rig.GetComponentInChildren<Camera>();

        Vector3 offset = targetLocation - headsetCamera.transform.position;
        offset.y = 0;

        rig.position += offset;
    }
}


