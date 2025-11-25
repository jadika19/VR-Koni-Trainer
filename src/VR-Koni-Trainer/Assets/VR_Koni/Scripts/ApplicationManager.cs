using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using VR_Koni.GUI;
using VR_Koni.Localization;
using VR_Koni.UI.Common.Scripts.Popup;
using VR_Koni.UI.Views.MainMenu.Scripts;
using VR_Koni.UserData;

namespace VR_Koni
{
    public class ApplicationManager : MonoBehaviour
    {
        private static ApplicationManager instance;
        public static event LoginHandler OnLoginStateChanged;
        public delegate void LoginHandler(bool isLoggedIn);

        public static bool isLoggedIn = false;
        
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
            DataManager.Instance?.LogOutCurrentUser();
            LocalizationUtility.ApplySystemLocale();
            isLoggedIn = false;
            SwitchToVRWaitingRoom();
            OnLoginStateChanged?.Invoke(false);
        }

        public static void SwitchToMainMenu()
        {
            isLoggedIn = true;
            SwitchToVRWaitingRoom();
            OnLoginStateChanged?.Invoke(true);
        }


        public static void SwitchToMainMenu(MainMenuScreenManager.MainMenuView mainMenuView)
        {
            isLoggedIn = true;
            MainMenuScreenManager.NextViewToSelect = mainMenuView;
            Debug.Log("ApplicationManager: Switching to VR Waiting Room");
            SwitchToVRWaitingRoom();
            Debug.Log("ApplicationManager: Invoking OnLoginStateChanged");
            OnLoginStateChanged?.Invoke(true);
        }

        public static void SwitchToVROperation()
        {
            instance.StartCoroutine(LoadScenes());
            return;

            IEnumerator LoadScenes()
            {
                yield return SceneHelper.LoadScene("VR_MainScene", mode: LoadSceneMode.Single);
                yield return SceneHelper.LoadScene("VR_OperationRoom");
            }
        }
        
        public static void SwitchToVRCalibration() =>
            instance.StartCoroutine( SceneHelper.LoadScene("VR_HeadsetCalibration", mode: LoadSceneMode.Single));

        private static void SwitchToVRWaitingRoom()
        {
            if (SceneManager.GetSceneByName("VR_WaitingRoom").isLoaded == false)
            {
                //Destroy(GameObject.Find("PlayerVariant")); // Remove duplicate PlayerVariant
                Debug.Log("ApplicationManager: Loading VR_WaitingRoom scene");
                instance.StartCoroutine( SceneHelper.LoadScene("VR_WaitingRoom", mode: LoadSceneMode.Single));
                Debug.Log("ApplicationManager: VR_WaitingRoom scene loaded");
            }
        }
        
        public static void SwitchToVRTutorial()
        {
            throw new NotImplementedException();
            //instance.StartCoroutine(LoadScenes());
            //return;

            // IEnumerator LoadScenes()
            // {
            //     yield return SceneHelper.LoadScene("VR_MainScene", mode: LoadSceneMode.Single);
            //     yield return SceneHelper.LoadScene("<TBF>");
            // }
        }

        public static void StartIEnumerator(IEnumerator coroutine) => instance.StartCoroutine(coroutine);

        public static void AskToQuit(VisualElement rootElement)
        {
            LocalizedString popupHeaderQuitLocalized = new()
            {
                TableReference = ProjectConstants.UiToolKitLocalizationTableName,
                TableEntryReference = "MainMenuScreenLogOutPopupHeaderText"
            };

            LocalizedString popupDescriptionQuitLocalized = new()
            {
                TableReference = ProjectConstants.UiToolKitLocalizationTableName,
                TableEntryReference = "MainMenuScreenLogOutPopupDescriptionText"
            };

            LocalizedString popupLeftButtonTextQuitLocalized = new()
            {
                TableReference = ProjectConstants.UiToolKitLocalizationTableName,
                TableEntryReference = "MainMenuScreenLogOutPopupLeftButtonText"
            };

            LocalizedString popupRightButtonTextQuitLocalized = new()
            {
                TableReference = ProjectConstants.UiToolKitLocalizationTableName,
                TableEntryReference = "MainMenuScreenLogOutPopupRightButtonText"
            };
            PopupScreenManager.Instance.Show(headerLocalized: popupHeaderQuitLocalized,
                                    descriptionLocalized: popupDescriptionQuitLocalized,
                                    leftButtonTextLocalized: popupLeftButtonTextQuitLocalized,
                                    actionLeft: null,
                                    rightButtonTextLocalized: popupRightButtonTextQuitLocalized,
                                    actionRight: () =>
                                    {
#if UNITY_EDITOR
                                        //If the application is running in the Unity Editor, exit play mode.
                                        EditorApplication.isPlaying = false;
#else
                                            //If the application is running as a standalone build, quit the application.
                                            Application.Quit();
#endif
                                    }
                                   );
        }
    }
}
