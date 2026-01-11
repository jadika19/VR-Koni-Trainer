using System.Collections.Generic;
using DocumentFormat.OpenXml.Vml.Spreadsheet;
using UnityEngine;
using UnityEngine.XR;

namespace VR_Koni.Misc
{
    public class FoveationController : MonoBehaviour
    {
        private XRDisplaySubsystem xrDisplaySubsystem;
        [SerializeField][Range(0.0f, 1.0f)]
        private float strength = 1.0f;
    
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
            
            if (xrDisplaySubsystem == null)
            {
                enabled = false;
                return;
            }
            
            xrDisplaySubsystem.foveatedRenderingFlags = XRDisplaySubsystem.FoveatedRenderingFlags.GazeAllowed;
            SetFRLevel();
        }

        private void SetFRLevel()
        {
            xrDisplaySubsystem.foveatedRenderingLevel = strength;
        }
    }
}
