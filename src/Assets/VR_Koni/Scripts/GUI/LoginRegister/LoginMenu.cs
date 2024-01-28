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
    private Color originalColor;
    private bool isColorChanging = false;
    private float colorChangeStartTime;
    private float colorChangeDuration = 3f; // Duration in seconds

    private void Start()
    {
        buttonLogin.onClick.AddListener(CheckCredentials);
        buttonContinueAsGuest.onClick.AddListener(LogInGuest);
        inputUsername.Select();
        inputUsername.ActivateInputField();
        originalColor = inputPassword.GetComponent<Outline>().effectColor;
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
        }
        else
        {
            //TODO: error ui message (design team)
            Debug.LogWarning("User not in DB");

            //change colour of outline to red
            PasswordToRed();
        }
    }

    void PasswordToRed()
    {
        inputPassword.GetComponent<Outline>().effectColor = Color.red;
        inputPassword.text = "";
        inputPassword.placeholder.GetComponent<TextMeshProUGUI>().text = "User does not exist or wrong password!";
        
        isColorChanging = true;
        colorChangeStartTime = Time.time;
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
        
        // Check if the outline color is changing and if it's time to revert back to original color
        if (isColorChanging && Time.time - colorChangeStartTime >= colorChangeDuration)
        {
            inputPassword.GetComponent<Outline>().effectColor = originalColor;
            inputPassword.placeholder.GetComponent<TextMeshProUGUI>().text = "Enter your password";
            isColorChanging = false;
        }
        
    }
}
