using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using VContainer.Unity;
using VR_Koni.Core.Services;
using VR_Koni.UserData;

namespace VR_Koni.Infrastructure.Services
{
    /// <summary>
    /// Implements scene transitions via Unity SceneManager and holds a pending
    /// MainMenu tab target between scene changes.
    /// Operation loads start XR before entering VR_MainScene / VR_OperationRoom;
    /// consultation loads stop XR before returning to the 2D UI scene.
    /// </summary>
    public class NavigationService : INavigationService
    {
        private readonly LifetimeScope rootScope;
        private readonly IPatientSelectionService patientSelectionService;
        private MainMenuTarget? pending;

        /// <inheritdoc/>
        public MainMenuTarget? PendingMainMenuTarget
        {
            get { MainMenuTarget? t = pending; pending = null; return t; }
        }

        public NavigationService(LifetimeScope rootScope, IPatientSelectionService patientSelectionService)
        {
            this.rootScope = rootScope;
            this.patientSelectionService = patientSelectionService;
        }

        /// <inheritdoc/>
        public void NavigateToLogin()
        {
            try
            {
                pending = null;
                ApplicationManager.StartIEnumerator(NavigateToConsultationRoom());
            }
            catch (Exception e) { Debug.LogError($"[NavigationService] NavigateToLogin failed: {e.Message}"); }
        }

        /// <inheritdoc/>
        public void NavigateToMainMenu(MainMenuTarget? target = null)
        {
            try
            {
                pending = target;
                ApplicationManager.StartIEnumerator(NavigateToConsultationRoom());
            }
            catch (Exception e) { Debug.LogError($"[NavigationService] NavigateToMainMenu failed: {e.Message}"); }
        }

        /// <inheritdoc/>
        public void NavigateToOperation()
        {
            try
            {
                ApplicationManager.StartIEnumerator(NavigateToOperationRoutine());
            }
            catch (Exception e) { Debug.LogError($"[NavigationService] NavigateToOperation failed: {e.Message}"); }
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
                Debug.LogWarning("[NavigationService] No selected patient available before operation load.");
            }

            var xr = XRGeneralSettings.Instance?.Manager;
            if (xr != null)
            {
                if (!xr.isInitializationComplete)
                {
                    Debug.Log("[NavigationService] Initializing XR loader.");
                    yield return xr.InitializeLoader();
                }
                else
                {
                    Debug.Log("[NavigationService] XR loader already initialized; skipping InitializeLoader.");
                }

                if (xr.activeLoader != null)
                {
                    Debug.Log("[NavigationService] Starting XR subsystems.");
                    xr.StartSubsystems();
                }
                else
                {
                    Debug.LogWarning("[NavigationService] XR loader is not available; continuing without XR subsystems.");
                }
            }
            else
            {
                Debug.LogWarning("[NavigationService] XR manager is not available; continuing without XR subsystems.");
            }

            using (LifetimeScope.EnqueueParent(rootScope))
            {
                yield return SceneHelper.LoadScene("VR_MainScene", LoadSceneMode.Single);
                yield return SceneHelper.LoadScene("VR_OperationRoom");
            }
        }
    }
}
