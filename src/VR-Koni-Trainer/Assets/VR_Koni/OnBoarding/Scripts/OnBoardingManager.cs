using UnityEngine;
using System;
using VContainer;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;

namespace VR_Koni.OnBoarding
{
    public class OnBoardingManager : MonoBehaviour
    {
        public event Action<OnBoardingState> OnBoardingStateChanged;

        private int onboardingProgress;
        private ISessionService sessionService;
        private IPreferencesRepository prefsRepo;
        private GameManager gameManager;
        private IOperationFlowService operationFlowService;
        private GameObject screenObject;
        
        private OnBoardingState _currentState;
        public OnBoardingState CurrentState => _currentState;
        private bool isLeftHanded;
        private OutlineManager[] outlineManagers;
        private bool isOutlineFunctional = true;
        private bool isAllCalloutsActive;
        
        private bool isTutorialActive = false;
        private bool isDebugModeActive = false;
        public bool IsTutorialActive => isTutorialActive;
        
        public enum OnBoardingState
        {
            Lesson_Start,
            Lesson_Reset,
            Lesson_Menu,
            Lesson_Movement,
            Lesson_Chair,
            Lesson_Colposcope,
            Lesson_Colposcope_Zoom,
            Lesson_Sling_Grab,
            Lesson_Sling_Reach_Around,
            Lesson_Overview,
            Lesson_Sling_Cut,
            Lesson_Cutout,
            Lesson_Lletz,
        }

        //Callouts Offhand
        private Callout calloutAffordanceMove;
        private Callout calloutAffordanceOffhandJoystick;
        private Callout calloutAffordanceZoomIn;
        private Callout calloutAffordanceZoomOut;
        private Callout calloutAffordanceOffhandResetPosition;
        
        // Callouts Mainhand
        private Callout calloutAffordanceGrab;
        private Callout calloutAffordanceTrigger;
        private Callout calloutAffordanceTriggerUI;
        private Callout calloutAffordanceAdjustViewDirection;
        private Callout calloutAffordanceTeleport;
        private Callout calloutAffordanceMainhandJoystick;
        private Callout calloutAffordanceMainhandResetPosition;
        private Callout calloutAffordanceMenu;

        
        [Header("Left Hand - Righthanded")]
        [SerializeField] private GameObject affordanceLeftMoveRighthanded;
        [SerializeField] private GameObject affordanceLeftJoystickRighthanded;
        [SerializeField] private GameObject affordanceLeftZoomInRighthanded;
        [SerializeField] private GameObject affordanceLeftZoomOutRighthanded;
        [SerializeField] private GameObject affordanceLeftResetPositionRighthanded;
        
        [Header("Right Hand - Righthanded")]
        [SerializeField] private GameObject affordanceRightGrabRighthanded;
        [SerializeField] private GameObject affordanceRightTriggerRighthanded;
        [SerializeField] private GameObject affordanceRightTriggerUIRighthanded;
        [SerializeField] private GameObject affordanceAdjustViewDirectionRighthanded;
        [SerializeField] private GameObject affordanceRightTeleportRighthanded;
        [SerializeField] private GameObject affordanceRightJoystickRighthanded;
        [SerializeField] private GameObject affordanceRightResetPositionRighthanded;
        [SerializeField] private GameObject affordanceRightMenuRighthanded;
        
        [Header("Left Hand - Lefthanded")]
        [SerializeField] private GameObject affordanceLeftGrabLefthanded;
        [SerializeField] private GameObject affordanceLeftTriggerLefthanded;
        [SerializeField] private GameObject affordanceLeftTriggerUILefthanded;
        [SerializeField] private GameObject affordanceAdjustViewDirectionLefthanded;
        [SerializeField] private GameObject affordanceLeftTeleportLefthanded;
        [SerializeField] private GameObject affordanceLeftJoystickLefthanded;
        [SerializeField] private GameObject affordanceLeftResetPositionLefthanded;
        [SerializeField] private GameObject affordanceLeftMenuLefthanded;
        
        [Header("Right Hand - Lefthanded")]
        [SerializeField] private GameObject affordanceRightMoveLefthanded;
        [SerializeField] private GameObject affordanceRightJoystickLefthanded;
        [SerializeField] private GameObject affordanceRightZoomInLefthanded;
        [SerializeField] private GameObject affordanceRightZoomOutLefthanded;
        [SerializeField] private GameObject affordanceRightResetPositionLefthanded;
        
        private Callout[] _allCallouts;

        [Inject]
        public void Construct(
            ISessionService sessionService,
            IPreferencesRepository prefsRepo,
            GameManager gameManager,
            IOperationFlowService operationFlowService)
        {
            this.sessionService = sessionService;
            this.prefsRepo = prefsRepo;
            this.gameManager = gameManager;
            this.operationFlowService = operationFlowService;
        }

        private void Awake()
        {
            OnBoardingStateChanged += HandleOnBoardingStateChanged;
        }

        private void OnDestroy()
        {
            SaveOnBoardingStatusOnLeaving();
            OnBoardingStateChanged -= HandleOnBoardingStateChanged;
            if (gameManager != null)
            {
                gameManager.OnRestartOperation -= SaveOnBoardingStatusOnLeaving;
                gameManager.OnGameStateChanged -= HandleGameStateChanged;
            }
        }

        private void HandleGameStateChanged(GameManager.GameState newState)
        {
            switch (newState)
            {
                case GameManager.GameState.OperationDone:
                    SetScreenActive(false);
                    UpdateOnbordingState(OnBoardingState.Lesson_Cutout);
                    break;
                case GameManager.GameState.OperationFailed:
                case GameManager.GameState.OperationFailedWithCutout:
                    SetScreenActive(false);
                    break;
                case GameManager.GameState.OperationOngoing:
                    SetScreenActive(!OnboardingProgress.IsCompleted(onboardingProgress));
                    break;
            }
        }

        private void HandleOnBoardingStateChanged(OnBoardingState newState)
        {
            TurnOffAllCallouts();
            DeactivateAllOutlines();
            
            switch (newState)
            {
                case OnBoardingState.Lesson_Start:
                    calloutAffordanceTriggerUI.TurnOnStuff();
                    break;

                case OnBoardingState.Lesson_Reset:
                    calloutAffordanceTriggerUI.TurnOnStuff();
                    calloutAffordanceMainhandResetPosition.TurnOnStuff();
                    calloutAffordanceOffhandResetPosition.TurnOnStuff();
                    break;
                
                case OnBoardingState.Lesson_Menu:
                    calloutAffordanceTriggerUI.TurnOnStuff();
                    calloutAffordanceMenu.TurnOnStuff();
                    break;

                case OnBoardingState.Lesson_Movement:
                    calloutAffordanceMainhandJoystick.TurnOnStuff();
                    calloutAffordanceAdjustViewDirection.TurnOnStuff();
                    calloutAffordanceTeleport.TurnOnStuff();
                    calloutAffordanceOffhandJoystick.TurnOnStuff();
                    calloutAffordanceMove.TurnOnStuff();
                    break;

                case OnBoardingState.Lesson_Chair:
                    if (isOutlineFunctional) outlineManagers[0].EnableOutline();
                    calloutAffordanceTriggerUI.TurnOnStuff();
                    break;
                
                case OnBoardingState.Lesson_Colposcope:
                    break;
                
                case OnBoardingState.Lesson_Colposcope_Zoom:
                    calloutAffordanceZoomIn.TurnOnStuff();
                    calloutAffordanceZoomOut.TurnOnStuff();
                    break;
                
                case OnBoardingState.Lesson_Sling_Grab:
                    if (isOutlineFunctional) outlineManagers[1].EnableOutline();
                    calloutAffordanceGrab.TurnOnStuff();
                    break;
                
                case OnBoardingState.Lesson_Sling_Reach_Around:
                    calloutAffordanceGrab.TurnOnStuff();
                    calloutAffordanceTrigger.TurnOnStuff();
                    break;
                
                case OnBoardingState.Lesson_Overview:
                    TurnOnAllCallouts();
                    break;
                
                case OnBoardingState.Lesson_Sling_Cut:
                    calloutAffordanceTrigger.TurnOnStuff();
                    calloutAffordanceZoomIn.TurnOnStuff();
                    calloutAffordanceZoomOut.TurnOnStuff();
                    break;
                
                case OnBoardingState.Lesson_Cutout:
                    calloutAffordanceGrab.TurnOnStuff();
                    break;
                
                case OnBoardingState.Lesson_Lletz:
                    calloutAffordanceTriggerUI.TurnOnStuff();
                    break;
            }
        }
        
        public void UpdateOnbordingState(OnBoardingState newState)
        {
            if (isTutorialActive)
            {
                _currentState = newState;

                if (!OnboardingProgress.IsCompletionState(_currentState))
                {
                    SaveOnboardingProgress(OnboardingProgress.FromState(newState));
                }

                OnBoardingStateChanged?.Invoke(newState);
            }
        }
        
        
        public void SlingGrabbed()
        {
            TurnOffAllCallouts();
            
            if (isTutorialActive && _currentState == OnBoardingState.Lesson_Sling_Grab)
            {
                UpdateOnbordingState(OnBoardingState.Lesson_Sling_Reach_Around);
            }
        }

        void Start()
        {
            int persistedProgress = sessionService.CurrentUser?.Preferences?.IsOnboardingCompleted
                                 ?? OnboardingProgress.NotStarted;
            onboardingProgress = OnboardingProgress.ConsumePendingLaunchProgress(
                persistedProgress,
                out bool consumedPendingProgress);
            if (consumedPendingProgress && OnboardingProgress.ShouldPersistMenuChoice(onboardingProgress))
                SaveOnboardingProgress(onboardingProgress);
            isLeftHanded = sessionService.CurrentUser?.Preferences?.IsLeftHanded ?? false;
            screenObject = transform.Find("Screen")?.gameObject;
            gameManager.OnRestartOperation += SaveOnBoardingStatusOnLeaving;
            gameManager.OnGameStateChanged += HandleGameStateChanged;

            if (isLeftHanded)
            {
                calloutAffordanceMove = affordanceRightMoveLefthanded.GetComponent<Callout>();
                calloutAffordanceOffhandJoystick = affordanceLeftJoystickLefthanded.GetComponent<Callout>();
                calloutAffordanceGrab = affordanceLeftGrabLefthanded.GetComponent<Callout>();
                calloutAffordanceTrigger = affordanceLeftTriggerLefthanded.GetComponent<Callout>();
                calloutAffordanceTeleport = affordanceLeftTeleportLefthanded.GetComponent<Callout>();
                calloutAffordanceAdjustViewDirection = affordanceAdjustViewDirectionLefthanded.GetComponent<Callout>();
                calloutAffordanceMainhandJoystick = affordanceRightJoystickLefthanded.GetComponent<Callout>();
                calloutAffordanceZoomIn = affordanceRightZoomInLefthanded.GetComponent<Callout>();
                calloutAffordanceZoomOut = affordanceRightZoomOutLefthanded.GetComponent<Callout>();
                calloutAffordanceOffhandResetPosition = affordanceLeftResetPositionLefthanded.GetComponent<Callout>();
                calloutAffordanceMainhandResetPosition = affordanceRightResetPositionLefthanded.GetComponent<Callout>();
                calloutAffordanceMenu = affordanceLeftMenuLefthanded.GetComponent<Callout>();
                calloutAffordanceTriggerUI = affordanceLeftTriggerUILefthanded.GetComponent<Callout>();
            }
            else
            {
                calloutAffordanceMove = affordanceLeftMoveRighthanded.GetComponent<Callout>();
                calloutAffordanceOffhandJoystick = affordanceLeftJoystickRighthanded.GetComponent<Callout>();
                calloutAffordanceGrab = affordanceRightGrabRighthanded.GetComponent<Callout>();
                calloutAffordanceTrigger = affordanceRightTriggerRighthanded.GetComponent<Callout>();
                calloutAffordanceTeleport = affordanceRightTeleportRighthanded.GetComponent<Callout>();
                calloutAffordanceAdjustViewDirection = affordanceAdjustViewDirectionRighthanded.GetComponent<Callout>();
                calloutAffordanceMainhandJoystick = affordanceRightJoystickRighthanded.GetComponent<Callout>();
                calloutAffordanceZoomIn = affordanceLeftZoomInRighthanded.GetComponent<Callout>();
                calloutAffordanceZoomOut = affordanceLeftZoomOutRighthanded.GetComponent<Callout>();
                calloutAffordanceOffhandResetPosition = affordanceLeftResetPositionRighthanded.GetComponent<Callout>();
                calloutAffordanceMainhandResetPosition = affordanceRightResetPositionRighthanded.GetComponent<Callout>();
                calloutAffordanceMenu = affordanceRightMenuRighthanded.GetComponent<Callout>();
                calloutAffordanceTriggerUI = affordanceRightTriggerUIRighthanded.GetComponent<Callout>();
            }

            _allCallouts = new[]
            {
                calloutAffordanceMove,
                calloutAffordanceOffhandJoystick,
                calloutAffordanceGrab,
                calloutAffordanceTrigger,
                calloutAffordanceTeleport,
                calloutAffordanceAdjustViewDirection,
                calloutAffordanceMainhandJoystick,
                calloutAffordanceZoomIn,
                calloutAffordanceZoomOut,
                calloutAffordanceOffhandResetPosition,
                calloutAffordanceMainhandResetPosition,
                calloutAffordanceMenu,
                calloutAffordanceTriggerUI,
            };

            outlineManagers = GetComponents<OutlineManager>();
            
            if (outlineManagers.Length < 2 || outlineManagers.Length >= 3)
            {
                Debug.LogError("Es wurden nicht genau zwei OutlineManager-Instanzen gefunden!");
                isOutlineFunctional = false;
            }

            SetScreenActive(!OnboardingProgress.IsCompleted(onboardingProgress));
            StartTutorialFromProgress();
        }

        private void StartTutorialFromProgress()
        {
            if (isDebugModeActive) UpdateOnbordingState(OnBoardingState.Lesson_Start);

            if (OnboardingProgress.TryGetResumeState(onboardingProgress, out OnBoardingState newState))
            {
                isTutorialActive = true;
                
                UpdateOnbordingState(newState);
            }
        }

        public void TurnOffAllCallouts()
        {
            if (_allCallouts == null) return;

            foreach (var c in _allCallouts)
            {
                if (c != null)
                    c.TurnOffStuff();
            }
            
            isAllCalloutsActive = false;
        }

        private void TurnOnAllCallouts()
        {
            if (_allCallouts == null) return;

            foreach (var c in _allCallouts)
            {
                if (c != null)
                    c.TurnOnStuff();
            }

            isAllCalloutsActive = true;
        }

        public void ToggleAllCallouts()
        {
            isAllCalloutsActive = !isAllCalloutsActive;
            
            if (isTutorialActive)
            {
                if (isAllCalloutsActive)
                {
                    TurnOnAllCallouts();
                }
                else
                {
                    HandleOnBoardingStateChanged(_currentState);
                    isAllCalloutsActive = false;
                }
            }
            else
            {
                if (isAllCalloutsActive) TurnOnAllCallouts();
                else TurnOffAllCallouts();
            }
        }

        
        public void DeactivateAllOutlines()
        {
            if (isOutlineFunctional && outlineManagers != null && outlineManagers.Length >= 2)
            {
                outlineManagers[0]?.DisableOutline();
                outlineManagers[1]?.DisableOutline();
            }
        }

        public void SaveOnBoardingStatusOnLeaving()
        {
            if (isTutorialActive)
            {
                if (_currentState == OnBoardingState.Lesson_Cutout || _currentState == OnBoardingState.Lesson_Lletz)
                {
                    SaveOnboardingProgress(OnboardingProgress.Completed);
                }
            }
        }

        public void PrepareForOperationExit()
        {
            SaveOnBoardingStatusOnLeaving();
            TurnOffAllCallouts();
            DeactivateAllOutlines();
            SetScreenActive(false);
        }
        
        public void SkipOnBoarding()
        {
            SaveOnboardingProgress(OnboardingProgress.Completed);
            isTutorialActive = false;
            SetScreenActive(false);

            operationFlowService.RepeatOperation(OperationFlowContext.OnboardingSkip);
        }

        private void SetScreenActive(bool active)
        {
            if (screenObject == null)
                screenObject = transform.Find("Screen")?.gameObject;

            if (screenObject != null)
                screenObject.SetActive(active);
        }

        private void SaveOnboardingProgress(int progress)
        {
            onboardingProgress = progress;

            var user = sessionService.CurrentUser;
            if (user != null)
                user.Preferences.IsOnboardingCompleted = progress;

            SaveCurrentUserPreferences();
        }

        private async void SaveCurrentUserPreferences()
        {
            var user = sessionService.CurrentUser;
            if (user == null) return;

            try
            {
                await prefsRepo.SaveAsync(user.Username, user.Preferences);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OnBoardingManager] Failed to save prefs: {ex}");
            }
        }
    }
}
