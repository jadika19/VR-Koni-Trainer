namespace VR_Koni.OnBoarding
{
    public interface IOnboardingFlowService
    {
        int CompletedProgress { get; }
        int GetCurrentProgress();
        int GetLaunchProgressFromMenuChoice(int currentRawValue, bool wantsOnboarding);
        void SetPendingLaunchProgress(int rawValue);
        int ConsumePendingLaunchProgress(int persistedRawValue, out bool consumedPending);
        bool ShouldShowMenuChoice(int rawValue);
        bool DefaultMenuChoice(int rawValue);
        bool ShouldPersistMenuChoice(int rawValue);
        bool IsCompleted(int rawValue);
        bool IsResumeProgress(int rawValue);
        int FromState(OnboardingState state);
        bool IsCompletionState(OnboardingState state);
        bool TryGetResumeState(int rawValue, out OnboardingState state);
        void SaveProgress(int progress);
        void SaveCompletedIfCompletionState(OnboardingState state);
    }
}
