using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using VContainer.Unity;
using VR_Koni.Core.Services;
using VR_Koni.UserData;

namespace VR_Koni.Services
{
    public class ApplicationNavigationService : INavigationService
    {
        private readonly LifetimeScope rootScope;
        private readonly IPatientSelectionService patientSelectionService;
        private readonly ISessionService sessionService;
        private MainMenuTarget? pending;
        private bool pendingLogin;
        private bool isNavigating;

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
            ApplicationManager.SetNavigationService(this);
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
            DataManager.Instance?.LogOutCurrentUser();
            ApplicationManager.IsLoggedIn = false;
            StartNavigation(NavigateToConsultationRoom(), nameof(NavigateToLogin));
        }

        public void NavigateToMainMenu(MainMenuTarget? target = null)
        {
            if (IsNavigationRunning(nameof(NavigateToMainMenu))) return;

            pending = target ?? MainMenuTarget.Home;
            pendingLogin = false;
            StartNavigation(NavigateToConsultationRoom(), nameof(NavigateToMainMenu));
        }

        public void NavigateToOperation()
        {
            if (IsNavigationRunning(nameof(NavigateToOperation))) return;

            StartNavigation(NavigateToOperationRoutine(), nameof(NavigateToOperation));
        }

        private bool IsNavigationRunning(string operationName)
        {
            if (isNavigating)
            {
                Debug.LogWarning($"[ApplicationNavigationService] Ignoring {operationName}; navigation is already running.");
                return true;
            }

            return false;
        }

        private void StartNavigation(IEnumerator routine, string operationName)
        {
            try
            {
                isNavigating = true;
                ApplicationManager.StartIEnumerator(routine);
            }
            catch (Exception e)
            {
                isNavigating = false;
                Debug.LogError($"[ApplicationNavigationService] {operationName} failed to start: {e.Message}");
            }
        }

        private IEnumerator NavigateToConsultationRoom()
        {
            try
            {
                var xr = XRGeneralSettings.Instance?.Manager;
                if (xr != null && xr.isInitializationComplete)
                {
                    xr.StopSubsystems();
                    xr.DeinitializeLoader();
                }

                if (!SceneManager.GetSceneByName("ConsultationRoom").isLoaded)
                {
                    using (LifetimeScope.EnqueueParent(rootScope))
                        yield return SceneHelper.LoadScene("ConsultationRoom", LoadSceneMode.Single);
                }
            }
            finally
            {
                isNavigating = false;
            }
        }

        private IEnumerator NavigateToOperationRoutine()
        {
            try
            {
                if (patientSelectionService.SelectedPatient == null)
                {
                    Debug.LogWarning("[ApplicationNavigationService] No selected patient available before operation load.");
                }

                var xr = XRGeneralSettings.Instance?.Manager;
                if (xr != null)
                {
                    if (!xr.isInitializationComplete)
                    {
                        Debug.Log("[ApplicationNavigationService] Initializing XR loader.");
                        yield return xr.InitializeLoader();
                    }
                    else
                    {
                        Debug.Log("[ApplicationNavigationService] XR loader already initialized; skipping InitializeLoader.");
                    }

                    if (xr.activeLoader != null)
                    {
                        Debug.Log("[ApplicationNavigationService] Starting XR subsystems.");
                        xr.StartSubsystems();
                    }
                    else
                    {
                        Debug.LogWarning("[ApplicationNavigationService] XR loader is not available; continuing without XR subsystems.");
                    }
                }
                else
                {
                    Debug.LogWarning("[ApplicationNavigationService] XR manager is not available; continuing without XR subsystems.");
                }

                using (LifetimeScope.EnqueueParent(rootScope))
                {
                    yield return SceneHelper.LoadScene("VR_MainScene", LoadSceneMode.Single);
                    yield return SceneHelper.LoadScene("VR_OperationRoom");
                }
            }
            finally
            {
                isNavigating = false;
            }
        }
    }
}
