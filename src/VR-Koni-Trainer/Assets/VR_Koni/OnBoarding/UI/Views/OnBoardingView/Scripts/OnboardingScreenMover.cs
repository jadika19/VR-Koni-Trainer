using System.Runtime.CompilerServices;
using UnityEngine;
using VR_Koni.OnBoarding;

public class OnboardingScreenMover : MonoBehaviour
{
    [SerializeField] private Transform targetPose;

    private Transform screenTransform;

    private void Awake()
    {
        if (screenTransform == null) screenTransform = transform;
    }

    private void OnEnable()
    {
        if (OnBoardingManager.Instance != null)
            OnBoardingManager.Instance.OnBoardingStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        if (OnBoardingManager.Instance != null)
            OnBoardingManager.Instance.OnBoardingStateChanged -= HandleStateChanged;
    }

    private void HandleStateChanged(OnBoardingManager.OnBoardingState newState)
    {
        if (newState == OnBoardingManager.OnBoardingState.Lesson_Cutout && targetPose != null)
        {
            screenTransform.SetPositionAndRotation(targetPose.position, targetPose.rotation);
        }
    }
}
