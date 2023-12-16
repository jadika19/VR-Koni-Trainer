using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UserData;
using VR_Koni;

public class RegisterMenu : BaseMenu
{
    [SerializeField] private Toggle toggleLogin;
    [SerializeField] private Button buttonRegister;
    [SerializeField] private TMP_InputField inputUsername;
    [SerializeField] private TMP_InputField inputPassword;
    [SerializeField] private TMP_InputField inputRepeatPassword;

    private void Start()
    {
        toggleLogin.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowNewLoginMenu(); });
        buttonRegister.onClick.AddListener(CreateUser);
        inputUsername.Select();
        inputUsername.ActivateInputField();
    }

    private void CreateUser()
    {
        //TODO: for some reason gets called twice

        Debug.LogError("Hey Listen!");

        if(inputPassword.text.Equals(inputRepeatPassword.text, System.StringComparison.Ordinal))
        {
            if(DataManager.Instance.CreateUser(inputUsername.text, inputPassword.text))
            {
                //TODO: feedback ui user created (design team)
                GUIPresenter.Instance.ShowNewLoginMenu();
            } else {
                //TODO: error ui message (design team)
                Debug.LogWarning("User already exists");
            }
        } else {
            //TODO: error ui message (design team)
            Debug.LogWarning("Passwords not equal");
        }
    }

    private void Update() {
        if(Input.GetKeyDown(KeyCode.Tab)) {
            if(inputUsername.isFocused) {
                inputPassword.Select();
                inputPassword.ActivateInputField();
            } else if(inputPassword.isFocused) {
                inputRepeatPassword.Select();
                inputRepeatPassword.ActivateInputField();
            } else {
                inputUsername.Select();
                inputUsername.ActivateInputField();
            }
        }

        if(Input.GetKeyDown(KeyCode.Return)) {
            CreateUser();
        }
    }
}
