using System;
using UnityEngine;
using UnityEngine.XR;

namespace VR_Koni.Infrastructure.Services
{
    public static class RuntimeDisplayMode
    {
        public static event Action<bool> OnWorldSpaceConsultationRoomChanged;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static bool forceWorldSpaceConsultationRoom;
#endif

        public static bool UseWorldSpaceConsultationRoom =>
            (Application.platform == RuntimePlatform.Android && IsAndroidXrBuild) || ForceWorldSpaceConsultationRoom;

        private static bool IsAndroidXrBuild
        {
            get
            {
                if (XRSettings.isDeviceActive)
                    return true;

                string loadedDeviceName = XRSettings.loadedDeviceName;
                return !string.IsNullOrEmpty(loadedDeviceName) && loadedDeviceName != "None";
            }
        }

        public static bool ForceWorldSpaceConsultationRoom
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return forceWorldSpaceConsultationRoom;
#else
                return false;
#endif
            }
        }

        public static void SetForceWorldSpaceConsultationRoom(bool enabled)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (forceWorldSpaceConsultationRoom == enabled)
                return;

            forceWorldSpaceConsultationRoom = enabled;
            Debug.Log($"[RuntimeDisplayMode] Force world-space ConsultationRoom: {enabled}.");
            OnWorldSpaceConsultationRoomChanged?.Invoke(UseWorldSpaceConsultationRoom);
#else
            if (enabled)
                Debug.LogWarning("[RuntimeDisplayMode] Force world-space ConsultationRoom is only available in Editor or development builds.");
#endif
        }
    }
}
