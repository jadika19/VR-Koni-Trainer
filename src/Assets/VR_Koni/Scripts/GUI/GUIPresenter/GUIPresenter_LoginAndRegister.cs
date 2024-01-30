using DocumentFormat.OpenXml.Spreadsheet;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class GUIPresenterLoginAndRegister : GUIPresenter
    {
        [SerializeField] private LoginMenu loginMenu;
        [SerializeField] private RegisterMenu registerMenu;
        [SerializeField] private RegisterSuccessPopup registerSuccessPopup;

        [SerializeField] private Toggle toggleLogin;
        [SerializeField] private Toggle toggleRegister;

        private void Start()
        {
            toggleLogin.onValueChanged.AddListener(_ => GUIManager.Login.ShowNewLoginMenu());
            toggleRegister.onValueChanged.AddListener(_ => GUIManager.Login.ShowRegisterMenu());

            ShowNewLoginMenu();
        }

        private void HideAllMenus()
        {
            ShowPresenter();
            GUIManager.MainMenu.HidePresenter();
            
            loginMenu.HideMenu();
            registerMenu.HideMenu();
        }

        public void ShowNewLoginMenu()
        {
            HideAllMenus();
            loginMenu.ShowMenu();
        }

        public void ShowRegisterMenu()
        {
            HideAllMenus();
            registerMenu.ShowMenu();
        }
        
        public void ShowRegisterSuccessPopup()
        {
            registerSuccessPopup.ShowMenu();
            registerSuccessPopup.setTime();
            registerSuccessPopup.setChanging();
        }
        
        public void HideRegisterSuccessPopup()
        {
            registerSuccessPopup.HideMenu();
        }
    }
}
