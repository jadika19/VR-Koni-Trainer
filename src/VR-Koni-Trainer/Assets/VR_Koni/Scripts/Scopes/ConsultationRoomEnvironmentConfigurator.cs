using System;
using System.Linq;
using UnityEngine;
using VContainer.Unity;
using VR_Koni.Infrastructure.Services;

namespace VR_Koni.Scopes
{
    public sealed class ConsultationRoomEnvironmentConfigurator : IStartable, IDisposable
    {
        private Camera screenCamera;
        private CameraClearFlags originalClearFlags;
        private int originalCullingMask;
        private bool captured;

        public void Start()
        {
            screenCamera = ResolveScreenCamera();
            if (screenCamera == null)
            {
                Debug.LogWarning("[ConsultationRoomEnvironmentConfigurator] No screen camera found; nothing changed.");
                return;
            }

            originalClearFlags = screenCamera.clearFlags;
            originalCullingMask = screenCamera.cullingMask;
            captured = true;

            Apply(RuntimeDisplayMode.UseWorldSpaceConsultationRoom);
            RuntimeDisplayMode.OnWorldSpaceConsultationRoomChanged += Apply;
        }

        public void Dispose()
        {
            RuntimeDisplayMode.OnWorldSpaceConsultationRoomChanged -= Apply;
        }

        private void Apply(bool worldSpace)
        {
            if (!captured || screenCamera == null) return;

            if (worldSpace)
            {
                //VR/Quest: render the 3D room
                screenCamera.clearFlags = originalClearFlags;
                screenCamera.cullingMask = originalCullingMask;
            }
            else
            {
                //Tablet/PC: full-screen UI overlay covers everything, render nothing
                screenCamera.clearFlags = CameraClearFlags.SolidColor;
                screenCamera.cullingMask = 0;
            }
        }
        
        private static Camera ResolveScreenCamera()
        {
            if (Camera.main != null && Camera.main.targetTexture == null)
                return Camera.main;

            return Camera.allCameras.FirstOrDefault(c => c.targetTexture == null);
        }
    }
}
