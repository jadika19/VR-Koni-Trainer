using UnityEngine;

// This component previously repositioned the onboarding screen for the
// post-operation Lesson_Cutout screen. That screen has been removed (onboarding
// now completes directly on a successful operation), so this component no longer
// does anything and can be removed from the scene GameObject.
public class OnboardingScreenMover : MonoBehaviour
{
    [SerializeField] private Transform targetPose;
}
