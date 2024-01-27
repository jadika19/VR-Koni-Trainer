namespace VR_Koni
{
    public class GUIPresenterPopups3D : BasePresenterPopup
    {
        public void ShowCloseApplication()
        {
            ShowPopup("Ok",
                      "Cancel",
                      "Close Application",
                      "You are about to close the Application.\nThank you for using the VR KoniTrainer!",
                      BasePresenterPopup.CloseApplication,
                      () => genericPopup.HideMenu());
        }

        public void ShowGoTo2DMenu()
        {
            ShowPopup("Ok",
                      "Cancel",
                      "Close Application",
                      "You are about to exit the Virtual Reality and go to the 2D-Menu.\nPlease remove your VR goggles and VR controller.",
                      () => GUIManager.Instance.Load2DMainMenuScene(),
                      () => genericPopup.HideMenu());
        }

        public void ShowLogout()
        {
            ShowPopup("Logout",
                      "Cancel",
                      "Logout",
                      "You are about to log out of your account.",
                      BasePresenterPopup.Logout,
                      () => genericPopup.HideMenu());
        }

        public void ShowStartOperation()
        {
            ShowPopup("Start",
                      "Cancel",
                      "Start Simulation",
                      "You are about to start the Operation Simulation.\nGood luck!",
                      () => {
                            GUIManager.Instance.LoadGameScene();
                            GUIManager.MainMenu.HidePresenter();},
                      () => genericPopup.HideMenu());
        }

        public void ShowStartTutorial()
        {
            ShowPopup("Start",
                      "Cancel",
                      "Start Tutorial",
                      "You are about to start the interactive Tutorial.",
                      () => GUIManager.Instance.LoadTutorialScene(),
                      () => genericPopup.HideMenu());
        }
    }
}
