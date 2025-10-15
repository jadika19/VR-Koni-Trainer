using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace VR_Koni.HeadsetCalibration
{
    /// <summary>
    /// Switches the tracking origin mode on an XROrigin after a configurable frame delay.
    /// First switches to Device mode, then to Floor mode.
    /// This is due to XR Interaction Toolkit needing some frames to properly initialize tracking.
    /// </summary>
    public class TrackingOriginModeSwitcher : MonoBehaviour
    {
        [Header("XR Origin Reference")]
        [Tooltip("The XROrigin component to modify")]
        public XROrigin xrOrigin;

        [Header("Timing Settings")]
        [Tooltip("Number of frames to wait before switching")]
        [Min(1)]
        public int framesBeforeSwitching = 10;

        private void Start()
        {
            StartTrackingModeSequence();
        }
        
        private void StartTrackingModeSequence()
        {
            if (xrOrigin == null)
            {
                Debug.LogError("XROrigin is not assigned!", this);
                return;
            }

            StartCoroutine(SwitchTrackingModeSequence());
        }

        private IEnumerator SwitchTrackingModeSequence()
        {
            // Wait for the specified number of frames
            for (int i = 0; i < framesBeforeSwitching; i++)
            {
                yield return null;
            }

            // Switch to Device mode
            xrOrigin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;

            // Switch to Floor mode
            xrOrigin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
        }
    }
}
