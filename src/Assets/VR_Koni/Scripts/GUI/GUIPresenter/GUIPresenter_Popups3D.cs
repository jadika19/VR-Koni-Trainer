using UnityEngine;

namespace VR_Koni
{
    public class GUIPresenterPopups3D : MonoBehaviour
    {
        [SerializeField] private StartOperationPopup3D startOperationPopup3D;
        [SerializeField] private StartTutorialPopup3D startTutorialPopup3D;
        [SerializeField] private GoTo2DMenuPopup3D goTo2DMenuPopup3D;
        [SerializeField] private LogoutPopup3D logoutPopup3D;
        [SerializeField] private CloseSimulatorPopup3D closeSimulatorPopup3D;
        [SerializeField] private PauseMenu pauseMenu;

        public void HideAllMenus()
        {
            //3D-Popup Screen additions
            startOperationPopup3D.HideMenu();
            startTutorialPopup3D.HideMenu();
            goTo2DMenuPopup3D.HideMenu();
            logoutPopup3D.HideMenu();
            closeSimulatorPopup3D.HideMenu();
            pauseMenu.HideMenu();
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
            //SceneManager.UnloadScene("VR_Koni_EmptyRoom");
        }
    }
}
