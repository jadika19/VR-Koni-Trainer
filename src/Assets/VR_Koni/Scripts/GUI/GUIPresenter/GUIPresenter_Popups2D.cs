using UnityEngine;

namespace VR_Koni
{
    public class GUIPresenterPopups2D : MonoBehaviour
    {
        [SerializeField] private StartVRPopup2D startVRPopup2D;
        [SerializeField] private LogoutPopup2D logoutPopup2D;
        [SerializeField] private CloseSimulatorPopup2D closeSimulatorPopup2D;
        [SerializeField] private ExportStatisticsPopup2D exportStatisticsPopup2D;
        [SerializeField] private PauseMenu pauseMenu;

        public void HideAllMenus()
        {
            //2D-Popup Screen additions
            startVRPopup2D.HideMenu();
            logoutPopup2D.HideMenu();
            closeSimulatorPopup2D.HideMenu();
            exportStatisticsPopup2D.HideMenu();
            pauseMenu.HideMenu();
        }

        public void ShowStartVrPopup()
        {
            //TODO: actually make the background grey and disable everything behind it
            HideAllMenus();
        }

        public void ShowLogoutPopup()
        {
            //TODO: actually make the background grey and disable everything behind it
            HideAllMenus();
        }

        public void ShowCloseApplicationPopup()
        {
            //TODO: actually make the background grey and disable everything behind it
            // HideAllMenus();
            // DataManager.Instance.LogOutUser(); //TODO: User Logout important in build
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
            Application.Quit();
        }
    }
}
