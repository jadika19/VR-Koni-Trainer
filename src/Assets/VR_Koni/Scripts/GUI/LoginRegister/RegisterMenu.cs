using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VR_Koni;
using System.Linq;

public class RegisterMenu : BaseMenu
{
    [SerializeField] private Button buttonRegister;
    [SerializeField] private TMP_InputField inputUsername;
    [SerializeField] private TMP_InputField inputPassword;
    [SerializeField] private TMP_InputField inputRepeatPassword;

    private void Start()
    {
        buttonRegister.onClick.AddListener(CreateUser);
        inputUsername.Select();
        inputUsername.ActivateInputField();
    }

    private bool CheckInput()
    {
        return inputPassword.text.Equals(inputRepeatPassword.text, System.StringComparison.Ordinal) &&
            inputUsername.text.Any() &&
            inputPassword.text.Any();
    }

    private void CreateUser()
    {
        if (CheckInput())
        {
            if (DataManager.Instance.CreateUser(inputUsername.text, inputPassword.text))
            {
                //TODO: feedback ui user created (design team)
                GUIManager.Login.ShowNewLoginMenu();
                inputUsername.text = "";
                inputPassword.text = "";
                inputRepeatPassword.text = "";
            }
            else
            {
                //TODO: error ui message (design team)
                Debug.LogWarning("User already exists");
            }
        }
        else
        {
            //TODO: error ui message (design team)
            Debug.LogWarning("Passwords not equal");
        }
    }

    private void Update()
    {
        if (!canvasGroup.interactable)
            return;

        if (Input.GetKeyDown(KeyCode.Tab))
        {
            if (inputUsername.isFocused)
            {
                inputPassword.Select();
                inputPassword.ActivateInputField();
            }
            else if (inputPassword.isFocused)
            {
                inputRepeatPassword.Select();
                inputRepeatPassword.ActivateInputField();
            }
            else
            {
                inputUsername.Select();
                inputUsername.ActivateInputField();
            }
        }

        if (Input.GetKeyDown(KeyCode.Return))
        {
            CreateUser();
        }
    }
}
