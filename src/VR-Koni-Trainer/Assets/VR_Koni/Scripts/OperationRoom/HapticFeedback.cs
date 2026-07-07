using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using VContainer;
using VR_Koni.Localization;
using VR_Koni.SDF.Raymarching.Scripts;

namespace VR_Koni.OperationRoom
{
    public class HapticFeedback : MonoBehaviour
    {
        // Serialized Fields
        [Header("Collision Haptic Feedback")]
        [Range(0.0f, 1.0f)]
        public float collisionHapticDuration = 0.1f;

        [Range(0.0f, 1.0f)] public float collisionHapticAmplitude = 0.5f;
        
        [SerializeField] private SDFSling sdfSling;
        [SerializeField] private List<Transform> plasticPointTransforms;

        [Header("Sound Feedback")]
        [SerializeField] private AudioSource ttsAttentionSoundDe;
        [SerializeField] private AudioSource ttsAttentionSoundEn;
        
        // Private Fields
        private IXRSelectInteractor interactor;
        private bool shouldPlayWarning = true;
        private GameManager gameManager;
        private bool subscribedToGameState;

        [Inject]
        public void Construct(GameManager gameManager)
        {
            this.gameManager = gameManager;
            SubscribeToGameState();
            OnGameStateChanged(gameManager.CurrentState);
        }

        #region Haptic Feedback
        
        private void FixedUpdate()
        {
            CheckCollisionsWithDounut();
        }

        private void OnTriggerStay(Collider otherCollider)
        {
            if (otherCollider.transform.name == transform.name) return;

            // (GetComponent<FailureChecker>() ?? GetComponentInParent<FailureChecker>() ?? GetComponentInChildren<FailureChecker>())?.RegisterToolCollision(otherCollider);

            if (otherCollider.isTrigger) return;

            TriggerHapticFeedbackOnSelectedController();
        }

        private void TriggerHapticFeedbackOnSelectedController()
        {
            if (interactor == null) return;
            if (interactor.transform.gameObject.GetComponent<NearFarInteractor>() == null) return;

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

            SubscribeToGameState();
        }

        private void OnDisable()
        {
            XRGrabInteractable grabInteractable = GetComponent<XRGrabInteractable>();

            if (grabInteractable != null)
            {
                grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
                grabInteractable.selectExited.RemoveListener(OnSelectExited);
            }

            UnsubscribeFromGameState();
        }

        private void SubscribeToGameState()
        {
            if (gameManager == null || subscribedToGameState)
                return;

            gameManager.OnGameStateChanged += OnGameStateChanged;
            subscribedToGameState = true;
        }

        private void UnsubscribeFromGameState()
        {
            if (gameManager == null || !subscribedToGameState)
                return;

            gameManager.OnGameStateChanged -= OnGameStateChanged;
            subscribedToGameState = false;
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (args.interactorObject != null) interactor = args.interactorObject;
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            interactor = null;
        }
        
        private void CheckCollisionsWithDounut()
        {
            foreach (Transform plasticPoint in plasticPointTransforms)
            {
                float sampleValue = sdfSling.SampleKoni(plasticPoint.position);

                if (!(sampleValue < 0.0f)) continue;
                if (sdfSling.IsRecording) continue;
                
                TriggerHapticFeedbackOnSelectedController();
                        
                if (sampleValue < -0.001f)
                    PlaySound();
            }
        }
        
        private void OnGameStateChanged(GameManager.GameState newState)
        {
            if (newState is GameManager.GameState.OperationDone or GameManager.GameState.OperationFailed
                                                                or GameManager.GameState.OperationFailedWithCutout)
            {
                shouldPlayWarning = false;
                StopAllSounds();
            }
            else if (newState == GameManager.GameState.OperationOngoing)
                shouldPlayWarning = true;
        }

        private void StopAllSounds()
        {
            ttsAttentionSoundDe?.Stop();
            ttsAttentionSoundEn?.Stop();
        }

        private void PlaySound()
        {
            if(ttsAttentionSoundDe.isPlaying || ttsAttentionSoundEn.isPlaying)
                return;
            
            if (shouldPlayWarning)
            {
                if(LocalizationUtility.GetLocaleCode() == "de")
                    ttsAttentionSoundDe.Play();
                else
                    ttsAttentionSoundEn.Play();
            }
        }
        
        #endregion
    }
}
