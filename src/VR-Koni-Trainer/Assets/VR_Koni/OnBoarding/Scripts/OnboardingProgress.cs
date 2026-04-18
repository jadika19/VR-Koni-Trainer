namespace VR_Koni.OnBoarding
{
    public static class OnboardingProgress
    {
        public const int NotStarted = 0;
        public const int LegacyStarted = 1;
        public const int Completed = 2;
        public const int ResumeOffset = 10;

        private static int? pendingLaunchProgress;

        public static bool IsCompleted(int rawValue) => rawValue == Completed;

        public static bool ShouldShowMenuChoice(int rawValue)
            => rawValue == Completed || rawValue >= ResumeOffset;

        public static bool DefaultMenuChoice(int rawValue) => rawValue != Completed;

        public static int FromMenuChoice(int currentRawValue, bool wantsOnboarding)
        {
            if (!wantsOnboarding)
                return Completed;

            return currentRawValue >= ResumeOffset ? currentRawValue : NotStarted;
        }

        public static bool ShouldPersistMenuChoice(int rawValue)
            => rawValue == Completed || rawValue >= ResumeOffset;

        public static void SetPendingLaunchProgress(int rawValue)
        {
            pendingLaunchProgress = rawValue;
        }

        public static int ConsumePendingLaunchProgress(int persistedRawValue, out bool consumedPending)
        {
            consumedPending = false;

            if (!pendingLaunchProgress.HasValue)
                return persistedRawValue;

            int rawValue = pendingLaunchProgress.Value;
            pendingLaunchProgress = null;
            consumedPending = true;
            return rawValue;
        }

        public static int FromState(OnBoardingManager.OnBoardingState state)
            => ResumeOffset + (int)state;

        public static bool IsCompletionState(OnBoardingManager.OnBoardingState state)
            => state is OnBoardingManager.OnBoardingState.Lesson_Cutout
                     or OnBoardingManager.OnBoardingState.Lesson_Lletz;

        public static bool TryGetResumeState(int rawValue, out OnBoardingManager.OnBoardingState state)
        {
            state = OnBoardingManager.OnBoardingState.Lesson_Start;

            if (rawValue == Completed)
                return false;

            int stateIndex = rawValue switch
            {
                NotStarted or LegacyStarted or ResumeOffset => 0,
                >= ResumeOffset => rawValue - ResumeOffset,
                _ => 0
            };

            int maxStateIndex = System.Enum.GetValues(typeof(OnBoardingManager.OnBoardingState)).Length - 1;
            if (stateIndex < 0 || stateIndex > maxStateIndex)
                stateIndex = 0;

            state = (OnBoardingManager.OnBoardingState)stateIndex;
            return true;
        }
    }
}
