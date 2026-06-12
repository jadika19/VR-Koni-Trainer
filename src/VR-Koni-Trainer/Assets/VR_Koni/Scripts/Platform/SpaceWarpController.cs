using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace VR_Koni.Misc
{
    [RequireComponent(typeof(Camera))]
    public class SpaceWarpController : MonoBehaviour
    {
        // The SpaceWarpFeature object that corresponds to the
        // feature "Application SpaceWarp" in:
        // "Project Settings -> XR Plug-in Management -> OpenXR"
        private SpaceWarpFeature m_SpaceWarpFeature = null;

        // true if "Application SpaceWarp" feature is enabled
        // in Project Settings
        private bool m_SpaceWarpFeatureEnabled = false;

        // the camera attached to this GameObject
        private Camera m_Camera;
        
        void Awake()
        {
            m_Camera = GetComponent<Camera>();
            if (m_Camera == null)
            {
                Debug.LogError("SpaceWarpController requires a Camera component.");
            }
        }
        void Start()
        {
            // SpaceWarp is an OpenXR-only feature. If tablet we dont need this
            XRManagerSettings xrManager = XRGeneralSettings.Instance != null
                ? XRGeneralSettings.Instance.Manager
                : null;
            if (xrManager == null || xrManager.activeLoader == null)
            {
                enabled = false;
                return;
            }

            // Turn on SpaceWarp when scene loads if it is
            // enabled in Project Settings
            m_SpaceWarpFeature =
                OpenXRSettings.Instance.GetFeature<SpaceWarpFeature>();
            if (m_SpaceWarpFeature != null)
                m_SpaceWarpFeatureEnabled = m_SpaceWarpFeature.enabled;

            SpaceWarpFeature.SetSpaceWarp(m_SpaceWarpFeatureEnabled);
        }

        void Update()
        {
            // Update SpaceWarp with camera Position and Rotation
            // if it is enabled in Project Settings.
            // Note, Depending on the headset, SpaceWarp may not need
            // to be updated with the main camera’s current Position
            // or Rotation. Refer to the headset’s specifications to
            // determine if it’s required. If the headset *does not*
            // require SpaceWarp to be updated with the main camera's
            // current Position and Rotation, then comment out the
            // following code.
            if (m_SpaceWarpFeatureEnabled)
            {
                if (m_Camera.enabled == true)
                {
                    SpaceWarpFeature.SetAppSpacePosition(transform.position);
                    SpaceWarpFeature.SetAppSpaceRotation(transform.rotation);
                }
            }
        }
    }
}
