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
        private const string Trace = "[VRKONI_FLOW]";

        private readonly LifetimeScope rootScope;
        private readonly IPatientSelectionService patientSelectionService;
        private readonly ISessionService sessionService;
        private MainMenuTarget? pending;
        private bool isNavigating;

        public MainMenuTarget? PendingMainMenuTarget
        {
            get
            {
                MainMenuTarget? target = pending;
                Debug.Log($"{Trace} PendingMainMenuTarget consume target={target?.ToString() ?? "null"}");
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

        public void NavigateToLogin()
        {
            Debug.Log($"{Trace} NavigateToLogin requested isNavigating={isNavigating}");
            if (IsNavigationRunning(nameof(NavigateToLogin))) return;

            pending = null;
            sessionService.Logout();
            StartNavigation(NavigateToConsultationRoom(), nameof(NavigateToLogin));
        }

        public void NavigateToMainMenu(MainMenuTarget? target = null)
        {
            Debug.Log($"{Trace} NavigateToMainMenu requested target={target?.ToString() ?? "null"} isNavigating={isNavigating}");
            if (IsNavigationRunning(nameof(NavigateToMainMenu))) return;

            pending = target;
            StartNavigation(NavigateToConsultationRoom(), nameof(NavigateToMainMenu));
        }

        public void NavigateToOperation()
        {
            Debug.Log($"{Trace} NavigateToOperation requested isNavigating={isNavigating}");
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
                Debug.Log($"{Trace} {operationName} start");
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
                Debug.Log($"{Trace} NavigateToConsultationRoom begin loaded={SceneManager.GetSceneByName("ConsultationRoom").isLoaded}");
                var xr = XRGeneralSettings.Instance?.Manager;
                if (xr != null && xr.isInitializationComplete)
                {
                    Debug.Log($"{Trace} NavigateToConsultationRoom stop XR");
                    xr.StopSubsystems();
                    xr.DeinitializeLoader();
                }

                if (!SceneManager.GetSceneByName("ConsultationRoom").isLoaded)
                {
                    Debug.Log($"{Trace} NavigateToConsultationRoom load ConsultationRoom");
                    using (LifetimeScope.EnqueueParent(rootScope))
                        yield return SceneHelper.LoadScene("ConsultationRoom", LoadSceneMode.Single);
                }
                Debug.Log($"{Trace} NavigateToConsultationRoom end active={SceneManager.GetActiveScene().name}");
            }
            finally
            {
                isNavigating = false;
                Debug.Log($"{Trace} NavigateToConsultationRoom clear isNavigating");
            }
        }

        private IEnumerator NavigateToOperationRoutine()
        {
            try
            {
                Debug.Log($"{Trace} NavigateToOperationRoutine begin active={SceneManager.GetActiveScene().name}");
                var selectedPatient = patientSelectionService.SelectedPatient;
                if (selectedPatient != null)
                {
                    DataManager.Instance.CancerText = selectedPatient.CervixCancerTexture;
                }
                else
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
                    Debug.Log($"{Trace} NavigateToOperationRoutine load VR_MainScene");
                    yield return SceneHelper.LoadScene("VR_MainScene", LoadSceneMode.Single);
                    Debug.Log($"{Trace} NavigateToOperationRoutine load VR_OperationRoom");
                    yield return SceneHelper.LoadScene("VR_OperationRoom");
                }
                Debug.Log($"{Trace} NavigateToOperationRoutine end active={SceneManager.GetActiveScene().name}");
            }
            finally
            {
                isNavigating = false;
                Debug.Log($"{Trace} NavigateToOperationRoutine clear isNavigating");
            }
        }
    }
}
