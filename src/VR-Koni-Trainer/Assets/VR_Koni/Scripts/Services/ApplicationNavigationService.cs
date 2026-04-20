using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using VContainer.Unity;
using VR_Koni.Core.Services;

namespace VR_Koni.Services
{
    public class ApplicationNavigationService : INavigationService
    {
        private readonly LifetimeScope rootScope;
        private readonly IPatientSelectionService patientSelectionService;
        private readonly ISessionService sessionService;
        private MainMenuTarget? pending;
        private bool pendingLogin;
        private AppMode currentMode = AppMode.Unknown;
        private NavigationTransition activeTransition = NavigationTransition.None;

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
            IPatientSelectionService patientSelectionService,
            ISessionService sessionService)
        {
            this.rootScope = rootScope;
            this.patientSelectionService = patientSelectionService;
            this.sessionService = sessionService;
        }

        public bool ConsumePendingLogin()
        {
            bool value = pendingLogin;
            pendingLogin = false;
            return value;
        }

        public void NavigateToLogin()
        {
            if (IsNavigationRunning(nameof(NavigateToLogin))) return;

            pending = null;
            pendingLogin = true;
            sessionService.Logout();
            StartNavigation(
                NavigateToConsultationRoom(AppMode.Login),
                NavigationTransition.ToLogin,
                nameof(NavigateToLogin));
        }

        public void NavigateToMainMenu(MainMenuTarget target)
        {
            if (IsNavigationRunning(nameof(NavigateToMainMenu))) return;

            pending = target;
            pendingLogin = false;
            StartNavigation(
                NavigateToConsultationRoom(AppMode.MainMenu),
                NavigationTransition.ToMainMenu,
                nameof(NavigateToMainMenu));
        }

        public void NavigateToOperation()
        {
            if (IsNavigationRunning(nameof(NavigateToOperation))) return;

            StartNavigation(
                NavigateToOperationRoutine(),
                NavigationTransition.ToOperation,
                nameof(NavigateToOperation));
        }

        private bool IsNavigationRunning(string operationName)
        {
            if (activeTransition != NavigationTransition.None)
            {
                Debug.LogWarning(
                    $"[ApplicationNavigationService] Ignoring {operationName}; {activeTransition} is already running from {currentMode}.");
                return true;
            }

            return false;
        }

        private void StartNavigation(
            IEnumerator routine,
            NavigationTransition transition,
            string operationName)
        {
            try
            {
                activeTransition = transition;
                ApplicationManager.StartIEnumerator(routine);
            }
            catch (Exception e)
            {
                activeTransition = NavigationTransition.None;
                Debug.LogError($"[ApplicationNavigationService] {operationName} failed to start: {e.Message}");
            }
        }

        private IEnumerator NavigateToConsultationRoom(AppMode targetMode)
        {
            try
            {
                StopXrForConsultationRoomIfNeeded();

                if (!SceneManager.GetSceneByName("ConsultationRoom").isLoaded)
                {
                    using (LifetimeScope.EnqueueParent(rootScope))
                        yield return SceneHelper.LoadScene("ConsultationRoom", LoadSceneMode.Single);
                }

                currentMode = targetMode;
            }
            finally
            {
                activeTransition = NavigationTransition.None;
            }
        }

        private static void StopXrForConsultationRoomIfNeeded()
        {
            var xr = XRGeneralSettings.Instance?.Manager;
            if (xr == null || !xr.isInitializationComplete)
                return;

            if (ShouldKeepXrRunningInConsultationRoom())
                return;

            Debug.Log("[ApplicationNavigationService] Stopping and deinitializing XR for ConsultationRoom.");
            xr.StopSubsystems();
            xr.DeinitializeLoader();
        }

        private static bool ShouldKeepXrRunningInConsultationRoom()
        {
            return Application.platform == RuntimePlatform.Android;
        }

        private IEnumerator NavigateToOperationRoutine()
        {
            try
            {
                if (patientSelectionService.SelectedPatient == null)
                {
                    Debug.LogWarning("[ApplicationNavigationService] No selected patient available before operation load.");
                }

                yield return EnsureXrLoaderInitialized();

                using (LifetimeScope.EnqueueParent(rootScope))
                {
                    yield return SceneHelper.LoadScene("VR_MainScene", LoadSceneMode.Single);
                    yield return SceneHelper.LoadScene("VR_OperationRoom");
                }

                StartXrSubsystems();
                currentMode = AppMode.Operation;
            }
            finally
            {
                activeTransition = NavigationTransition.None;
            }
        }

        private static IEnumerator EnsureXrLoaderInitialized()
        {
            var xr = XRGeneralSettings.Instance?.Manager;
            if (xr == null)
            {
                Debug.LogWarning("[ApplicationNavigationService] XR manager is not available; continuing without XR subsystems.");
                yield break;
            }

            if (!xr.isInitializationComplete)
            {
                Debug.Log("[ApplicationNavigationService] Initializing XR loader.");
                yield return xr.InitializeLoader();
            }
            else
            {
                Debug.Log("[ApplicationNavigationService] XR loader already initialized; skipping InitializeLoader.");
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

            Debug.Log("[ApplicationNavigationService] Starting XR subsystems.");
            xr.StartSubsystems();
        }
    }
}
