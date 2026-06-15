using System;
using UnityEngine;
using VR_Koni.Core.Services;

namespace VR_Koni.Infrastructure.Services
{
    
    public class PlatformService : IPlatformService
    {
        public RuntimeScenario Scenario { get; }

        public bool CanRunOperation { get; }
        public bool CanReviewOperations { get; }
        public bool CanUploadReviewSources { get; }
        public bool CanDownloadReviewSources { get; }
        public bool CanSelectReviewSources { get; }

        public bool UsesScreenSpaceConsultationUi { get; }
        public bool UsesWorldSpaceConsultationUi { get; }
        public bool UsesTouchUi { get; }
        public bool UsesVrControllers { get; }
        
        public string ThemeClass { get; }

        public PlatformService()
        {
            Scenario = DetectScenario();
            
            CanRunOperation =
                Scenario is RuntimeScenario.PcWithVR or RuntimeScenario.QuestOnly;

            CanReviewOperations = true;

            CanUploadReviewSources =
                Scenario is RuntimeScenario.PcOnly or RuntimeScenario.PcWithVR or RuntimeScenario.QuestOnly;

            CanDownloadReviewSources =
                Scenario is RuntimeScenario.PcOnly or RuntimeScenario.PcWithVR or RuntimeScenario.TabletOnly;

            CanSelectReviewSources =
                Scenario != RuntimeScenario.QuestOnly;

            UsesWorldSpaceConsultationUi =
                Scenario == RuntimeScenario.QuestOnly;

            UsesScreenSpaceConsultationUi =
                !UsesWorldSpaceConsultationUi;

            UsesTouchUi =
                Scenario == RuntimeScenario.TabletOnly;

            UsesVrControllers =
                Scenario == RuntimeScenario.QuestOnly;

            ThemeClass = Scenario switch
            {
                RuntimeScenario.PcOnly or RuntimeScenario.PcWithVR => "platform-pc",
                RuntimeScenario.TabletOnly => "platform-tablet",
                RuntimeScenario.QuestOnly => "platform-quest",
                _ => throw new ArgumentOutOfRangeException()
            };
        }
        
        private static RuntimeScenario DetectScenario()
        {
            RuntimePlatform platform = Application.platform;
            bool isAndroid = platform == RuntimePlatform.Android;
            bool isTabletOs = isAndroid || platform == RuntimePlatform.IPhonePlayer;
            bool xrAvailable = HasConfiguredOrAvailableXr();
            bool questLike = IsQuestDeviceModel();

            if (isAndroid && questLike)
            {
                return RuntimeScenario.QuestOnly;
            }

            if (isTabletOs)
            {
                return RuntimeScenario.TabletOnly;
            }

            return xrAvailable
                ? RuntimeScenario.PcWithVR
                : RuntimeScenario.PcOnly;
        }

        private static bool HasConfiguredOrAvailableXr()
        {
            // To-Do Implement xrloader detection
            
            return true;
        }
        
        private static bool IsQuestDeviceModel()
        {
            string model = SystemInfo.deviceModel.ToLower(); //Apk
            return model.Contains("oculus") || model.Contains("quest") || model.Contains("meta");
        }
    }
}
