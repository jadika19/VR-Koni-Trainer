using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace VR_Koni.OperationRoom
{
    public class HapticFeedback : MonoBehaviour
    {
        // Serialized Fields
        [Header("Collision Haptic Feedback")] [Range(0.0f, 1.0f)]
        public float collisionHapticDuration = 0.1f;

        [Range(0.0f, 1.0f)] public float collisionHapticAmplitude = 0.5f;

        // Private Fields
        private IXRSelectInteractor interactor;

        #region Haptic Feedback

        private void OnTriggerStay(Collider otherCollider)
        {
            if (otherCollider.transform.name == transform.name) return;
            if (otherCollider.isTrigger) return;

            TriggerHapticFeedbackOnSelectedController();
        }

        private void TriggerHapticFeedbackOnSelectedController()
        {
            if (interactor == null) return;

            HapticImpulsePlayer hapticImpulsePlayer = interactor.transform.GetComponentInParent<HapticImpulsePlayer>();
            hapticImpulsePlayer.SendHapticImpulse(collisionHapticAmplitude, collisionHapticDuration);
        }

        private void OnEnable()
        {
            XRGrabInteractable grabInteractable = GetComponent<XRGrabInteractable>();

            if (grabInteractable != null)
            {
                grabInteractable.selectEntered.AddListener(OnSelectEntered);
                grabInteractable.selectExited.AddListener(OnSelectExited);
            }
        }

        private void OnDisable()
        {
            XRGrabInteractable grabInteractable = GetComponent<XRGrabInteractable>();

            if (grabInteractable != null)
            {
                grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
                grabInteractable.selectExited.RemoveListener(OnSelectExited);
            }
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (args.interactorObject != null) interactor = args.interactorObject;
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            interactor = null;
        }

        #endregion
    }
}
