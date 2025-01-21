using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using VR_Koni.GUI.UI_Toolkit.Popup;
using VR_Koni.UserData;

namespace VR_Koni
{
    public class ApplicationManager : MonoBehaviour
    {
        private static ApplicationManager instance;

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
            DataManager.Instance.LogOutUser();
            Destroy(GameObject.Find("PlayerVariant")); // Remove duplicate PlayerVariant
            instance.StartCoroutine(SceneHelper.LoadScene("UI_LoginRegister", LoadSceneMode.Single));
        }

        public static void SwitchToMainMenu() => instance.StartCoroutine(SceneHelper.LoadScene("UI_MainMenu", LoadSceneMode.Single));

        public static void SwitchToTutorials() => instance.StartCoroutine(SceneHelper.LoadScene("UI_Tutorials", LoadSceneMode.Single));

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

        public static void AskToQuit()
        {
            //TODO: Rework to get translation per key value pair
            string header, description, leftText, rightText;
            if (LocalizationSettings.SelectedLocale.Identifier.Code.ToLower().Equals("en"))
            {
                header = "Close Application";
                description = "You are about to close the Application.\nThank you for using the VR KoniTrainer!";
                leftText = "Cancel";
                rightText = "Close";
            }
            else
            {
                header = "Beenden der Anwendung";
                description = "Sie können nun den VR Koni Trainer beenden.\nVielen dank für die Nutzung des Trainers!";
                leftText = "Abbrechen";
                rightText = "Beenden";
            }

            PopupScreenManager.Show(header, description,
                                    leftText, null,
                                    rightText, () =>
                                    {
                                        DataManager.Instance.Shutdown();
                                        #if UNITY_EDITOR
                                            // If the application is running in the Unity Editor, exit play mode.
                                            // This prevents abrupt termination of the editor and mimics the behavior of quitting in a standalone build.
                                        EditorApplication.isPlaying = false;
                                        #else
                                            // If the application is running as a standalone build, quit the application.
                                            // This will close the app completely and terminate its process.
                                            Application.Quit();
                                        #endif      
                                    }
                                   );
        }
    }
}
