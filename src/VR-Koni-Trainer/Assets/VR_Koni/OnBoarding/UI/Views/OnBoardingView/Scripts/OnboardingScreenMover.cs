using UnityEngine;
using VContainer;
using VR_Koni.OnBoarding;

public class OnboardingScreenMover : MonoBehaviour
{
    [SerializeField] private Transform targetPose;

    private Transform screenTransform;
    private OnBoardingManager onBoardingManager;

    [Inject]
    public void Construct(OnBoardingManager onBoardingManager)
    {
        this.onBoardingManager = onBoardingManager;
    }

    private void Awake()
    {
        if (screenTransform == null) screenTransform = transform;
    }

    private void OnEnable()
    {
        if (onBoardingManager != null)
            onBoardingManager.OnBoardingStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        if (onBoardingManager != null)
            onBoardingManager.OnBoardingStateChanged -= HandleStateChanged;
    }

    private void HandleStateChanged(OnBoardingManager.OnBoardingState newState)
    {
        if (newState == OnBoardingManager.OnBoardingState.Lesson_Cutout && targetPose != null)
        {
            screenTransform.SetPositionAndRotation(targetPose.position, targetPose.rotation);
        }
    }
}
