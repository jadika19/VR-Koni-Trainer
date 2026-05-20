using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using VR_Koni.Core.Services;

namespace VR_Koni.Infrastructure.Services
{
    public class PlatformService : IPlatformService
    {
        // Lazy: VContainer may construct this before XR providers have reported availability.
        // Defer detection until first access, and prefer capability/configuration checks over
        // "currently running" checks because PC ConsultationRoom intentionally runs with XR stopped.
        private PlatformContext? _platform;

        public PlatformContext Platform => _platform ??= DetectPlatform();
        public bool IsVrCapable => Platform is PlatformContext.QuestVr or PlatformContext.PcWithVr;

        private static PlatformContext DetectPlatform()
        {
            bool hasXr = HasAvailableXrSubsystem();
            bool isAndroid = Application.platform == RuntimePlatform.Android;

            return (hasXr, isAndroid) switch
            {
                (true, true)  => PlatformContext.QuestVr,
                (true, false) => PlatformContext.PcWithVr,
                _             => PlatformContext.Tablet
            };
        }

        private static bool HasAvailableXrSubsystem()
        {
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            return displays.Count > 0;
        }
    }
}
