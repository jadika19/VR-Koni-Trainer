using System;
using UnityEngine.UIElements;
using VR_Koni.GUI.UI_Toolkit.Helper;
using VR_Koni.UserData;

namespace VR_Koni.GUI.UI_Toolkit.LoginScreen
{
    public class RegisterView : IUIView
    {
        public VisualElement RootElement { get; private set; }

        private Button registerButton, togglePasswordVisibilityButton, togglePasswordRepeatVisibilityButton;
        private TextField usernameTextField, passwordTextField, passwordRepeatTextField;
        private Label errorLabel;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            registerButton = rootElement.Q<Button>("LoginButton");
            usernameTextField = rootElement.Q<TextField>("UsernameTextField");
            passwordTextField = rootElement.Q<TextField>("PasswordTextField");
            passwordRepeatTextField = rootElement.Q<TextField>("PasswordRepeatTextField");
            errorLabel = rootElement.Q<Label>("ErrorLabel");
            togglePasswordVisibilityButton = rootElement.Q<Button>("TogglePasswordVisibilityButton");
            togglePasswordRepeatVisibilityButton = rootElement.Q<Button>("TogglePasswordRepeatVisibilityButton");
            ResetViewSelections();
        }

        public void SubscribeToEvents()
        {
            registerButton.clicked += Register;
            togglePasswordVisibilityButton.clicked += TogglePasswordVisibility;
            togglePasswordRepeatVisibilityButton.clicked += TogglePasswordRepeatVisibility;
        }

        public void UnsubscribeFromEvents()
        {
            registerButton.clicked -= Register;
            togglePasswordVisibilityButton.clicked -= TogglePasswordVisibility;
            togglePasswordRepeatVisibilityButton.clicked -= TogglePasswordRepeatVisibility;
        }

        public void ResetViewSelections()
        {
            usernameTextField.value = string.Empty;
            passwordTextField.value = string.Empty;
            passwordRepeatTextField.value = string.Empty;
            passwordTextField.SetPasswordVisibility(togglePasswordVisibilityButton, false);
            passwordRepeatTextField.SetPasswordVisibility(togglePasswordRepeatVisibilityButton, false);
        }

        private void TogglePasswordVisibility() => passwordTextField.TogglePasswordVisibility(togglePasswordVisibilityButton);
        private void TogglePasswordRepeatVisibility() => passwordRepeatTextField.TogglePasswordVisibility(togglePasswordRepeatVisibilityButton);

        private void Register()
        {
            if (string.IsNullOrWhiteSpace(usernameTextField.value) || string.IsNullOrWhiteSpace(passwordTextField.value))
            {
                errorLabel.text = "Please enter your name and password";
                errorLabel.SetIsVisible(true);
                return;
            }

            if (!passwordTextField.value.Equals(passwordRepeatTextField.value, StringComparison.CurrentCulture))
            {
                errorLabel.text = "The password don't match";
                errorLabel.SetIsVisible(true);
                return;
            }

            if (!DataManager.Instance.CreateUser(usernameTextField.value, passwordTextField.value))
            {
                errorLabel.text = "This user already exists";
                errorLabel.SetIsVisible(true);
                return;
            }

            if (!DataManager.Instance.LogInUser(usernameTextField.value, passwordTextField.value))
            {
                errorLabel.text = "Contact Darmstadt";
                errorLabel.SetIsVisible(true);
                return;
            }
            
             //TODO: feedback ui user created
             ApplicationManager.SwitchToMainMenu();
        }
    }
}
