using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Playables;
using VR_Koni;

public class LoginMenu : BaseMenu
{
    [SerializeField] private Button buttonLogin;
    [SerializeField] private Button buttonContinueAsGuest;
    [SerializeField] private TMP_InputField inputUsername;
    [SerializeField] private TMP_InputField inputPassword;
    public Text notificationText;

    private void Start()
    {
        buttonLogin.onClick.AddListener(CheckCredentials);
        buttonContinueAsGuest.onClick.AddListener(LogInGuest);
        inputUsername.Select();
        inputUsername.ActivateInputField();
    }

    private void LogInGuest()
    {
        DataManager.Instance.LogInGuest();
        GUIManager.MainMenu.ShowHomeMenu();
        inputPassword.GetComponent<Outline>().effectColor = Color.black;
        inputPassword.placeholder.GetComponent<TextMeshProUGUI>().text = "Enter your password";

    }

    private void CheckCredentials()
    {
        if (DataManager.Instance.LogInUser(inputUsername.text, inputPassword.text))
        {
            GUIManager.MainMenu.ShowHomeMenu();
            inputPassword.GetComponent<Outline>().effectColor = Color.black;
            inputPassword.placeholder.GetComponent<TextMeshProUGUI>().text = "Enter your password";
        }
        else
        {
            //TODO: error ui message (design team)
            Debug.LogWarning("User not in DB");
            
            //placeholder text change
            inputPassword.text = "";
            inputPassword.placeholder.GetComponent<TextMeshProUGUI>().text = "User does not exist or wrong password!";
            
            //change colour of outline to red
            inputPassword.GetComponent<Outline>().effectColor = Color.red;
            
            
            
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
            else
            {
                inputUsername.Select();
                inputUsername.ActivateInputField();
                
            }
        }

        if (Input.GetKeyDown(KeyCode.Return))
            CheckCredentials();
    }
}
