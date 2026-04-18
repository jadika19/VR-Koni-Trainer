using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEngine.XR.Management;
using VR_Koni.Core.Services;
using VR_Koni.GUI;
using VR_Koni.Localization;
using VR_Koni.UI.Components.Dialog;
using VR_Koni.UI.Views.MainMenu.Scripts;
using VR_Koni.UserData;
using static VR_Koni.UI.Base.LocalizationHelper;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace VR_Koni
{
    public class ApplicationManager : MonoBehaviour
    {
        private static ApplicationManager instance;
        private static INavigationService navigationService;
        public static event LoginHandler OnLoginStateChanged;
        public static event Action OnSwitchToLoginOrMainMenu;

        public delegate void LoginHandler(bool isLoggedIn);

        public static bool IsLoggedIn;

        public static void SetNavigationService(INavigationService service)
        {
            navigationService = service;
        }

        private void Awake()
        {
            if (instance)
            {
                DestroyImmediate(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public static void SwitchToLoginRegister()
        {
            if (navigationService != null)
            {
                OnSwitchToLoginOrMainMenu?.Invoke();
                IsLoggedIn = false;
                navigationService.NavigateToLogin();
                OnLoginStateChanged?.Invoke(false);
                return;
            }

            OnSwitchToLoginOrMainMenu?.Invoke();
            DataManager.Instance?.LogOutCurrentUser();
            LocalizationUtility.ApplySystemLocale();
            IsLoggedIn = false;
            SwitchToConsultationRoom();
            OnLoginStateChanged?.Invoke(false);
        }

        public static void SwitchToMainMenu()
        {
            if (navigationService != null)
            {
                OnSwitchToLoginOrMainMenu?.Invoke();
                IsLoggedIn = true;
                navigationService.NavigateToMainMenu();
                OnLoginStateChanged?.Invoke(true);
                return;
            }

            OnSwitchToLoginOrMainMenu?.Invoke();
            IsLoggedIn = true;
            SwitchToConsultationRoom();
            OnLoginStateChanged?.Invoke(true);
        }

        public static void SwitchToMainMenu(MainMenuScreenManager.MainMenuView mainMenuView)
        {
            Debug.Log($"[ApplicationManager] SwitchToMainMenu target={mainMenuView}.");

            if (navigationService != null)
            {
                OnSwitchToLoginOrMainMenu?.Invoke();
                IsLoggedIn = true;
                navigationService.NavigateToMainMenu(ToMainMenuTarget(mainMenuView));
                OnLoginStateChanged?.Invoke(true);
                return;
            }

            OnSwitchToLoginOrMainMenu?.Invoke();
            IsLoggedIn = true;
            MainMenuScreenManager.NextViewToSelect = mainMenuView;
            SwitchToConsultationRoom();
            OnLoginStateChanged?.Invoke(true);
        }

        public static void SwitchToVROperation()
        {
            Debug.Log("[ApplicationManager] SwitchToVROperation.");

            if (navigationService != null)
            {
                navigationService.NavigateToOperation();
                return;
            }

            DataManager.Instance.SetKoniTexture(DataManager.Instance.SelectedPatient.ID);
            instance.StartCoroutine(LoadScenes());

            IEnumerator LoadScenes()
            {
                var xr = XRGeneralSettings.Instance?.Manager;
                if (xr != null)
                {
                    if (!xr.isInitializationComplete)
                    {
                        Debug.Log("[ApplicationManager] Initializing XR loader.");
                        yield return xr.InitializeLoader();
                    }
                    else
                    {
                        Debug.Log("[ApplicationManager] XR loader already initialized; skipping InitializeLoader.");
                    }

                    if (xr.activeLoader != null)
                    {
                        Debug.Log("[ApplicationManager] Starting XR subsystems.");
                        xr.StartSubsystems();
                    }
                    else
                    {
                        Debug.LogWarning("[ApplicationManager] XR loader is not available; continuing without XR subsystems.");
                    }
                }
                else
                {
                    Debug.LogWarning("[ApplicationManager] XR manager is not available; continuing without XR subsystems.");
                }

                yield return SceneHelper.LoadScene("VR_MainScene", LoadSceneMode.Single);
                yield return SceneHelper.LoadScene("VR_OperationRoom");
            }
        }

        private static void SwitchToConsultationRoom()
        {
            Debug.Log("[ApplicationManager] SwitchToConsultationRoom.");
            var xr = XRGeneralSettings.Instance?.Manager;
            if (xr != null && xr.isInitializationComplete)
            {
                xr.StopSubsystems();
                xr.DeinitializeLoader();
            }

            if (!SceneManager.GetSceneByName("ConsultationRoom").isLoaded)
            {
                Debug.Log("[ApplicationManager] Loading ConsultationRoom.");
                instance.StartCoroutine(SceneHelper.LoadScene("ConsultationRoom", LoadSceneMode.Single));
            }
            else
            {
                Debug.Log("[ApplicationManager] ConsultationRoom already loaded; no scene load started.");
            }
        }

        public static void SwitchToVRTutorial()
        {
            throw new NotImplementedException();
        }

        public static void StartIEnumerator(IEnumerator coroutine) => instance.StartCoroutine(coroutine);

        private static MainMenuTarget ToMainMenuTarget(MainMenuScreenManager.MainMenuView mainMenuView)
        {
            return mainMenuView switch
            {
                MainMenuScreenManager.MainMenuView.Home => MainMenuTarget.Home,
                MainMenuScreenManager.MainMenuView.Statistics => MainMenuTarget.Statistics,
                MainMenuScreenManager.MainMenuView.Guide => MainMenuTarget.Guide,
                MainMenuScreenManager.MainMenuView.Settings => MainMenuTarget.Settings,
                MainMenuScreenManager.MainMenuView.Tutorials => MainMenuTarget.Tutorials,
                MainMenuScreenManager.MainMenuView.Admin => MainMenuTarget.Admin,
                MainMenuScreenManager.MainMenuView.About => MainMenuTarget.About,
                _ => MainMenuTarget.Home
            };
        }

        public static void AskToQuit(VisualElement rootElement)
        {
            Dialog dialog = new DialogBuilder()
                            .WithHeader(L("MainMenuScreenLogOutPopupHeaderText", ProjectConstants.UiToolKitLocalizationTableName))
                            .WithDescription(L("MainMenuScreenLogOutPopupDescriptionText", ProjectConstants.UiToolKitLocalizationTableName))
                            .WithPrimaryButton(L("MainMenuScreenLogOutPopupRightButtonText", ProjectConstants.UiToolKitLocalizationTableName))
                            .WithSecondaryButton(L("MainMenuScreenLogOutPopupLeftButtonText", ProjectConstants.UiToolKitLocalizationTableName))
                            .OnClose(confirmed =>
                            {
                                if (confirmed)
                                {
#if UNITY_EDITOR
                                    EditorApplication.isPlaying = false;
#else
                                    Application.Quit();
#endif
                                }
                            })
                            .Build();

            rootElement.Add(dialog);
        }
    }
}
