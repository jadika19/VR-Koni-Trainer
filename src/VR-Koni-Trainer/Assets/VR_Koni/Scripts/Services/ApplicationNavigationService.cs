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
        private MainMenuTarget? pending;

        public MainMenuTarget? PendingMainMenuTarget
        {
            get { MainMenuTarget? target = pending; pending = null; return target; }
        }

        public ApplicationNavigationService(
            LifetimeScope rootScope,
            IPatientSelectionService patientSelectionService)
        {
            this.rootScope = rootScope;
            this.patientSelectionService = patientSelectionService;
        }

        public void NavigateToLogin()
        {
            try
            {
                pending = null;
                ApplicationManager.StartIEnumerator(NavigateToConsultationRoom());
            }
            catch (Exception e) { Debug.LogError($"[ApplicationNavigationService] NavigateToLogin failed: {e.Message}"); }
        }

        public void NavigateToMainMenu(MainMenuTarget? target = null)
        {
            try
            {
                pending = target;
                ApplicationManager.StartIEnumerator(NavigateToConsultationRoom());
            }
            catch (Exception e) { Debug.LogError($"[ApplicationNavigationService] NavigateToMainMenu failed: {e.Message}"); }
        }

        public void NavigateToOperation()
        {
            try
            {
                ApplicationManager.StartIEnumerator(NavigateToOperationRoutine());
            }
            catch (Exception e) { Debug.LogError($"[ApplicationNavigationService] NavigateToOperation failed: {e.Message}"); }
        }

        private IEnumerator NavigateToConsultationRoom()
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

        private IEnumerator NavigateToOperationRoutine()
        {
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
                yield return SceneHelper.LoadScene("VR_MainScene", LoadSceneMode.Single);
                yield return SceneHelper.LoadScene("VR_OperationRoom");
            }
        }
    }
}
