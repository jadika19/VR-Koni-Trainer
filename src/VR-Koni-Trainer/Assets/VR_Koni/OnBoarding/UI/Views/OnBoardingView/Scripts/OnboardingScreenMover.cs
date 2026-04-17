using UnityEngine;
using VContainer;
using VR_Koni.OnBoarding;

public class OnboardingScreenMover : MonoBehaviour
{
    [SerializeField] private Transform targetPose;

    private Transform screenTransform;
    private OnBoardingManager onBoardingManager;
    private bool subscribed;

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
        TrySubscribe();
    }

    private void Start()
    {
        TrySubscribe();
    }

    private void OnDisable()
    {
        if (onBoardingManager != null && subscribed)
            onBoardingManager.OnBoardingStateChanged -= HandleStateChanged;
        subscribed = false;
    }

    private void TrySubscribe()
    {
        if (subscribed || onBoardingManager == null) return;

        onBoardingManager.OnBoardingStateChanged += HandleStateChanged;
        subscribed = true;
    }

    private void HandleStateChanged(OnBoardingManager.OnBoardingState newState)
    {
        if (newState == OnBoardingManager.OnBoardingState.Lesson_Cutout && targetPose != null)
        {
            screenTransform.SetPositionAndRotation(targetPose.position, targetPose.rotation);
        }
    }
}
