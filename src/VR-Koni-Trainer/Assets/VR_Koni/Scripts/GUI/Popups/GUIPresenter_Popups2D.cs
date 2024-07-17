using UnityEngine.Localization.Settings;
using VR_Koni.UserData;

namespace VR_Koni.GUI.Popups
{
    public class GUIPresenterPopups2D : BasePresenterPopup
    {
        public void ShowHeadsetWarning()
        {
            if(LocalizationSettings.SelectedLocale.Identifier.Code.ToLower().Equals("en"))
            {
                ShowPopup("Ok",
                          "noButton",
                          "Warning",
                          "If you are wearing accessories and glasses, remove them before putting on the VR glasses. If you want to keep your glasses on, make sure that the VR glasses are properly adjusted so that the VR glasses are not scratched.",
                          () => genericPopup.HideMenu(),
                          () => {});
            }
            else
            {
                ShowPopup("Ok",
                          "noButton",
                          "Warnung",
                          "Falls Sie Accessoires und eine Brille tragen, setzen Sie diese ab, bevor Sie die VR-Brille anziehen. Sollten Sie Ihre Brille aufbehalten wollen, stellen Sie sicher, dass die VR-Brille passend eingestellt ist, damit die VR-Brille nicht zerkratzen.",
                          () => genericPopup.HideMenu(),
                          () => {});
            }
        }
        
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

        public void ShowExportStatistics()
        {
            if(LocalizationSettings.SelectedLocale.Identifier.Code.ToLower().Equals("en"))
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
            else
            {
                ShowPopup("Exportieren",
                          "Abbrechen",
                          "Statistiken exportieren",
                          "Sie können nun alle Statistiken auf den Desktop exportieren.\nDie Daten werden im Ordner \"Surgery Data\" gelagert.",
                          () =>
                          {
                              // TODO : give User feedback (eg. Data exported to the desktop) (design team)
                              DataManager.Instance.ExportAllStats();
                              genericPopup.HideMenu();
                          },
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

        public void ShowStartVR()
        {
            if(LocalizationSettings.SelectedLocale.Identifier.Code.ToLower().Equals("en"))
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
            else
            {
                ShowPopup("Ok",
                          "Abbrechen",
                          "VR starten",
                          "Sie können nun die virtuelle Realität betreten.\nBitte ziehen Sie VR Headset und Controller an.",
                          () =>
                          {
                              GUIManager.Instance.Load3DMainMenuScene();
                              GUIManager.MainMenu.ShowHomeMenu();
                          },
                          () => genericPopup.HideMenu());
            }
        }
    }
}
