using System;
using UnityEngine.UIElements;
using VR_Koni.GUI.UI_Toolkit.Helper;
using VR_Koni.UserData;

namespace VR_Koni.GUI.UI_Toolkit.LoginScreen
{
    public class LoginView : IUIView
    {
        public VisualElement RootElement { get; private set; }

        private Button loginButton, guestLoginButton, togglePasswordVisibilityButton;
        private TextField usernameTextField, passwordTextField;
        private Label errorLabel;
        private Label linkToRegisterScreenLabel;
        
        // Placeholders.
        private const string USERNAMEPLACEHOLDER = "Enter Username";
        private const string PASSWORDPLACEHOLDER = "Enter Password";
        
        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            loginButton = rootElement.Q<Button>("LoginButton");
            guestLoginButton = rootElement.Q<Button>("GuestLoginButton");
            usernameTextField = rootElement.Q<TextField>("UsernameTextField");
            passwordTextField = rootElement.Q<TextField>("PasswordTextField");
            errorLabel = rootElement.Q<Label>("ErrorLabel");
            togglePasswordVisibilityButton = rootElement.Q<Button>("TogglePasswordVisibilityButton");
            linkToRegisterScreenLabel = rootElement.Q<Label>("LinkToRegisterScreenLabel");
            ResetViewSelections();
        }

        public void SubscribeToEvents()
        {
            loginButton.clicked += Login;
            guestLoginButton.clicked += GuestLogin;
            togglePasswordVisibilityButton.clicked += TogglePasswordVisibility;
            
            // Register focus events for placeholders.
            usernameTextField.RegisterCallback<FocusInEvent>(OnUsernameFocusIn);
            usernameTextField.RegisterCallback<FocusOutEvent>(OnUsernameFocusOut);
            passwordTextField.RegisterCallback<FocusInEvent>(OnPasswordFocusIn);
            passwordTextField.RegisterCallback<FocusOutEvent>(OnPasswordFocusOut);
            
            // Register click event for label
            linkToRegisterScreenLabel.RegisterCallback<ClickEvent>(ShowRegisterScreen);
        }

        public void UnsubscribeFromEvents()
        {
            loginButton.clicked -= Login;
            guestLoginButton.clicked -= GuestLogin;
            togglePasswordVisibilityButton.clicked -= TogglePasswordVisibility;
            
            // Unregister focus events for placeholders.
            usernameTextField.UnregisterCallback<FocusInEvent>(OnUsernameFocusIn);
            usernameTextField.UnregisterCallback<FocusOutEvent>(OnUsernameFocusOut);
            passwordTextField.UnregisterCallback<FocusInEvent>(OnPasswordFocusIn);
            passwordTextField.UnregisterCallback<FocusOutEvent>(OnPasswordFocusOut);
            
            // Unregister Click events for label
            linkToRegisterScreenLabel.UnregisterCallback<ClickEvent>(ShowRegisterScreen);
        }

        public void ResetViewSelections()
        {
            usernameTextField.value = USERNAMEPLACEHOLDER;
            passwordTextField.value = PASSWORDPLACEHOLDER;
            passwordTextField.SetPasswordVisibility(togglePasswordVisibilityButton, true);
            errorLabel.SetIsVisible(false);
        }

        private void TogglePasswordVisibility() => passwordTextField.TogglePasswordVisibility(togglePasswordVisibilityButton);

        private void GuestLogin()
        {
            DataManager.Instance.LogInGuest();
            ApplicationManager.SwitchToMainMenu();
        }

        private void Login()
        {
            errorLabel.SetIsVisible(false);

            if (string.IsNullOrWhiteSpace(usernameTextField.value) || string.IsNullOrWhiteSpace(passwordTextField.value))
            {
                errorLabel.text = "Please enter your name and password";
                errorLabel.SetIsVisible(true);
                return;
            }

            if (!DataManager.Instance.LogInUser(usernameTextField.value, passwordTextField.value))
            {
                errorLabel.text = "Invalid username or password. Please try again.";
                errorLabel.SetIsVisible(true);
                return;
            }

            ApplicationManager.SwitchToMainMenu();
        }
        
        // Methods to handle focus events.
        private void OnUsernameFocusIn(FocusInEvent evt) => ClearUsernamePlaceholder(usernameTextField, USERNAMEPLACEHOLDER);
        private void OnUsernameFocusOut(FocusOutEvent evt) => RestoreUsernamePlaceholder(usernameTextField, USERNAMEPLACEHOLDER);
        private void OnPasswordFocusIn(FocusInEvent evt) => ClearPasswordPlaceholder(passwordTextField, PASSWORDPLACEHOLDER);
        private void OnPasswordFocusOut(FocusOutEvent evt) => RestorePasswordPlaceholder(passwordTextField, PASSWORDPLACEHOLDER);

        // Clears username-placeholder.
        private void ClearUsernamePlaceholder(TextField textField, string placeholder)
        {
            ClearPlaceholder(textField, placeholder);
        }
        
        // Clears password-placeholder and toggles its visibility.
        private void ClearPasswordPlaceholder(TextField textField, string placeholder)
        {
            ClearPlaceholder(textField, placeholder);
            if (textField.value is PASSWORDPLACEHOLDER or "")
            {
                TogglePasswordVisibility();
            }
        }

        // Restores username-placeholder.
        private void RestoreUsernamePlaceholder(TextField textField, string placeholder)
        {
            RestorePlaceholder(textField, placeholder);
        }
        
        // Restores password-placeholder and toggles its visibility.
        private void RestorePasswordPlaceholder(TextField textField, string placeholder)
        {
            RestorePlaceholder(textField, placeholder);
            if (textField.value is PASSWORDPLACEHOLDER or "")
            {
                TogglePasswordVisibility();
            }
        }

        // Restores the placeholder when there is no input.
        private void RestorePlaceholder(TextField textField, string placeholder)
        {
            if (string.IsNullOrEmpty(textField.value))
            {
                textField.value = placeholder;
            }
        }
        
        // Clears placeholder to take input.
        private void ClearPlaceholder(TextField textField, string placeholder)
        {
            if (string.Equals(textField.value, placeholder, StringComparison.OrdinalIgnoreCase))
            {
                textField.value = string.Empty;
            }
        }

        // Handles the event to display the Register screen.
        private void ShowRegisterScreen(ClickEvent evt)
        {
            LoginRegisterScreenManager.LoginScreenSelected?.Invoke(false);
        }
    }
}
