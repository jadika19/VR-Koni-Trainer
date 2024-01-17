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
        buttonContinueAsGuest.onClick.AddListener(LogInGuest);
        inputUsername.Select();
        inputUsername.ActivateInputField();
    }

    private void LogInGuest()
    {
        DataManager.Instance.LogInGuest();
        GUIPresenter.Instance.ShowHomeMenu();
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

    private void Update() {
        if(Input.GetKeyDown(KeyCode.Tab)) {
            if(inputUsername.isFocused) {
                inputPassword.Select();
                inputPassword.ActivateInputField();
            } else {
                inputUsername.Select();
                inputUsername.ActivateInputField();
            }
        }

        if(Input.GetKeyDown(KeyCode.Return)) {
            CheckCredentials();
        }
    }
}
