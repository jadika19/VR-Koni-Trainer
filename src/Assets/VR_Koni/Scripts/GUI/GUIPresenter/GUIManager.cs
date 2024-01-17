using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VR_Koni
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

        private static bool insideVR;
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
            HidePresenters();
            InsideVR = false;
            login.ShowNewLoginMenu();
        }

        private void HidePresenters()
        {
            login.HidePresenter();
            mainMenu.HidePresenter();
            results.HidePresenter();
            popups2D.HideAllMenus();
            popups3D.HideAllMenus();
        }

        public static bool IsInOperation() => SceneManager.GetSceneByName("VR_Koni_OperationRoom").isLoaded;

        private static IEnumerator UnloadLoadScene(string unloadScene, string loadScene, bool forceReload = false)
        {
            if (SceneManager.GetSceneByName(unloadScene).isLoaded)
            {
                AsyncOperation asyncUnload = SceneManager.UnloadSceneAsync(unloadScene);
                while (!asyncUnload.isDone)
                {
                    yield return null;
                }
            }

            if (forceReload || !SceneManager.GetSceneByName(loadScene).isLoaded)
            {
                AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(loadScene, LoadSceneMode.Additive);
                while (!asyncLoad.isDone)
                {
                    yield return null;
                }
            }
        }

        public void LoadGameScene()
        {
            StartCoroutine(GUIManager.UnloadLoadScene("VR_Koni_EmptyRoom", "VR_Koni_OperationRoom"));
            GameManager.OnGameStateChanged += UpdateGameState;
            HidePresenters();
        }

        public void LoadTutorialScene()
        {
            // TODO: string needs to be updated once Tutorial is finished
            LoadGameScene();
        }

        public void RestartGameScene()
        {
            StartCoroutine(GUIManager.UnloadLoadScene("VR_Koni_OperationRoom", "VR_Koni_OperationRoom"));
            HidePresenters();
        }

        public void LoadMainMenuScene()
        {
            StartCoroutine(GUIManager.UnloadLoadScene("VR_Koni_OperationRoom", "VR_Koni_EmptyRoom"));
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


        private void UpdateGameState(GameState newState)
        {
            if (newState is GameState.Victory or GameState.Loose)
            {
                DataManager.Instance.OperationEnd();
                GameManager.OnGameStateChanged -= UpdateGameState;
                results.ShowStatisticsMenu();
            }
        }
    }
}
