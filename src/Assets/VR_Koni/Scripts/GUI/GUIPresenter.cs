using System.Linq;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using VR_Koni.ElectroSnare;

namespace VR_Koni
{
    public class GUIPresenter : MonoBehaviour
    {
        //[SerializeField] private LoginMenu loginMenu;
        //[SerializeField] private MainMenu mainMenu;
        //[SerializeField] private StatisticsMenu statisticsMenu;
        //[SerializeField] private AllStatistics allStatisticsMenu;
        //[SerializeField] private SettingsMenu settingsMenu;
        
        [SerializeField] private ResultConeMenu resultConeMenu;
        [SerializeField] private ResultChartMenu resultChartMenu;
        [SerializeField] private ResultStatisticsMenu resultStatisticsMenu;
        [SerializeField] private StatisticsLastAttemptMenu statisticsLastAttemptMenu;
        [SerializeField] private StatisticsAllStatisticsMenu statisticsAllStatisticsMenu;
        [SerializeField] private StatisticsChartsMenu statisticsChartsMenu;
        [SerializeField] private NewLoginMenu newLoginMenu;
        [SerializeField] private RegisterMenu registerMenu;
        [SerializeField] private SideNavbar sideNavbar;
        [SerializeField] private BottomActionBar2D bottomActionBar2D;
        [SerializeField] private BottomActionBar3D bottomActionBar3D;
        [SerializeField] private HomeMenu homeMenu;
        [SerializeField] private GuideMenu guideMenu;
        [SerializeField] private NewSettingsMenu newSettingsMenu;
        [SerializeField] private StartVRPopup startVRPopup;
        [SerializeField] private LogoutPopup logoutPopup;
        [SerializeField] private CloseSimulatorPopup closeSimulatorPopup;

        
        private float operationStartTime = 0f;
        private float cuttingTime = 0f;
        public static GUIPresenter Instance;

        private bool areScreens3D = false;

        private void Start()
        {
            Instance = this;
            ShowNewLoginMenu();
        }

        public bool GetAreScreens3D()
        {
            return areScreens3D;
        }

        public void SetAreScreens3D(bool boolAreScreens3D)
        {
            areScreens3D = boolAreScreens3D;
        }
        
        /*private void ShowLoginMenu()
        {
            HideAllMenus();
            loginMenu.ShowMenuIn2D();
        }
        public void ShowMainMenu()
        {
            HideAllMenus();
            mainMenu.ShowMenuIn3D();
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
            //statisticsMenu.ShowValues((int)(cuttingTime * 3), operationDuration.ToString("F2"), cuttingTime.ToString("F2"), newState);
        }*/
        
        private void HideAllMenus()
        {
            //OLD CODE: remove when we're sure it's no longer necessary
            //loginMenu.HideMenu();
            //mainMenu.HideMenu();
            //statisticsMenu.HideMenu();
            //allStatisticsMenu.HideMenu();
            //settingsMenu.HideMenu();
            
            //result screen additions
            resultChartMenu.HideMenu();
            resultConeMenu.HideMenu();
            resultStatisticsMenu.HideMenu();
            
            //statistics screen additions
            statisticsLastAttemptMenu.HideMenu();
            statisticsAllStatisticsMenu.HideMenu();
            statisticsChartsMenu.HideMenu();
            
            //LoginRegister Screen additions
            newLoginMenu.HideMenu();
            registerMenu.HideMenu();
            
            //Main Screen additions
            sideNavbar.HideMenu();
            bottomActionBar2D.HideMenu();
            bottomActionBar3D.HideMenu();
            homeMenu.HideMenu();
            guideMenu.HideMenu();
            newSettingsMenu.HideMenu();
            
            //2D-Popup Screen additions
            startVRPopup.HideMenu();
            logoutPopup.HideMenu();
            closeSimulatorPopup.HideMenu();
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
        
        private void ReceiveCuttingTime(float cuttingTime)
        {
            this.cuttingTime = cuttingTime;
        }

        private void UpdateGameState(GameState newState)
        {
            if (newState == GameState.Victory || newState == GameState.Loose)
            {
                //ShowIngameStatisticsScreen(newState);
                DataManager.Instance.OperationEnd();
                GameManager.OnGameStateChanged -= UpdateGameState;
                ShowResultStatisticsMenu();
            }
        }

        
        //<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<NEW>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>
        
        public void ShowResultConeMenu()
        {
            HideAllMenus();
            resultConeMenu.ShowMenuIn3D();
        }
        
        public void ShowResultStatisticsMenu()
        {
            HideAllMenus();
            resultStatisticsMenu.ShowValues(DataManager.Instance.CurrentUser.Surgeries.Last()); //TODO: fix this
            resultStatisticsMenu.ShowMenuIn3D();
            //for testing ShowValues
        }
        
        public void ShowResultChartMenu()
        {
            HideAllMenus();
            resultChartMenu.ShowMenuIn3D();
        }
        
        public void ShowStatisticsLastAttemptMenu()
        {
            HideAllMenus();
            if (areScreens3D)
            {
                sideNavbar.ShowMenuIn3D();
                bottomActionBar2D.ShowMenuIn3D();
                statisticsLastAttemptMenu.ShowMenuIn3D();
            }
            else
            {
                sideNavbar.ShowMenuIn2D();
                bottomActionBar2D.ShowMenuIn2D();
                statisticsLastAttemptMenu.ShowMenuIn2D();
            }
        }

        public void ShowStatisticsAllStatisticsMenu()
        {
            if (areScreens3D)
            {
                HideAllMenus();
                sideNavbar.ShowMenuIn3D();
                bottomActionBar2D.ShowMenuIn3D();
                statisticsAllStatisticsMenu.ShowMenuIn3D();
            }
            else
            {
                HideAllMenus();
                sideNavbar.ShowMenuIn2D();
                bottomActionBar2D.ShowMenuIn2D();
                statisticsAllStatisticsMenu.ShowMenuIn2D();
            }
            
        }

        public void ShowStatisticsChartsMenu()
        {
            if (areScreens3D)
            {
                HideAllMenus();
                sideNavbar.ShowMenuIn3D();
                bottomActionBar2D.ShowMenuIn3D();
                statisticsChartsMenu.ShowMenuIn3D();
            }
            else
            {
                HideAllMenus();
                sideNavbar.ShowMenuIn2D();
                bottomActionBar2D.ShowMenuIn2D();
                statisticsChartsMenu.ShowMenuIn2D();
            }
            
        }
        
        public void ShowNewLoginMenu()
        {
            HideAllMenus();
            newLoginMenu.ShowMenuIn2D();
        }
        
        public void ShowRegisterMenu()
        {
            HideAllMenus();
            registerMenu.ShowMenuIn2D();
        }
        
        public void ShowHomeMenu()
        {
            if (areScreens3D)
            {
                HideAllMenus();
                homeMenu.ShowMenuIn3D();
                sideNavbar.ShowMenuIn3D();
                bottomActionBar3D.ShowMenuIn3D();
            }
            else
            {
                HideAllMenus();
                homeMenu.ShowMenuIn2D();
                sideNavbar.ShowMenuIn2D();
                bottomActionBar2D.ShowMenuIn2D();
            }
            
            
        }
        
        public void ShowGuideMenu()
        {
            if (areScreens3D)
            {
                HideAllMenus();
                sideNavbar.ShowMenuIn3D();
                bottomActionBar2D.ShowMenuIn3D();
                guideMenu.ShowMenuIn3D();
            }
            else
            {
                HideAllMenus();
                sideNavbar.ShowMenuIn2D();
                bottomActionBar2D.ShowMenuIn2D();
                guideMenu.ShowMenuIn2D();
            }
            
        }
        
        public void ShowNewSettingsMenu()
        {
            if (areScreens3D)
            {
                HideAllMenus();
                sideNavbar.ShowMenuIn3D();
                bottomActionBar2D.ShowMenuIn3D();
                newSettingsMenu.ShowMenuIn3D();
            }
            else
            {
                HideAllMenus();
                sideNavbar.ShowMenuIn2D();
                bottomActionBar2D.ShowMenuIn2D();
                newSettingsMenu.ShowMenuIn2D();
            }
            
        }

        public void ShowExportMenu()
        {
            //TODO: fill with whatever happens when you export
        }
        
        public void ShowStartVrPopup()
        {
            //TODO: actually make the background grey and disable everything behind it
            HideAllMenus();
            sideNavbar.ShowMenuIn2D();
        }
        
        public void ShowLogoutPopup()
        {
            if (areScreens3D)
            {
                //TODO: actually make the background grey and disable everything behind it
                HideAllMenus();
                sideNavbar.ShowMenuIn3D();
            }
            else
            {
                //TODO: actually make the background grey and disable everything behind it
                HideAllMenus();
                sideNavbar.ShowMenuIn2D();
            }
            
        }
        
        public void ShowCloseSimulatorPopup()
        {
            if (areScreens3D)
            {
                //TODO: actually make the background grey and disable everything behind it
                HideAllMenus();
                ShowNewLoginMenu();
            }
            else
            {
                //TODO: actually make the background grey and disable everything behind it
                HideAllMenus();
                ShowNewLoginMenu();
            }
        }
    }
}
