using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer.Unity;
using VR_Koni.Core.Services;

namespace VR_Koni.Infrastructure.Services
{
    /// <summary>
    /// Implements scene transitions via Unity SceneManager and holds a pending
    /// MainMenu tab target between scene changes.
    /// </summary>
    public class NavigationService : INavigationService
    {
        private readonly LifetimeScope rootScope;
        private MainMenuTarget? pending;

        /// <inheritdoc/>
        public MainMenuTarget? PendingMainMenuTarget
        {
            get { MainMenuTarget? t = pending; pending = null; return t; }
        }

        public NavigationService(LifetimeScope rootScope)
        {
            this.rootScope = rootScope;
        }

        /// <inheritdoc/>
        public async void NavigateToLogin()
        {
            try
            {
                using (LifetimeScope.EnqueueParent(rootScope))
                {
                    await SceneManager.LoadSceneAsync("ConsultationRoom", LoadSceneMode.Single);
                }
            }
            catch (Exception e) { Debug.LogError($"[NavigationService] NavigateToLogin failed: {e.Message}"); }
        }

        /// <inheritdoc/>
        public async void NavigateToMainMenu(MainMenuTarget? target = null)
        {
            try
            {
                pending = target;
                if (SceneManager.GetActiveScene().name == "ConsultationRoom") return;
                using (LifetimeScope.EnqueueParent(rootScope))
                {
                    await SceneManager.LoadSceneAsync("ConsultationRoom", LoadSceneMode.Single);
                }
            }
            catch (Exception e) { Debug.LogError($"[NavigationService] NavigateToMainMenu failed: {e.Message}"); }
        }

        /// <inheritdoc/>
        public async void NavigateToOperation()
        {
            try
            {
                using (LifetimeScope.EnqueueParent(rootScope))
                {
                    await SceneManager.LoadSceneAsync("VR_MainScene", LoadSceneMode.Single);
                }

                using (LifetimeScope.EnqueueParent(rootScope))
                {
                    await SceneManager.LoadSceneAsync("VR_OperationRoom", LoadSceneMode.Additive);
                }
            }
            catch (Exception e) { Debug.LogError($"[NavigationService] NavigateToOperation failed: {e.Message}"); }
        }
    }
}
