using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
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
        inputUsername.text = "";
        inputPassword.text = "";
    }

    private bool CheckInput()
    {
        return inputUsername.text.Any() && inputPassword.text.Any();
    }
    private void CheckCredentials()
    {
        if (!CheckInput()) return;
        if (DataManager.Instance.LogInUser(inputUsername.text, inputPassword.text))
        {
            GUIManager.MainMenu.ShowHomeMenu();
            inputUsername.text = "";
            inputPassword.text = "";
        }
        else
        {
            //TODO: error ui message (design team)
            Debug.LogWarning("User not in DB");

            //change colour of outline to red
            SetInputFieldsToRed();
            GUIManager.Login.ShowWrongPasswordUserPopup();
        }
    }

    private void SetInputFieldsToRed()
    {
        inputPassword.GetComponent<Outline>().effectColor = Color.red;
        inputUsername.GetComponent<Outline>().effectColor = Color.red;
        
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
            inputUsername.GetComponent<Outline>().effectColor = originalColor;
            inputPassword.GetComponent<Outline>().effectColor = originalColor;
            isColorChanging = false;
        }
    }

    public void ClearCredentials()
    {
        inputUsername.text = "";
        inputPassword.text = "";
    }
}
