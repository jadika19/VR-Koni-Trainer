using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using VContainer.Unity;
using VR_Koni.Core;
using VR_Koni.Core.Services;
using VR_Koni.Infrastructure;
using VR_Koni.Features.Study;
using VR_Koni.Infrastructure.Services;

namespace VR_Koni.Services
{
    public class ApplicationNavigationService : INavigationService
    {
        private readonly LifetimeScope rootScope;
        private readonly ApplicationManager applicationManager;
        private readonly IPatientSelectionService patientSelectionService;
        private readonly ISessionService sessionService;
        private readonly IPlatformService platformService;
        private string activeMainScene;
        private string activeSecondaryScene;
        private MainMenuTarget? pending;
        private bool pendingLogin;
        private AppMode currentMode = AppMode.Unknown;
        private NavigationTransition activeTransition = NavigationTransition.None;
        private NavigationContext activeContext = NavigationContext.Unknown;

        private enum AppMode
        {
            Unknown,
            Login,
            MainMenu,
            Operation
        }

        private enum NavigationTransition
        {
            None,
            ToLogin,
            ToMainMenu,
            ToOperation
        }

        public MainMenuTarget? PendingMainMenuTarget
        {
            get
            {
                MainMenuTarget? target = pending;
                pending = null;
                return target;
            }
        }

        public ApplicationNavigationService(
            LifetimeScope rootScope,
            ApplicationManager applicationManager,
            IPatientSelectionService patientSelectionService,
            ISessionService sessionService,
            IPlatformService platformService)
        {
            this.rootScope = rootScope;
            this.applicationManager = applicationManager;
            this.patientSelectionService = patientSelectionService;
            this.sessionService = sessionService;
            this.platformService = platformService;
            sessionService.OnLoggedOut += () => StudyLogger.EndSession("logout");
        }

        public bool ConsumePendingLogin()
        {
            bool value = pendingLogin;
            pendingLogin = false;
            return value;
        }

        public void NavigateToLogin(NavigationContext context = NavigationContext.Unknown)
        {
            if (IsNavigationRunning(nameof(NavigateToLogin))) return;
            pending = null;
            pendingLogin = true;
            sessionService.Logout();
            StartNavigation(
                NavigateToConsultationRoom(AppMode.Login, context),
                NavigationTransition.ToLogin,
                context,
                nameof(NavigateToLogin));
        }

        public void NavigateToMainMenu(
            MainMenuTarget target,
            NavigationContext context = NavigationContext.Unknown)
        {
            if (IsNavigationRunning(nameof(NavigateToMainMenu))) return;

            StudyLogger.Log(StudyEventType.NavigationEvent, $"target=MainMenu_{target},context={context}");
            pending = target;
            pendingLogin = false;
            StartNavigation(
                NavigateToConsultationRoom(AppMode.MainMenu, context),
                NavigationTransition.ToMainMenu,
                context,
                nameof(NavigateToMainMenu));
        }

        public void NavigateToOperation(NavigationContext context = NavigationContext.Unknown)
        {
            if (!platformService.CanRunOperation)
            {
                Debug.LogWarning("[Navigation] Operation ignored: platform cannot run operations.");
                return;
            }

            if (IsNavigationRunning(nameof(NavigateToOperation))) return;

            StudyLogger.Log(StudyEventType.NavigationEvent, $"target=Operation,context={context}");
            StartNavigation(
                NavigateToOperationRoutine(context),
                NavigationTransition.ToOperation,
                context,
                nameof(NavigateToOperation));
        }

        private bool IsNavigationRunning(string operationName)
        {
            if (activeTransition != NavigationTransition.None)
            {
                Debug.LogWarning(
                    $"[ApplicationNavigationService] Ignoring {operationName}; {activeTransition} ({activeContext}) is already running from {currentMode}.");
                return true;
            }

            return false;
        }

        private void StartNavigation(
            IEnumerator routine,
            NavigationTransition transition,
            NavigationContext context,
            string operationName)
        {
            try
            {
                activeTransition = transition;
                activeContext = context;
                applicationManager.StartIEnumerator(routine);
            }
            catch (Exception e)
            {
                activeTransition = NavigationTransition.None;
                activeContext = NavigationContext.Unknown;
                Debug.LogError($"[ApplicationNavigationService] {operationName} failed to start: {e.Message}");
            }
        }

        private IEnumerator NavigateToConsultationRoom(
            AppMode targetMode,
            NavigationContext context)
        {
            try
            {
                yield return UnloadActiveScenes();

                using (LifetimeScope.EnqueueParent(rootScope))
                    yield return SceneHelper.LoadScene("ConsultationRoom", LoadSceneMode.Additive);

                activeMainScene = "ConsultationRoom";
                currentMode = targetMode;
            }
            finally
            {
                activeTransition = NavigationTransition.None;
                activeContext = NavigationContext.Unknown;
            }
        }

        private IEnumerator UnloadActiveScenes()
        {
            if (!string.IsNullOrEmpty(activeSecondaryScene))
            {
                yield return SceneHelper.UnloadScene(activeSecondaryScene);
                activeSecondaryScene = null;
            }

            if (!string.IsNullOrEmpty(activeMainScene))
            {
                yield return SceneHelper.UnloadScene(activeMainScene);
                activeMainScene = null;
            }
        }

        private IEnumerator NavigateToOperationRoutine(NavigationContext context)
        {
            try
            {
                if (patientSelectionService.SelectedPatient == null)
                {
                    Debug.LogWarning("[ApplicationNavigationService] No selected patient available before operation load.");
                }
                
                yield return UnloadActiveScenes();
                
                yield return EnsureXrLoaderInitialized();
                
                using (LifetimeScope.EnqueueParent(rootScope))
                {
                    StartXrSubsystems();
                    
                    yield return SceneHelper.LoadScene("VR_OperationRoom", LoadSceneMode.Additive);
                    activeSecondaryScene = "VR_OperationRoom";
                }

                currentMode = AppMode.Operation;
            }
            finally
            {
                activeTransition = NavigationTransition.None;
                activeContext = NavigationContext.Unknown;
            }
        }

        private IEnumerator EnsureXrLoaderInitialized()
        {
            var xr = XRGeneralSettings.Instance?.Manager;
            if (xr == null)
            {
                Debug.LogWarning("[ApplicationNavigationService] XR manager is not available; continuing without XR subsystems.");
                yield break;
            }

            if (!xr.isInitializationComplete || xr.activeLoader == null)
            {
                Debug.Log("[ApplicationNavigationService] XR loader not initialized; initializing now.");
                yield return xr.InitializeLoader();
            }
            else
            {
                Debug.Log("[ApplicationNavigationService] XR loader already initialized, reusing for StartSubsystems.");
            }
        }

        private static void StartXrSubsystems()
        {
            var xr = XRGeneralSettings.Instance?.Manager;
            if (xr == null)
            {
                Debug.LogWarning("[ApplicationNavigationService] XR manager is not available; continuing without XR subsystems.");
                return;
            }

            if (xr.activeLoader == null)
            {
                Debug.LogWarning("[ApplicationNavigationService] XR loader is not available; continuing without XR subsystems.");
                return;
            }
            
            xr.StartSubsystems();
        }
    }
}
