using UnityEngine;

namespace VR_Koni.OperationRoom
{
    public class SmokeExhaustSound : MonoBehaviour
    {
        [SerializeField] private AudioSource smokeExhaustAudioSource;

        private bool soundIsOn;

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
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }
            else
            {
                Debug.LogError("GameManager.Instance not found.");
            }
        }
        
        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }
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
            if (!smokeExhaustAudioSource.isPlaying && smokeExhaustAudioSource != null)
            {
                smokeExhaustAudioSource.Play();
                soundIsOn = true;
            }
        }

        private void DisableSmokeExhaustSound()
        {
            if (smokeExhaustAudioSource.isPlaying && smokeExhaustAudioSource != null)
            {
                smokeExhaustAudioSource.Stop();
                soundIsOn = false;
            }
        }
    }
}
