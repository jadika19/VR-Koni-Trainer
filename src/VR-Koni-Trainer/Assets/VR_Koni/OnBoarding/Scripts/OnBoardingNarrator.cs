using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.OpenXR.Features.Interactions;
using VContainer;
using VR_Koni.Localization;

namespace VR_Koni.OnBoarding
{
    public class OnBoardingNarrator : MonoBehaviour
    {
        [Serializable]
        public class LessonAudioClips
        {
            public OnboardingState lesson;
            public AudioClip de;
            public AudioClip en;
            [Header("Valve Index")]
            public AudioClip deIndex;
            public AudioClip enIndex;
        }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource narratorDe;
        [SerializeField] private AudioSource narratorEn;

        [Header("Lesson Clips")]
        [SerializeField] private LessonAudioClips[] lessonClips;

        private OnBoardingManager onBoardingManager;
        private bool isMuted;

        private OnboardingState currentState;
        private bool hasCurrentState;

        [Inject]
        public void Construct(OnBoardingManager onBoardingManager)
        {
            this.onBoardingManager = onBoardingManager;
        }

        private void OnEnable()
        {
            if (onBoardingManager == null) return;
            onBoardingManager.OnBoardingStateChanged += Play;
            onBoardingManager.OnBoardingClosed += HandleClosed;
            onBoardingManager.OnNarratorMuteChanged += SetMuted;
            // onBoardingManager.OnNarrationPauseRequested += PauseNarration;
            // onBoardingManager.OnNarrationResumeRequested += ResumeNarration;

            isMuted = onBoardingManager.IsNarratorMuted;
        }

        private void OnDisable()
        {
            if (onBoardingManager != null)
            {
                onBoardingManager.OnBoardingStateChanged -= Play;
                onBoardingManager.OnBoardingClosed -= HandleClosed;
                onBoardingManager.OnNarratorMuteChanged -= SetMuted;
                // onBoardingManager.OnNarrationPauseRequested -= PauseNarration;
                // onBoardingManager.OnNarrationResumeRequested -= ResumeNarration;
            }
            Stop();
            hasCurrentState = false;
        }

        private void HandleClosed()
        {
            Stop();
            hasCurrentState = false;
        }

        private void SetMuted(bool muted)
        {
            isMuted = muted;
            if (muted)
            {
                Stop();
                hasCurrentState = false;
            }
        }

        private void Play(OnboardingState state)
        {
            if (isMuted) return;

            if (hasCurrentState && state == currentState) return;

            currentState = state;
            hasCurrentState = true;

            Stop();

            if (lessonClips == null) return;
            LessonAudioClips clips = lessonClips.FirstOrDefault(c => c.lesson == state);
            if (clips == null) return;

            bool isValveIndex = IsValveIndexConnected();

            if (LocalizationUtility.GetLocaleCode() == "de")
            {
                AudioClip clip = isValveIndex && clips.deIndex != null ? clips.deIndex : clips.de;
                if (clip == null) return;
                narratorDe.clip = clip;
                narratorDe.Play();
            }
            else
            {
                AudioClip clip = isValveIndex && clips.enIndex != null ? clips.enIndex : clips.en;
                if (clip == null) return;
                narratorEn.clip = clip;
                narratorEn.Play();
            }
        }

        private void Stop()
        {
            narratorDe?.Stop();
            narratorEn?.Stop();
        }

        // private void PauseNarration()
        // {
        //     narratorDe?.Pause();
        //     narratorEn?.Pause();
        // }
        //
        // private void ResumeNarration()
        // {
        //     if (isMuted) return;
        //     narratorDe?.UnPause();
        //     narratorEn?.UnPause();
        // }

        private static bool IsValveIndexConnected()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is ValveIndexControllerProfile.ValveIndexController) return true;
            }
            return false;
        }
    }
}
