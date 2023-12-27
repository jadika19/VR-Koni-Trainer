using System;
using System.Linq;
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


        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            HidePresenters();
            login.ShowNewLoginMenu();
        }

        private void HidePresenters()
        {
            //TODO: Really needed?
            login.HidePresenter();
            mainMenu.HidePresenter();
            //results.HideAllMenus();
            popups2D.HideAllMenus();
            popups3D.HideAllMenus();
        }

        public void LoadGameScene()
        {
            SceneManager.UnloadScene("VR_Koni_EmptyRoom");
            SceneManager.LoadScene("VR_Koni_OperationRoom", LoadSceneMode.Additive);
            GameManager.OnGameStateChanged += UpdateGameState;
            HidePresenters();
        }

        public void RestartGameScene()
        {
            SceneManager.UnloadScene("VR_Koni_OperationRoom");
            SceneManager.LoadScene("VR_Koni_OperationRoom", LoadSceneMode.Additive);
            GameManager.OnGameStateChanged += UpdateGameState;
            HidePresenters();
        }

        public void LoadMainMenuScene()
        {
            SceneManager.UnloadScene("VR_Koni_OperationRoom");
            SceneManager.LoadScene("VR_Koni_EmptyRoom", LoadSceneMode.Additive);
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
            if (newState == GameState.Victory || newState == GameState.Loose)
            {
                DataManager.Instance.OperationEnd();
                GameManager.OnGameStateChanged -= UpdateGameState;
                results.ShowStatisticsMenu();
            }
        }
    }
}
