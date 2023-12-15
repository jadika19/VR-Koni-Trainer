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
        [SerializeField] private Transform allStatisticsListParent;
        [SerializeField] private GameObject allStatisticsListPrefab;

        public static GUIPresenter Instance;

        private bool areScreens3D = false;

        private void Awake()
        {
            Instance = this;
            ShowNewLoginMenu();
        }

        public void AddStatisticsItemToLIst()
        {
            GameObject newentry = Instantiate(allStatisticsListPrefab);
            newentry.transform.SetParent(allStatisticsListParent);
            StatisticsItem statItem = newentry.GetComponent<StatisticsItem>();
            // statItem.SetValues();
        }

        public void SetAreScreens3D(bool boolAreScreens3D)
        {
            areScreens3D = boolAreScreens3D;
        }

        private void HideAllMenus()
        {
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
            SceneManager.UnloadScene("VR_Koni_EmptyRoom");
            SceneManager.LoadScene("VR_Koni_OperationRoom", LoadSceneMode.Additive);
            GameManager.OnGameStateChanged += UpdateGameState;
            HideAllMenus();
        }

        public void RestartGameScene()
        {
            SceneManager.UnloadScene("VR_Koni_OperationRoom");
            SceneManager.LoadScene("VR_Koni_OperationRoom", LoadSceneMode.Additive);
            GameManager.OnGameStateChanged += UpdateGameState;
            HideAllMenus();
        }

        public void LoadMainMenuScene()
        {
            SceneManager.UnloadScene("VR_Koni_OperationRoom");
            SceneManager.LoadScene("VR_Koni_EmptyRoom", LoadSceneMode.Additive);
            ShowHomeMenu();
        }


        private void UpdateGameState(GameState newState)
        {
            if (newState == GameState.Victory || newState == GameState.Loose)
            {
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
                SceneManager.UnloadScene("VR_Koni_EmptyRoom");
            }
            else
            {
                //TODO: actually make the background grey and disable everything behind it
                HideAllMenus();
                sideNavbar.ShowMenuIn2D();
                SceneManager.UnloadScene("VR_Koni_EmptyRoom");
            }

        }

        public void ShowCloseSimulatorPopup()
        {
            if (areScreens3D)
            {
                //TODO: actually make the background grey and disable everything behind it
                // HideAllMenus();
                // DataManager.Instance.LogOutUser(); //TODO: User Logout important in build
                Application.Quit();
            }
            else
            {
                //TODO: actually make the background grey and disable everything behind it
                // HideAllMenus();
                // DataManager.Instance.LogOutUser(); //TODO: User Logout important in build
                Application.Quit();
            }
        }
    }
}
