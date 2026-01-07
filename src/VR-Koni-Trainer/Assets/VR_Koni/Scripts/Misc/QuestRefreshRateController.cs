using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
#if UNITY_ANDROID
using UnityEngine.XR.OpenXR.Features.Meta;
#endif

namespace VR_Koni.Misc
{
    public class QuestRefreshRateController : MonoBehaviour
    {
        #if UNITY_ANDROID
        private XRDisplaySubsystem xrDisplaySubsystem;
    
        private void Start()
        {
            // Find the XR display subsystem
            List<XRDisplaySubsystem> xrDisplaySubsystems = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems<XRDisplaySubsystem>(xrDisplaySubsystems);
    
            if (xrDisplaySubsystems.Count < 1)
            {
                enabled = false;
                return;
            }
            foreach(XRDisplaySubsystem subsystem in xrDisplaySubsystems)
            {
                if (subsystem.running)
                {
                    xrDisplaySubsystem = subsystem;
                    break;
                }
            }
            SetRefreshRate(90);
        }

        private bool SetRefreshRate(float refreshRate)
        {
            return xrDisplaySubsystem.TryRequestDisplayRefreshRate(refreshRate);
        }
    #endif
    }
}
