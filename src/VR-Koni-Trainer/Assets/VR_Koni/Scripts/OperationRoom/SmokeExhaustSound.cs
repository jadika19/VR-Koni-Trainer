using UnityEngine;
using VContainer;

namespace VR_Koni.OperationRoom
{
    public class SmokeExhaustSound : MonoBehaviour
    {
        [SerializeField] private AudioSource smokeExhaustAudioSource;

        private bool soundIsOn;
        private GameManager gameManager;

        [Inject]
        public void Construct(GameManager gameManager)
        {
            this.gameManager = gameManager;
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

            // Event if the operation succeeds or fails
            if (gameManager != null)
                gameManager.OnGameStateChanged += HandleGameStateChanged;
        }
        
        private void OnDestroy()
        {
            if (gameManager != null)
                gameManager.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void HandleGameStateChanged(GameManager.GameState newState)
        {
            if (newState == GameManager.GameState.OperationDone || newState == GameManager.GameState.OperationFailed)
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
    }
}
