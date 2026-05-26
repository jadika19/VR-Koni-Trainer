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

        public bool UsesScreenSpaceConsultationUi { get; }
        public bool UsesWorldSpaceConsultationUi { get; }
        public bool UsesTouchUi { get; }
        public bool UsesVrControllers { get; }
        
        public string ThemeClass { get; }

        public PlatformService()
        {
            Scenario = DetectScenario();
            
            CanRunOperation =
                Scenario is RuntimeScenario.PcWithValveIndex or RuntimeScenario.QuestOnly;

            CanReviewOperations = true;

            CanUploadReviewSources =
                Scenario is RuntimeScenario.PcOnly or RuntimeScenario.PcWithValveIndex or RuntimeScenario.QuestOnly;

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
                RuntimeScenario.PcOnly or RuntimeScenario.PcWithValveIndex => "platform-pc",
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

            if (isAndroid && (xrAvailable || questLike))
                return RuntimeScenario.QuestOnly;

            if (isTabletOs)
                return RuntimeScenario.TabletOnly;

            return xrAvailable
                ? RuntimeScenario.PcWithValveIndex
                : RuntimeScenario.PcOnly;
        }

        private static bool HasConfiguredOrAvailableXr()
        {
            // throw new NotImplementedException();
            Debug.LogWarning("HasConfiguredOrAvailableXr() NOT IMPLEMENTED YET");
            return false;
        }
        
        private static bool IsQuestDeviceModel()
        {
            // throw new NotImplementedException();
            Debug.LogWarning("IsQuestDeviceModel() NOT IMPLEMENTED YET");
            return false;
        }

    }
}
