using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using VR_Koni.GUI.LoginRegister;
using VR_Koni.GUI.MainMenu;
using VR_Koni.GUI.Popups;
using VR_Koni.GUI.Results;
using VR_Koni.UserData;
using Valve.VR.InteractionSystem;

namespace VR_Koni.GUI
{
    public class GUIManager : MonoBehaviour
    {
        public static GUIManager Instance;
        public static GUIPresenterLoginAndRegister Login => Instance.login;
        public static GUIPresenterMainMenu MainMenu => Instance.mainMenu;
        public static GUIPresenterResults Results => Instance.results;
        public static GUIPresenterPopups2D Popups2D => Instance.popups2D;
        public static GUIPresenterPopups3D Popups3D => Instance.popups3D;


        [SerializeField] private GUIPresenterLoginAndRegister login;
        [SerializeField] private GUIPresenterMainMenu mainMenu;
        [SerializeField] private GUIPresenterResults results;
        [SerializeField] private GUIPresenterPopups2D popups2D;
        [SerializeField] private GUIPresenterPopups3D popups3D;

        [SerializeField] private PauseMenu pauseMenu2D;
        [SerializeField] private PauseMenu pauseMenu3D;
        [SerializeField] private RegisterSuccessPopup registerSuccessPopup;
        [SerializeField] private PasswordDontMatchPopup passwordDontMatchPopup;
        [SerializeField] private UserAlreadyExistsPopup userAlreadyExistsPopup;
        [SerializeField] private WrongPasswordUserPopup wrongPasswordUserPopup;
        [SerializeField] private GameObject background;
        [SerializeField] private HeightAdjustmentMenu heightAdjustmentMenu;

        private static bool insideVR;
        private float headsetOffTimer = 0.0f;
        private readonly float maxHeadsetOffDuration = 10.0f;
        private readonly float headsetPollRate = 0.5f;

        private void OnEnable()
        {
            Player.OnHeadsetRemoved += RemovedHeadset;
            Player.OnHeadsetPutOn += PutOnHeadset;
        }

        private void OnDisable()
        {
            Player.OnHeadsetRemoved -= RemovedHeadset;
            Player.OnHeadsetPutOn -= PutOnHeadset;
        }

        public static bool InsideVR
        {
            get => insideVR;
            set
            {
                MainMenu.UpdateInsideVR(value);
                insideVR = value;
            }
        }


        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
                HidePresenters(true);
                InsideVR = false;
                login.ShowNewLoginMenu();
        }

        private void HidePresenters(bool force = false)
        {
            login.HidePresenter(force);
            mainMenu.HidePresenter(force);
            results.HidePresenter(force);
            popups2D.HideAllMenus();
            popups3D.HideAllMenus();
            pauseMenu2D.HideMenu(force);
            pauseMenu3D.HideMenu(force);
            heightAdjustmentMenu.HideMenu(force);
        }

        public static bool IsInOperation() => SceneManager.GetSceneByName("VR_Koni_OperationRoom").isLoaded;

        public void SwitchScene(string loadScene, string unloadScene = "", bool forceReload = false)
        {
            StartCoroutine(UnloadLoadScene(unloadScene, loadScene, forceReload));
        }
        
        private static IEnumerator UnloadScene(string unloadScene)
        {
            if (!SceneManager.GetSceneByName(unloadScene).isLoaded) yield break;

            AsyncOperation asyncUnload = SceneManager.UnloadSceneAsync(unloadScene);
            while (!asyncUnload.isDone)
            {
                yield return null;
            }
        }

        private static IEnumerator UnloadLoadScene(string unloadScene, string loadScene, bool forceReload = false)
        {
            yield return UnloadScene(unloadScene);

            if (forceReload || !SceneManager.GetSceneByName(loadScene).isLoaded)
            {
                AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(loadScene, LoadSceneMode.Additive);
                while (!asyncLoad.isDone)
                {
                    yield return null;
                }
            }
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(loadScene));
        }

        public void LoadGameScene()
        {
            StartCoroutine(UnloadLoadScene("VR_Koni_EmptyRoom", "VR_Koni_OperationRoom"));
            HidePresenters();
            heightAdjustmentMenu.ShowMenu();
        }

        /*
        public void LoadStatisticsScene()
        {
            StartCoroutine(UnloadLoadScene("VR_Koni_OperationRoom", "Result_Scene"));
        }
        */

        public void HideAdjustmentMenu(bool force = false)
        {
            heightAdjustmentMenu.HideMenu(force);
        }

        public void LoadTutorialsScene()
        {
            StartCoroutine(UnloadLoadScene("VR_Koni_EmptyRoom", "Tutorials_Scene"));
            background.SetActive(false);
            HidePresenters();
        }

        public void LoadTutorialScene()
        {
                // TODO: string needs to be updated once Tutorial is finished
                StartCoroutine(UnloadLoadScene("VR_Koni_EmptyRoom", "Main_Menu_Overlay"));
                InsideVR = false;
                background.SetActive(false);
                HidePresenters();
            
        }

        public void loadGameTutorialScene()
        {
            StartCoroutine(UnloadLoadScene("VR_Koni_EmptyRoom","EmptyScene"));
            InsideVR = false;
            background.SetActive(false);
            HidePresenters();
        }
        
        public void UnloadTutorialScene()
        {
            // TODO: string needs to be updated once Tutorial is finished
            StartCoroutine(UnloadLoadScene("Main_Menu_Overlay","VR_Koni_EmptyRoom"));
            InsideVR = false;
            background.SetActive(true);
            HidePresenters();
        }


        public void RestartGameScene()
        {
            StartCoroutine(UnloadLoadScene("VR_Koni_OperationRoom", "VR_Koni_OperationRoom"));
            HidePresenters();
            heightAdjustmentMenu.ShowMenu();
        }

        public void Load3DMainMenuScene()
        {
            StartCoroutine(UnloadLoadScene("VR_Koni_OperationRoom", "VR_Koni_EmptyRoom"));
            InsideVR = true;
            background.SetActive(false);
            HidePresenters();
            mainMenu.ShowHomeMenu();
        }

        public void Load2DMainMenuScene()
        {
            StartCoroutine(UnloadScene("VR_Koni_OperationRoom"));
            StartCoroutine(UnloadScene("VR_Koni_EmptyRoom"));
            StartCoroutine(UnloadScene("Tutorials_Scene"));
            InsideVR = false;
            background.SetActive(true);
            HidePresenters();
            mainMenu.ShowHomeMenu();
        }

        public void ShowTakeOnHeadset()
        {
            //TODO: Popup put on headset now. Not used currently
        }

        public void ShowTakeOffHeadset()
        {
            //TODO: Popup take down headset now
        }

        private void PutOnHeadset()
        {
            if (SceneManager.GetSceneByName("VR_Koni_OperationRoom").isLoaded ||
                SceneManager.GetSceneByName("VR_Koni_EmptyRoom").isLoaded)
            {
                CancelInvoke(nameof(UpdateHeadsetOffTimer));
            }
        }

        private void RemovedHeadset()
        {
            if (SceneManager.GetSceneByName("VR_Koni_OperationRoom").isLoaded ||
                SceneManager.GetSceneByName("VR_Koni_EmptyRoom").isLoaded)
            {
                // Poll every 0.5 seconds
                headsetOffTimer = 0.0f;
                InvokeRepeating(nameof(UpdateHeadsetOffTimer), 0.0f, headsetPollRate);
            }
        }
        
        private void UpdateHeadsetOffTimer()
        {
            if (headsetOffTimer >= maxHeadsetOffDuration)
            {
                CancelInvoke(nameof(UpdateHeadsetOffTimer));
                Load2DMainMenuScene();
            }
            headsetOffTimer += headsetPollRate;
        }

        public static void QuitApplication()
        {
            //TODO: User Logout important in build
            // DataManager.Instance.LogOutUser();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
