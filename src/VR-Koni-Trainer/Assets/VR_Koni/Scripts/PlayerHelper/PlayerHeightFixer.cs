using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace VR_Koni.PlayerHelper
{
    public class PlayerHeightFixer : MonoBehaviour
    {
        [SerializeField] private XROrigin xrOrigin;
        [SerializeField] private GameObject cameraOffset;
        [SerializeField] private Camera playerCamera;

        void OnPreRender()
        {
            xrOrigin.CameraYOffset -= playerCamera.transform.localPosition.y;
            cameraOffset.transform.position = new Vector3(cameraOffset.transform.position.x,
                                                          xrOrigin.CameraYOffset,
                                                          cameraOffset.transform.position.z);
            enabled = false;

        }
    }
}
