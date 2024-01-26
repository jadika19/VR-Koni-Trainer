using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VR_Koni;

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

    private void CreateUser()
    {
        if (inputPassword.text.Equals(inputRepeatPassword.text, System.StringComparison.Ordinal))
        {
            if (DataManager.Instance.CreateUser(inputUsername.text, inputPassword.text))
            {
                //TODO: feedback ui user created (design team)
                GUIManager.Login.ShowNewLoginMenu();
                inputPassword.GetComponent<Outline>().effectColor = Color.black;
                inputRepeatPassword.GetComponent<Outline>().effectColor = Color.black;
                inputUsername.GetComponent<Outline>().effectColor = Color.black;
                inputUsername.placeholder.GetComponent<TextMeshProUGUI>().text = "Enter your username";
                inputRepeatPassword.placeholder.GetComponent<TextMeshProUGUI>().text = "Repeat your password";
            }
            else
            {
                //TODO: error ui message (design team)
                Debug.LogWarning("User already exists");
                inputUsername.text = "";
                inputUsername.placeholder.GetComponent<TextMeshProUGUI>().text = "User already exists";
                inputRepeatPassword.placeholder.GetComponent<TextMeshProUGUI>().text = "Repeat your password";
                inputPassword.GetComponent<Outline>().effectColor = Color.black;
                inputRepeatPassword.GetComponent<Outline>().effectColor = Color.black;
                inputUsername.GetComponent<Outline>().effectColor = Color.red;
            }
        }
        else
        {
            //TODO: error ui message (design team)
            Debug.LogWarning("Passwords not equal");
            
            inputRepeatPassword.text = "";
            inputRepeatPassword.placeholder.GetComponent<TextMeshProUGUI>().text = "Passwords dont match";
            inputUsername.placeholder.GetComponent<TextMeshProUGUI>().text = "Enter your username";
            inputUsername.GetComponent<Outline>().effectColor = Color.black;
            inputPassword.GetComponent<Outline>().effectColor = Color.red;
            inputRepeatPassword.GetComponent<Outline>().effectColor = Color.red;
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
