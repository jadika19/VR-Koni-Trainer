using UnityEngine;
using VR_Koni.GUI.MainMenu.Navbars;

namespace VR_Koni.GUI.MainMenu
{
    public class GUIPresenterMainMenu : GUIPresenter
    {
        [SerializeField] private Transform parentInsideVRCanvas;
        [SerializeField] private Transform parentOutsideVRCanvas;
        [SerializeField] private BottomActionBar bottomActionBar;
        [SerializeField] private SideNavbar sideNavbar;

        [Header("Sub Menus")]
        [SerializeField] private HomeMenu homeMenu;
        [SerializeField] private StatisticsMenu statisticsMenu;
        [SerializeField] private GuideMenu guideMenu;
        [SerializeField] private SettingsMenu settingsMenu;
        [SerializeField] private AdminMenu adminMenu;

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

        public void UpdateInsideVR(bool value)
        {
            bottomActionBar.UpdateInsideVR(value);
            sideNavbar.UpdateAccountName(); // Update toggleAdmin visibility
            sideNavbar.UpdateInsideVR(value);

            transform.SetParent(value ? parentInsideVRCanvas : parentOutsideVRCanvas, false);
        }

        public void ShowHomeMenu()
        {
            HideAllMenus();
            sideNavbar.UpdateAccountName();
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

        public void HidePresenter()
        {
            base.HidePresenter();
            statisticsMenu.HideAllSubMenus();
        }
    }
}
