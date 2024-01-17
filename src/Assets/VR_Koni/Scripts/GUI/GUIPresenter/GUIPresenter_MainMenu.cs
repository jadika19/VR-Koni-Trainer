using UnityEngine;

namespace VR_Koni
{
    public class GUIPresenterMainMenu : GUIPresenter
    {
        [SerializeField] private Transform parentInsideVRCanvas;
        [SerializeField] private Transform parentOutsideVRCanvas;
        [SerializeField] private BottomActionBar bottomActionBar;

        [Header("Sub Menus")]
        [SerializeField] private HomeMenu homeMenu;
        [SerializeField] private StatisticsMenu statisticsMenu;
        [SerializeField] private GuideMenu guideMenu;
        [SerializeField] private SettingsMenu settingsMenu;
        [SerializeField] private AdminMenu adminMenu;

        private bool insideVR;
        public bool InsideVR
        {
            get => insideVR;
            set
            {
                bottomActionBar.UpdateInsideVR(value);
                transform.SetParent(value ? parentInsideVRCanvas : parentOutsideVRCanvas, false);
                insideVR = value;
            }
        }

        private void Start()
        {
            InsideVR = false;
        }

        private void HideAllMenus()
        {
            ShowPresenter();
            GUIManager.Login.HidePresenter();

            homeMenu.HideMenu();
            statisticsMenu.HideMenu();
            guideMenu.HideMenu();
            settingsMenu.HideMenu();
            adminMenu.HideMenu();
        }

        public void ShowHomeMenu()
        {
            HideAllMenus();
            homeMenu.ShowMenu();
        }

        public void ShowStatisticsMenu()
        {
            HideAllMenus();
            statisticsMenu.ShowLastAttempt();
        }

        public void ShowGuideMenu()
        {
            HideAllMenus();
            guideMenu.ShowMenu();
        }

        public void ShowSettingsMenu()
        {
            HideAllMenus();
            settingsMenu.ShowMenu();
        }

        public void ShowAdminMenu()
        {
            HideAllMenus();
            adminMenu.ShowMenu();
        }
    }
}
