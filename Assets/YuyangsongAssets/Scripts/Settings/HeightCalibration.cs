using Unity.XR.CoreUtils;
using UnityEngine;

public class HeightCalibration : MonoBehaviour
{
    [SerializeField] private Transform targetEyeHeight;

    public void Calibrate()
    {
        Camera head = Camera.main;
        XROrigin rig = head != null ? head.GetComponentInParent<XROrigin>() : null;
        if (rig == null || rig.Origin == null || targetEyeHeight == null
            || rig.CameraFloorOffsetObject == null || rig.CameraFloorOffsetObject == rig.Origin)
        {
            Debug.LogWarning("Height calibration needs an XR camera, a camera offset, and a target eye height.", this);
            return;
        }

        float offset = targetEyeHeight.localPosition.y - rig.CameraInOriginSpaceHeight;
        rig.CameraFloorOffsetObject.transform.localPosition += Vector3.up * offset;
        if (Game.Instance != null) Game.Instance.ss.SetSetting("eyeOffset", (double)rig.CameraFloorOffsetObject.transform.localPosition.y);
    }
}
