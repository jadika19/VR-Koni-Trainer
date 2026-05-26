namespace VR_Koni.Core.Services
{
    public enum RuntimeScenario
    {
        PcOnly,
        PcWithValveIndex,
        TabletOnly,
        QuestOnly
    }

    public interface IPlatformService
    {
        RuntimeScenario Scenario { get; }

        bool CanRunOperation { get; }
        bool CanReviewOperations { get; }
        bool CanUploadReviewSources { get; }

        bool UsesScreenSpaceConsultationUi { get; }
        bool UsesWorldSpaceConsultationUi { get; }
        bool UsesTouchUi { get; }
        bool UsesVrControllers { get; }

        string ThemeClass { get; } // "platform-pc", "platform-tablet", "platform-quest"
    }
}
