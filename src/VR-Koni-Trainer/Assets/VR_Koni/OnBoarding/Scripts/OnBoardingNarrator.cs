using System;
using System.Linq;
using UnityEngine;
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
        }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource narratorDe;
        [SerializeField] private AudioSource narratorEn;

        [Header("Lesson Clips")]
        [SerializeField] private LessonAudioClips[] lessonClips;

        private OnBoardingManager onBoardingManager;

        [Inject]
        public void Construct(OnBoardingManager onBoardingManager)
        {
            this.onBoardingManager = onBoardingManager;
        }

        private void OnEnable()
        {
            if (onBoardingManager == null) return;
            onBoardingManager.OnBoardingStateChanged += Play;
            onBoardingManager.OnBoardingClosed += Stop;
        }

        private void OnDisable()
        {
            if (onBoardingManager != null)
            {
                onBoardingManager.OnBoardingStateChanged -= Play;
                onBoardingManager.OnBoardingClosed -= Stop;
            }
            Stop();
        }

        private void Play(OnboardingState state)
        {
            Stop();

            if (lessonClips == null) return;
            LessonAudioClips clips = lessonClips.FirstOrDefault(c => c.lesson == state);
            if (clips == null) return;

            if (LocalizationUtility.GetLocaleCode() == "de")
            {
                if (clips.de == null) return;
                narratorDe.clip = clips.de;
                narratorDe.Play();
            }
            else
            {
                if (clips.en == null) return;
                narratorEn.clip = clips.en;
                narratorEn.Play();
            }
        }

        private void Stop()
        {
            narratorDe?.Stop();
            narratorEn?.Stop();
        }
    }
}
