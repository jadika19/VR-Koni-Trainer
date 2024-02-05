using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class GUIPresenterLoginAndRegister : GUIPresenter
    {
        [SerializeField] private LoginMenu loginMenu;
        [SerializeField] private RegisterMenu registerMenu;
        [SerializeField] private RegisterSuccessPopup registerSuccessPopup;
        [SerializeField] private PasswordDontMatchPopup passwordDontMatchPopup;
        [SerializeField] private UserAlreadyExistsPopup userAlreadyExistsPopup;
        [SerializeField] private WrongPasswordUserPopup wrongPasswordUserPopup;

        [SerializeField] private Toggle toggleLogin;
        [SerializeField] private Toggle toggleRegister;

        private void Start()
        {
            toggleLogin.onValueChanged.AddListener(_ => GUIManager.Login.ShowNewLoginMenu());
            toggleRegister.onValueChanged.AddListener(_ => GUIManager.Login.ShowRegisterMenu());

            ShowNewLoginMenu();
        }

        public void ClearLoginFields()
        {
            loginMenu.ClearCredentials();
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
        
        public void ShowPasswordDontMatchPopup()
        {
            passwordDontMatchPopup.ShowMenu();
            passwordDontMatchPopup.setTime();
            passwordDontMatchPopup.setChanging();
        }
        
        public void HidePasswordDontMatchPopup()
        {
            passwordDontMatchPopup.HideMenu();
        }
        
        public void ShowUserAlreadyExistsPopup()
        {
            userAlreadyExistsPopup.ShowMenu();
            userAlreadyExistsPopup.setTime();
            userAlreadyExistsPopup.setChanging();
        }
        
        public void HideUserAlreadyExistsPopup()
        {
            userAlreadyExistsPopup.HideMenu();
        }
        
        public void ShowWrongPasswordUserPopup()
        {
            wrongPasswordUserPopup.ShowMenu();
            wrongPasswordUserPopup.setTime();
            wrongPasswordUserPopup.setChanging();
        }
        
        public void HideWrongPasswordUserPopup()
        {
            wrongPasswordUserPopup.HideMenu();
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
