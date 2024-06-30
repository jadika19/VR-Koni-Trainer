using UnityEngine.Localization.Settings;

namespace VR_Koni.GUI.Popups
{
    public class GUIPresenterPopups3D : BasePresenterPopup
    {
        public void ShowCloseApplication()
        {
            if(LocalizationSettings.SelectedLocale.Identifier.Code.ToLower().Equals("en"))
            {
                ShowPopup("Ok",
                          "Cancel",
                          "Close Application",
                          "You are about to close the Application.\nThank you for using the VR KoniTrainer!",
                          GUIManager.QuitApplication,
                          () => genericPopup.HideMenu());
            }
            else
            {
                ShowPopup("Ok",
                          "Abbrechen",
                          "Beenden",
                          "Sie können nun den VR Koni Trainer beenden.\nVielen dank für die Nutzung des Trainers!",
                          GUIManager.QuitApplication,
                          () => genericPopup.HideMenu());
            }
        }

        public void ShowGoTo2DMenu()
        {
            if(LocalizationSettings.SelectedLocale.Identifier.Code.ToLower().Equals("en"))
            {
                ShowPopup("Ok",
                          "Cancel",
                          "Go To 2D-Menu",
                          "You are about to exit the Virtual Reality and go to the 2D-Menu.\nPlease remove your VR goggles and VR controller.",
                          () => GUIManager.Instance.Load2DMainMenuScene(),
                          () => genericPopup.HideMenu());
            }
            else
            {
                ShowPopup("Ok",
                          "Abbrechen",
                          "Zum 2D-Menü",
                          "Sie werden nun VR verlassen und ins 2D Menü zurückkehren.\nBitte ziehen sie VR Headset und Brille ab.",
                          () => GUIManager.Instance.Load2DMainMenuScene(),
                          () => genericPopup.HideMenu());
            }
        }

        public void ShowLogout()
        {
            if(LocalizationSettings.SelectedLocale.Identifier.Code.ToLower().Equals("en"))
            {
                ShowPopup("Logout",
                          "Cancel",
                          "Logout",
                          "You are about to log out of your account.",
                          Logout,
                          () => genericPopup.HideMenu());
            }
            else
            {
                ShowPopup("Abmelden",
                          "Abbrechen",
                          "Abmelden",
                          "Sie können sich nun von ihrem Account abmelden.",
                          Logout,
                          () => genericPopup.HideMenu());
            }
        }

        public void ShowStartOperation()
        {
            if(LocalizationSettings.SelectedLocale.Identifier.Code.ToLower().Equals("en"))
            {
                ShowPopup("Start",
                          "Cancel",
                          "Start Operation",
                          "You are about to start the Operation Simulation.",
                          () => {
                              GUIManager.Instance.LoadGameScene();
                              GUIManager.MainMenu.HidePresenter();},
                          () => genericPopup.HideMenu());
            }
            else
            {
                ShowPopup("Starten",
                          "Abbrechen",
                          "Operation starten",
                          "Sie können nun die Operation starten.",
                          () => {
                              GUIManager.Instance.LoadGameScene();
                              GUIManager.MainMenu.HidePresenter();},
                          () => genericPopup.HideMenu());
            }
        }

        public void ShowStartTutorial()
        {
            if(LocalizationSettings.SelectedLocale.Identifier.Code.ToLower().Equals("en"))
            {
                ShowPopup("Start",
                          "Cancel",
                          "Start Tutorial",
                          "You are about to start the interactive Tutorial.",
                          () => GUIManager.Instance.loadGameTutorialScene(),
                          () => genericPopup.HideMenu());
            }
            else
            {
                ShowPopup("Starten",
                          "Abbrechen",
                          "Tutorial starten",
                          "Sie können nun das Tutorial starten.",
                          () => GUIManager.Instance.loadGameTutorialScene(),
                          () => genericPopup.HideMenu());
            }
        }
    }
}
