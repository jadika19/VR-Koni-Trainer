using System;
using UnityEngine;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;

namespace VR_Koni.OnBoarding
{
    public class OnboardingFlowService : IOnboardingFlowService
    {
        private readonly ISessionService sessionService;
        private readonly IPreferencesRepository preferencesRepository;
        private int? pendingLaunchProgress;

        public OnboardingFlowService(
            ISessionService sessionService,
            IPreferencesRepository preferencesRepository)
        {
            this.sessionService = sessionService;
            this.preferencesRepository = preferencesRepository;
        }

        public int CompletedProgress => OnboardingProgress.Completed;

        public int GetCurrentProgress()
        {
            return sessionService.CurrentUser?.Preferences?.IsOnboardingCompleted
                ?? OnboardingProgress.NotStarted;
        }

        public int GetLaunchProgressFromMenuChoice(int currentRawValue, bool wantsOnboarding)
        {
            return OnboardingProgress.FromMenuChoice(currentRawValue, wantsOnboarding);
        }

        public void SetPendingLaunchProgress(int rawValue)
        {
            pendingLaunchProgress = rawValue;
        }

        public int ConsumePendingLaunchProgress(int persistedRawValue, out bool consumedPending)
        {
            consumedPending = false;

            if (!pendingLaunchProgress.HasValue)
                return persistedRawValue;

            int rawValue = pendingLaunchProgress.Value;
            pendingLaunchProgress = null;
            consumedPending = true;
            return rawValue;
        }

        public bool ShouldShowMenuChoice(int rawValue)
        {
            return OnboardingProgress.ShouldShowMenuChoice(rawValue);
        }

        public bool DefaultMenuChoice(int rawValue)
        {
            return OnboardingProgress.DefaultMenuChoice(rawValue);
        }

        public bool ShouldPersistMenuChoice(int rawValue)
        {
            return OnboardingProgress.ShouldPersistMenuChoice(rawValue);
        }

        public bool IsCompleted(int rawValue)
        {
            return OnboardingProgress.IsCompleted(rawValue);
        }

        public bool IsResumeProgress(int rawValue)
        {
            return rawValue >= OnboardingProgress.ResumeOffset;
        }

        public int FromState(OnboardingState state)
        {
            return OnboardingProgress.FromState(state);
        }

        public bool IsCompletionState(OnboardingState state)
        {
            return OnboardingProgress.IsCompletionState(state);
        }

        public bool TryGetResumeState(int rawValue, out OnboardingState state)
        {
            return OnboardingProgress.TryGetResumeState(rawValue, out state);
        }

        public void SaveProgress(int progress)
        {
            var user = sessionService.CurrentUser;
            if (user == null)
                return;

            user.Preferences.IsOnboardingCompleted = progress;
            SaveCurrentUserPreferences();
        }

        public void SaveCompletedIfCompletionState(OnboardingState state)
        {
            if (IsCompletionState(state))
                SaveProgress(OnboardingProgress.Completed);
        }

        private async void SaveCurrentUserPreferences()
        {
            var user = sessionService.CurrentUser;
            if (user == null)
                return;

            try
            {
                await preferencesRepository.SaveAsync(user.Username, user.Preferences);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OnboardingFlowService] Failed to save prefs: {ex}");
            }
        }
    }
}
