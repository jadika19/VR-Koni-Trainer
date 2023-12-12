using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UserData;

namespace VR_Koni
{
    public class LoginMenu : BaseMenu
    {
        [SerializeField] private TMP_InputField inputUsername;
        [SerializeField] private TMP_InputField inputPassword; // TODO: needs to be changed to password later
        [SerializeField] private Button buttonLogin;
        [SerializeField] private Button buttonQuitApplication;

        private void Start()
        {
            buttonLogin.onClick.AddListener(CheckCredentials);
            buttonQuitApplication.onClick.AddListener(Application.Quit);
        }

        private void CheckCredentials()
        {
            if(DataManager.Instance.LogInUser(inputUsername.text, inputPassword.text))
            {
                User u = DataManager.Instance.CurrentUser;
                // TODO: remove
                u.AddSurgery(new Surgery(u));
                u.AddSurgery(new Surgery(u));
                //GUIPresenter.Instance.ShowMainMenu();
                DataManager.Instance.ExportAllStats();
            } else {
                DataManager.Instance.CreateUser(inputUsername.text, inputPassword.text);
            }
        }
    }
}
