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
using UnityEngine.XR.Interaction.Toolkit.Utilities;

public class MovePlayer : MonoBehaviour
{
    public float floorLevel = 0f;

    IEnumerator Start()
    {
        // Wait for the new scene and XR tracking to initialize.
        yield return null;
        GameObject piano = GameObject.Find("Piano Assembly");

        if (piano != null)
        {
            Vector3 start = piano.transform.position - new Vector3(0, piano.transform.position.y, 0);
            Vector3 shift = start - piano.transform.forward * 0.4f;
            shift.y = Game.Instance.rig.Camera.transform.position.y + floorLevel;
            Game.Instance.rig.MoveCameraToWorldLocation(shift);
        }
        else
        {
            Game.Instance.rig.MoveCameraToWorldLocation(new(0, Game.Instance.rig.Camera.transform.position.y + floorLevel, 0));
        }


        // Transform rig = Game.Instance.rig.transform;

        // Camera headsetCamera = rig.GetComponentInChildren<Camera>();

        // Vector3 offset = targetLocation - headsetCamera.transform.position;
        // offset.y = 0;

        // rig.position += offset;
    }
}


