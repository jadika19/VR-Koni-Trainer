using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace VR_Koni
{
    public class LoginMenu : BaseMenu
    {
        [SerializeField] private TextMeshProUGUI inputUsername;
        [SerializeField] private TextMeshProUGUI inputPassword;
        [SerializeField] private Button buttonLogin;
        [SerializeField] private Button buttonQuitApplication;

        void Start()
        {
            buttonLogin.onClick.AddListener(delegate { GUIPresenter.Instance.ShowMainMenu(); });
            buttonQuitApplication.onClick.AddListener(Application.Quit);
        }
    }
}