namespace VR_Koni
{
    public class GUIPresenterPopups2D : BasePresenterPopup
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

        public void ShowExportStatistics()
        {
            ShowPopup("Export",
                      "Cancel",
                      "Export Statistics",
                      "You are about to export all Statistics to the desktop.\nThe files are located in \"Surgery Data\" directory on your desktop.",
                      () =>
                      {
                          // TODO : give User feedback (eg. Data exported to the desktop) (design team)
                          DataManager.Instance.ExportAllStats();
                          genericPopup.HideMenu();
                      },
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

        public void ShowStartVR()
        {
            ShowPopup("Ok",
                      "Cancel",
                      "Start VR",
                      "You are about to enter Virtual Reality.\nPlease put on your VR goggles and grab your VR controller.",
                      () =>
                      {
                          GUIManager.Instance.Load3DMainMenuScene();
                          GUIManager.MainMenu.ShowHomeMenu();
                      },
                      () => genericPopup.HideMenu());
        }
    }
}
