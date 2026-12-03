using UnityEngine;

public class MovePlayer : MonoBehaviour
{
    public Vector3 targetLocation;

    void Awake()
    {
        Game.Instance.rig.transform.position = targetLocation;
    }
}
