using UnityEngine;
using UnityEngine.SceneManagement;

namespace VR_Koni
{
    public class GUIPresenterPopups2D : GUIPresenter
    {
        [SerializeField] private StartVRPopup2D startVRPopup2D;
        [SerializeField] private LogoutPopup2D logoutPopup2D;
        [SerializeField] private CloseSimulatorPopup2D closeSimulatorPopup2D;
        [SerializeField] private ExportStatisticsPopup2D exportStatisticsPopup2D;
        public void HideAllMenus()
        {
            ShowPresenter();
            //2D-Popup Screen additions
            startVRPopup2D.HideMenu();
            logoutPopup2D.HideMenu();
            closeSimulatorPopup2D.HideMenu();
            exportStatisticsPopup2D.HideMenu();
        }

        public void ShowStartVrPopup()
        {
            //TODO: actually make the background grey and disable everything behind it
            HideAllMenus();
            //sideNavbar.ShowMenuIn2D();
        }

        public void ShowLogoutPopup()
        {
                //TODO: actually make the background grey and disable everything behind it
                HideAllMenus();
                //sideNavbar.ShowMenuIn3D();
                SceneManager.UnloadScene("VR_Koni_EmptyRoom");
        }

        public void ShowCloseApplicationPopup()
        {
                //TODO: actually make the background grey and disable everything behind it
                // HideAllMenus();
                // DataManager.Instance.LogOutUser(); //TODO: User Logout important in build
                Application.Quit();
        }
    }
}
