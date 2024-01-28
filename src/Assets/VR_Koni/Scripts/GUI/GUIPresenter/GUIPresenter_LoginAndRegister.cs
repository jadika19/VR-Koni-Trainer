using DocumentFormat.OpenXml.Spreadsheet;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class GUIPresenterLoginAndRegister : GUIPresenter
    {
        [SerializeField] private LoginMenu loginMenu;
        [SerializeField] private RegisterMenu registerMenu;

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
            //beim wechseln markierungen etc resetten
            //auf inputfeld von password zugreifen und text + farbe resetten
            loginMenu.ShowMenu();
        }

        public void ShowRegisterMenu()
        {
            HideAllMenus();
            //beim wechseln markierungen etc resetten
            //auf inputfeld von inputpassword, inputrepeatpassword und inputusername zugreifen
            //text + farbe resetten
            registerMenu.ShowMenu();
        }
    }
}
