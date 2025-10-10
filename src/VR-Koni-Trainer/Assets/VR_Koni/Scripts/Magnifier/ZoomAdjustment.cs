using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using VR_Koni.UserData;

namespace VR_Koni.Magnifier
{
    public class ZoomAdjustment : MonoBehaviour
    {
        public enum ZoomLevel
        {
            ONE,
            TWO,
            THREE
        }

        [SerializeField] private InputActionReference leftZoomUpInput;
        [SerializeField] private InputActionReference leftZoomDownInput;
        [SerializeField] private InputActionReference rightZoomUpInput;
        [SerializeField] private InputActionReference rightZoomDownInput;

        [SerializeField] private float firstZoomLevel = 1.0f;
        [SerializeField] private float secondZoomLevel = 2.0f;
        [SerializeField] private float thirdZoomLevel = 3.0f;

        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip audioClipUp;
        [SerializeField] private AudioClip audioClipDown;
        
        private InputActionReference zoomUpInput;
        private InputActionReference zoomDownInput;

        private bool isLeftHanded = false;

        private const float IPD_IN_MILLIMETERS = 22.0f;
        private Camera colposcopeCamera;
        private ZoomLevel currentZoomLevel;
        private Vector3 originalScale;
        private float originalZoomFactor;

        private void Awake()
        {
            if (leftZoomDownInput == null || leftZoomUpInput == null || rightZoomUpInput == null ||
                rightZoomDownInput == null)
            {
                Debug.LogError("InputActionReference not assigned");
                return;
            }
            
            if (DataManager.Instance.CurrentUser == null)
            {
                zoomUpInput = leftZoomUpInput;
                zoomDownInput = leftZoomDownInput;
                return;
            }
            
            isLeftHanded = DataManager.Instance.CurrentUser.Preferences.IsLeftHanded;

            if (!isLeftHanded)
            {
                zoomUpInput = leftZoomUpInput;
                zoomDownInput = leftZoomDownInput;
                return;
            }
            
            zoomUpInput = rightZoomUpInput;
            zoomDownInput = rightZoomDownInput;
        }

        private void Start()
        {
            colposcopeCamera = GetComponent<Camera>();
            originalScale = transform.localScale;
            originalZoomFactor = XRDevice.fovZoomFactor;

            currentZoomLevel = (ZoomLevel)DataManager.Instance.CurrentUser.Preferences.MagnifierZoom;

            zoomUpInput.action.performed += _ => IncreaseZoomLevel();
            zoomDownInput.action.performed += _ => DecreaseZoomLevel();
        }

        public void Activate()
        {
            float ipdInMeters = IPD_IN_MILLIMETERS / 1000.0f;
            ApplyCustomIPD(ipdInMeters);
            ApplyZoomLevel(currentZoomLevel);
        }

        public void Deactivate()
        {
            XRDevice.fovZoomFactor = originalZoomFactor;
        }

        public void IncreaseZoomLevel()
        {
            if (currentZoomLevel < ZoomLevel.THREE)
            {
                PlaySound(audioClipUp);
                ApplyZoomLevel(currentZoomLevel + 1);
            }
        }

        public void DecreaseZoomLevel()
        {
            if (currentZoomLevel > ZoomLevel.ONE)
            {
                PlaySound(audioClipDown);
                ApplyZoomLevel(currentZoomLevel - 1);
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
        
        public void ApplyZoomLevel(ZoomLevel newZoomLevel)
        {
            if (!colposcopeCamera)
            {
                return;
            }

            float zoomFactor;
            switch (newZoomLevel)
            {
                case ZoomLevel.ONE:
                    zoomFactor = firstZoomLevel;
                    break;
                case ZoomLevel.TWO:
                    zoomFactor = secondZoomLevel;
                    break;
                case ZoomLevel.THREE:
                    zoomFactor = thirdZoomLevel;
                    break;
                default:
                    zoomFactor = firstZoomLevel;
                    break;
            }
            
            XRDevice.fovZoomFactor = zoomFactor;

            currentZoomLevel = newZoomLevel;

            DataManager.Instance.CurrentUser.Preferences.MagnifierZoom = (int)currentZoomLevel;
            DataManager.Instance.WriteCurrentUserPreferences();
        }

        private void ApplyCustomIPD(float ipd)
        {
            if (!colposcopeCamera)
            {
                return;
            }
            // Kind of a hacky workaround to adjust the effective IPD in URP.
            // We scale the X-axis to adjust the effective IPD because in URP we can't edit the view / projection matrices directly.
            float ipdScaleFactor = ipd / colposcopeCamera.stereoSeparation;
            
            Vector3 newScale = originalScale;
            newScale.x = originalScale.x * ipdScaleFactor;
            transform.localScale = newScale;
        }
    }
}
