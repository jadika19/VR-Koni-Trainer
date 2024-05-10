using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VR_Koni.UserData;

namespace VR_Koni.GUI.LoginRegister
{
    public class RegisterMenu : FadingMenu
    {
        [SerializeField] private Button buttonRegister;
        [SerializeField] private TMP_InputField inputUsername;
        [SerializeField] private TMP_InputField inputPassword;
        [SerializeField] private TMP_InputField inputRepeatPassword;
        private Color originalColor;
        private bool isColorChanging;
        private float colorChangeStartTime;
        private const float COLOR_CHANGE_DURATION = 3f; // Duration in seconds

        private void Start()
        {
            originalColor = inputPassword.GetComponent<Outline>().effectColor;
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
                    GUIManager.Login.ShowRegisterSuccessPopup();
                }
                else
                {
                    //TODO: error ui message (design team)
                    Debug.LogWarning("User already exists");
                    UserToRed();
                    GUIManager.Login.ShowUserAlreadyExistsPopup();
                }
            }
            else
            {
                //TODO: error ui message (design team)
                Debug.LogWarning("Passwords not equal");

                PasswordToRed();
                GUIManager.Login.ShowPasswordDontMatchPopup();
            }
        }

        private void UserToRed()
        {
            inputUsername.GetComponent<Outline>().effectColor = Color.red;
            isColorChanging = true;
            colorChangeStartTime = Time.time;
        }

        private void PasswordToRed()
        {
            inputRepeatPassword.text = "";
            inputPassword.text = "";
            inputPassword.GetComponent<Outline>().effectColor = Color.red;
            inputRepeatPassword.GetComponent<Outline>().effectColor = Color.red;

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
                GUIManager.Login.ClearLoginFields();
                CreateUser();
            }

            // Check if the outline color is changing and if it's time to revert back to original color
            if (isColorChanging && Time.time - colorChangeStartTime >= COLOR_CHANGE_DURATION)
            {
                inputUsername.GetComponent<Outline>().effectColor = originalColor;
                inputRepeatPassword.GetComponent<Outline>().effectColor = originalColor;
                inputPassword.GetComponent<Outline>().effectColor = originalColor;
                isColorChanging = false;
            }
        }
    }
}
