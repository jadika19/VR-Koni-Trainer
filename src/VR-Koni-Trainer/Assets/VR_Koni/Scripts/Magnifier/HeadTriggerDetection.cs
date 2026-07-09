using VR_Koni.OnBoarding;
using UnityEngine;
using VContainer;

namespace VR_Koni.Magnifier
{
    public class HeadTriggerDetection : MonoBehaviour
    {
        [Header("Cameras")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private Camera colposcopeCamera;

        [Header("Positional Hysteresis")]
        [Tooltip("How fast the virtual anchor follows the head Position.")]
        [SerializeField] private float positionDragSpeed = 2.0f; 
        [Tooltip("Meters: Distance required to break the connection.")]
        [SerializeField] private float breakDistance = 0.1f; 

        [Header("Rotational Hysteresis")]
        [Tooltip("How fast the virtual anchor follows the head Rotation.")]
        [SerializeField] private float rotationDragSpeed = 2.0f;
        [Tooltip("Degrees: Angle difference required to break the connection.")]
        [SerializeField] private float breakAngle = 15.0f;
        
        private bool isLookingThrough;
        private bool isPhysicallyInTrigger;
        private Transform headTransform;
        
        private Vector3 virtualHeadPosition;
        private Quaternion virtualHeadRotation;
        private GameManager gameManager;
        private OnBoardingManager onBoardingManager;
        private bool subscribedToGameState;

        [Inject]
        public void Construct(GameManager gameManager, OnBoardingManager onBoardingManager)
        {
            this.gameManager = gameManager;
            this.onBoardingManager = onBoardingManager;
            SubscribeToGameState();
            HandleGameStateChanged(gameManager.CurrentState);
        }

        private void Start()
        {
            colposcopeCamera.enabled = false;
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

        private void Update()
        {
            if (!isLookingThrough || headTransform == null) return;
            
            if (isPhysicallyInTrigger)
            {
                virtualHeadPosition = headTransform.position;
                virtualHeadRotation = headTransform.rotation;
            }
            else
            {
                virtualHeadPosition = Vector3.Lerp(virtualHeadPosition, headTransform.position, Time.deltaTime * positionDragSpeed);
                virtualHeadRotation = Quaternion.Slerp(virtualHeadRotation, headTransform.rotation, Time.deltaTime * rotationDragSpeed);
                
                float currentDistance = Vector3.Distance(virtualHeadPosition, headTransform.position);
                float currentAngle = Quaternion.Angle(virtualHeadRotation, headTransform.rotation);
                
                if (currentDistance > breakDistance || currentAngle > breakAngle)
                {
                    SwitchToMainView();
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.gameObject.name == "HeadCollider")
            {
                headTransform = other.transform;
                isPhysicallyInTrigger = true;

                if (!isLookingThrough)
                {
                    SwitchToColposcopeView();
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.gameObject.name == "HeadCollider")
            {
                isPhysicallyInTrigger = false;
                
                virtualHeadPosition = other.transform.position;
                virtualHeadRotation = other.transform.rotation;
            }
        }

        private void HandleGameStateChanged(GameManager.GameState state)
        {
            if (state is GameManager.GameState.OperationFailed
                or GameManager.GameState.OperationFailedWithCutout
                or GameManager.GameState.OperationDone)
            {
                if (isLookingThrough)
                {
                    SwitchToMainView();
                }
            }
        }

        private void SwitchToColposcopeView()
        {
            isLookingThrough = true;
            
            if (headTransform != null)
            {
                virtualHeadPosition = headTransform.position;
                virtualHeadRotation = headTransform.rotation;
            }

            colposcopeCamera.GetComponent<ZoomAdjustment>()?.Activate();
            colposcopeCamera.enabled = true;
            playerCamera.enabled = false;
            onBoardingManager?.TurnOffAllCallouts();
            // onBoardingManager?.PauseNarration();
        }

        private void SwitchToMainView()
        {
            isLookingThrough = false;

            colposcopeCamera.GetComponent<ZoomAdjustment>()?.Deactivate();
            playerCamera.enabled = true;
            colposcopeCamera.enabled = false;
            if (onBoardingManager != null)
            {
                onBoardingManager.UpdateOnbordingState(onBoardingManager.CurrentState);
                // onBoardingManager.ResumeNarration();
            }
        }
        
        #if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (isLookingThrough && headTransform != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(virtualHeadPosition, 0.02f);
                
                Gizmos.color = Color.red;
                Gizmos.DrawLine(virtualHeadPosition, headTransform.position);

                Gizmos.color = new Color(1, 0, 0, 0.1f);
                Gizmos.DrawWireSphere(virtualHeadPosition, breakDistance);
                
                Gizmos.color = Color.blue;
                Gizmos.DrawRay(headTransform.position, headTransform.forward * 0.2f);
                
                Gizmos.color = Color.green;
                Gizmos.DrawRay(virtualHeadPosition, virtualHeadRotation * Vector3.forward * 0.2f);
            }
        }
        #endif
    }
}
