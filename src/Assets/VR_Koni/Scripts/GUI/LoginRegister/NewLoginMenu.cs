using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UserData;
using VR_Koni;

public class NewLoginMenu : BaseMenu
{
    [SerializeField] private Toggle toggleRegister;
    [SerializeField] private Button buttonLogin;
    [SerializeField] private Button buttonContinueAsGuest;
    [SerializeField] private TMP_InputField inputUsername;
    [SerializeField] private TMP_InputField inputPassword;


    private void Start()
    {
        toggleRegister.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowRegisterMenu(); });
        buttonLogin.onClick.AddListener(CheckCredentials);
        buttonContinueAsGuest.onClick.AddListener(delegate { GUIPresenter.Instance.ShowHomeMenu(); });
    }

    private void CheckCredentials()
    {
        if (DataManager.Instance.LogInUser(inputUsername.text, inputPassword.text))
        {
            GUIPresenter.Instance.ShowHomeMenu();
        }
        else
        {
            //TODO: error ui message (design team)
            Debug.LogWarning("User not in DB");
        }
    }
}
