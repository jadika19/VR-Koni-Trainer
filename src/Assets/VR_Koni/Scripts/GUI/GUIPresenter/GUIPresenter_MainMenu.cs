using UnityEngine;

namespace VR_Koni
{
    public class GUIPresenterMainMenu : GUIPresenter
    {
        [Header("Action Bars")]
        [SerializeField] private BottomActionBar2D bottomActionBar2D;
        [SerializeField] private BottomActionBar3D bottomActionBar3D;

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

        public void SwitchActionBar(bool is3D)
        {
            if(is3D)
                bottomActionBar2D.HideMenu();
            else
                bottomActionBar3D.HideMenu();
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
