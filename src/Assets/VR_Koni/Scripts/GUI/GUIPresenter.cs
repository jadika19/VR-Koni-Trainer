using UnityEngine;
using UnityEngine.SceneManagement;
using VR_Koni.ElectroSnare;

namespace VR_Koni
{
    public class GUIPresenter : MonoBehaviour
    {
        [SerializeField] private LoginMenu loginMenu;
        [SerializeField] private MainMenu mainMenu;
        [SerializeField] private StatisticsMenu statisticsMenu;
        [SerializeField] private AllStatistics allStatisticsMenu;
        [SerializeField] private SettingsMenu settingsMenu;

        private float operationStartTime = 0f;
        private float cuttingTime = 0f;
        public static GUIPresenter Instance;

        private void Start()
        {
            Instance = this;
            ShowLoginMenu();
        }
        private void ShowLoginMenu()
        {
            HideAllMenus();
            loginMenu.ShowMenuIn2D();
        }
        public void ShowMainMenu()
        {
            HideAllMenus();
            mainMenu.ShowMenuIn3D();
        }
        private void HideAllMenus()
        {
            loginMenu.HideMenu();
            mainMenu.HideMenu();
            statisticsMenu.HideMenu();
            allStatisticsMenu.HideMenu();
            settingsMenu.HideMenu();
        }
        public void ShowSettingsMenu()
        {
            HideAllMenus();
            settingsMenu.ShowMenuIn3D();
            mainMenu.ShowMenuIn3D();
        }

        public void ShowAllStatisticsMenu()
        {
            HideAllMenus();
            allStatisticsMenu.ShowMenuIn3D();
            mainMenu.ShowMenuIn3D();
        }

        public void LoadGameScene()
        {
            SceneManager.UnloadScene("VR_Koni_OperationRoom");
            SceneManager.LoadScene("VR_Koni_OperationRoom", LoadSceneMode.Additive);
            GameManager.OnGameStateChanged += UpdateGameState;
            Timer.OnTimeChange += ReceiveCuttingTime;
            operationStartTime = Time.time;
            HideAllMenus();
        }

        public void LoadMainMenuScene()
        {
            HideAllMenus();
            ShowMainMenu();
        }

        public void LoadLoginScene()
        {
            //TODO Reset User Information here
            ShowLoginMenu();
        }

        private void ShowIngameStatisticsScreen(GameState newState)
        {
            GameManager.OnGameStateChanged -= UpdateGameState;
            Timer.OnTimeChange -= ReceiveCuttingTime;
            float operationDuration = Time.time - operationStartTime;
            statisticsMenu.ShowMenuIn2D();
            statisticsMenu.ShowValues((int)(cuttingTime * 3), operationDuration.ToString("F2"), cuttingTime.ToString("F2"), newState);
        }

        private void ReceiveCuttingTime(float cuttingTime)
        {
            this.cuttingTime = cuttingTime;
        }

        private void UpdateGameState(GameState newState)
        {
            if (newState == GameState.Victory || newState == GameState.Loose)
            {
                ShowIngameStatisticsScreen(newState);
            }
        }
    }
}