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
    /// This infrastructure implementation is assembly-safe and performs plain
    /// scene transitions. Runtime uses ApplicationNavigationService for XR-aware
    /// scene transitions while ApplicationManager still owns Unity coroutine startup.
    /// </summary>
    public class NavigationService : INavigationService
    {
        private readonly LifetimeScope rootScope;
        private MainMenuTarget? pending;
        private bool pendingLogin;

        /// <inheritdoc/>
        public MainMenuTarget? PendingMainMenuTarget
        {
            get { MainMenuTarget? t = pending; pending = null; return t; }
        }

        /// <inheritdoc/>
        public bool ConsumePendingLogin()
        {
            bool value = pendingLogin;
            pendingLogin = false;
            return value;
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
                pending = null;
                pendingLogin = true;
                if (SceneManager.GetSceneByName("VR_OperationRoom").isLoaded)
                    await SceneManager.UnloadSceneAsync("VR_OperationRoom");
                if (!SceneManager.GetSceneByName("ConsultationRoom").isLoaded)
                {
                    using (LifetimeScope.EnqueueParent(rootScope))
                        await SceneManager.LoadSceneAsync("ConsultationRoom", LoadSceneMode.Additive);
                }
            }
            catch (Exception e) { Debug.LogError($"[NavigationService] NavigateToLogin failed: {e.Message}"); }
        }

        /// <inheritdoc/>
        public async void NavigateToMainMenu(MainMenuTarget? target = null)
        {
            try
            {
                pending = target ?? MainMenuTarget.Home;
                pendingLogin = false;
                if (SceneManager.GetSceneByName("ConsultationRoom").isLoaded) return;
                if (SceneManager.GetSceneByName("VR_OperationRoom").isLoaded)
                    await SceneManager.UnloadSceneAsync("VR_OperationRoom");
                using (LifetimeScope.EnqueueParent(rootScope))
                    await SceneManager.LoadSceneAsync("ConsultationRoom", LoadSceneMode.Additive);
            }
            catch (Exception e) { Debug.LogError($"[NavigationService] NavigateToMainMenu failed: {e.Message}"); }
        }

        /// <inheritdoc/>
        public async void NavigateToOperation()
        {
            try
            {
                if (SceneManager.GetSceneByName("ConsultationRoom").isLoaded)
                    await SceneManager.UnloadSceneAsync("ConsultationRoom");
                await SceneManager.LoadSceneAsync("VR_OperationRoom", LoadSceneMode.Additive);
            }
            catch (Exception e) { Debug.LogError($"[NavigationService] NavigateToOperation failed: {e.Message}"); }
        }
    }
}
