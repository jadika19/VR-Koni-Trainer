using UnityEngine;
using VContainer;

namespace VR_Koni.OperationRoom
{
    public class SmokeExhaustSound : MonoBehaviour
    {
        [SerializeField] private AudioSource smokeExhaustAudioSource;

        private bool soundIsOn;
        private GameManager gameManager;
        private bool subscribedToGameState;

        [Inject]
        public void Construct(GameManager gameManager)
        {
            this.gameManager = gameManager;
            SubscribeToGameState();
            HandleGameStateChanged(gameManager.CurrentState);
        }

        void Start()
        {
            if (smokeExhaustAudioSource == null)
            {
                smokeExhaustAudioSource = GetComponent<AudioSource>();
            }

            if (smokeExhaustAudioSource == null)
            {
                Debug.LogError("AudioSource component is not assigned.");
                return;
            }

            smokeExhaustAudioSource.loop = true;
            smokeExhaustAudioSource.playOnAwake = false;

            SubscribeToGameState();
        }

        private void OnEnable()
        {
            SubscribeToGameState();
        }

        private void OnDisable()
        {
            UnsubscribeFromGameState();
        }
        
        private void OnDestroy()
        {
            UnsubscribeFromGameState();
        }

        private void SubscribeToGameState()
        {
            if (gameManager == null || subscribedToGameState)
                return;

            gameManager.OnGameStateChanged += HandleGameStateChanged;
            subscribedToGameState = true;
        }

        private void UnsubscribeFromGameState()
        {
            if (gameManager == null || !subscribedToGameState)
                return;

            gameManager.OnGameStateChanged -= HandleGameStateChanged;
            subscribedToGameState = false;
        }

        private void HandleGameStateChanged(GameManager.GameState newState)
        {
            if (newState is GameManager.GameState.OperationDone
                or GameManager.GameState.OperationFailed
                or GameManager.GameState.OperationFailedWithCutout)
            {
                DisableSmokeExhaustSound();
            }
        }
        
        public void ToggleSound()
        {
            soundIsOn = !soundIsOn;
            
            if (soundIsOn)
            {
                EnableSmokeExhaustSound();
            }
            else
            {
                DisableSmokeExhaustSound();
            }
        }

        private void EnableSmokeExhaustSound()
        {
            if (smokeExhaustAudioSource != null && !smokeExhaustAudioSource.isPlaying)
            {
                smokeExhaustAudioSource.Play();
                soundIsOn = true;
            }
        }

        private void DisableSmokeExhaustSound()
        {
            if (smokeExhaustAudioSource != null && smokeExhaustAudioSource.isPlaying)
            {
                smokeExhaustAudioSource.Stop();
                soundIsOn = false;
            }
        }

        public void PrepareForOperationExit()
        {
            DisableSmokeExhaustSound();
        }
    }
}
