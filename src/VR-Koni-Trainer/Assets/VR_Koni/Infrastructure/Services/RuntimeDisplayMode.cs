using System;
using UnityEngine;

namespace VR_Koni.Infrastructure.Services
{
    public static class RuntimeDisplayMode
    {
        public static event Action<bool> WorldSpaceConsultationRoomChanged;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static bool forceWorldSpaceConsultationRoom;
#endif

        public static bool UseWorldSpaceConsultationRoom =>
            Application.platform == RuntimePlatform.Android || ForceWorldSpaceConsultationRoom;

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
            WorldSpaceConsultationRoomChanged?.Invoke(UseWorldSpaceConsultationRoom);
#else
            if (enabled)
                Debug.LogWarning("[RuntimeDisplayMode] Force world-space ConsultationRoom is only available in Editor or development builds.");
#endif
        }
    }
}
