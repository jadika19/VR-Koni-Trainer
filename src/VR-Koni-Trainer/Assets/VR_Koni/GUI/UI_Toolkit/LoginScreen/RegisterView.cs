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
        
        private Label  linkToLoginScreenLabel;
        
        //placeholders
        private const string USERNAMEPLACEHOLDER = "Enter Username";
        private const string PASSWORDPLACEHOLDER = "Enter Password";
        private const string PASSWORDREPEATPLACEHOLDER = "Repeat Password";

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
            linkToLoginScreenLabel = rootElement.Q<Label>("LinkToLoginScreenLabel");
            ResetViewSelections();
        }

        public void SubscribeToEvents()
        {
            registerButton.clicked += Register;
            togglePasswordVisibilityButton.clicked += TogglePasswordVisibility;
            togglePasswordRepeatVisibilityButton.clicked += TogglePasswordRepeatVisibility;
            
            //Register focus events for placeholders
            usernameTextField.RegisterCallback<FocusInEvent>(OnUsernameFocusIn);
            usernameTextField.RegisterCallback<FocusOutEvent>(OnUsernameFocusOut);
            passwordTextField.RegisterCallback<FocusInEvent>(OnPasswordFocusIn);
            passwordTextField.RegisterCallback<FocusOutEvent>(OnPasswordFocusOut);
            passwordRepeatTextField.RegisterCallback<FocusInEvent>(OnPasswordRepeatFocusIn);
            passwordRepeatTextField.RegisterCallback<FocusOutEvent>(OnPasswordRepeatFocusOut);
            
            //Register Click event for Label
            linkToLoginScreenLabel.RegisterCallback<ClickEvent>(ShowLoginScreen);
        }

        public void UnsubscribeFromEvents()
        {
            registerButton.clicked -= Register;
            togglePasswordVisibilityButton.clicked -= TogglePasswordVisibility;
            togglePasswordRepeatVisibilityButton.clicked -= TogglePasswordRepeatVisibility;
            
            //Unregister focus events for placeholders
            usernameTextField.UnregisterCallback<FocusInEvent>(OnUsernameFocusIn);
            usernameTextField.UnregisterCallback<FocusOutEvent>(OnUsernameFocusOut);
            passwordTextField.UnregisterCallback<FocusInEvent>(OnPasswordFocusIn);
            passwordTextField.UnregisterCallback<FocusOutEvent>(OnPasswordFocusOut);
            passwordRepeatTextField.UnregisterCallback<FocusInEvent>(OnPasswordRepeatFocusIn);
            passwordRepeatTextField.UnregisterCallback<FocusOutEvent>(OnPasswordRepeatFocusOut);
            
            //Unregister Click event for label
            linkToLoginScreenLabel.UnregisterCallback<ClickEvent>(ShowLoginScreen);
        }

        public void ResetViewSelections()
        {
            usernameTextField.value = USERNAMEPLACEHOLDER;
            passwordTextField.value = PASSWORDPLACEHOLDER;
            passwordRepeatTextField.value = PASSWORDREPEATPLACEHOLDER;
            passwordTextField.SetPasswordVisibility(togglePasswordVisibilityButton, true);
            passwordRepeatTextField.SetPasswordVisibility(togglePasswordRepeatVisibilityButton, true);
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
        
        //Methods to handle focus events
        
        //TODO: check if it is necessary in unity 6
        private void OnUsernameFocusIn(FocusInEvent evt) => ClearUsernamePlaceholder(usernameTextField, USERNAMEPLACEHOLDER);
        private void OnUsernameFocusOut(FocusOutEvent evt) => RestoreUsernamePlaceholder(usernameTextField, USERNAMEPLACEHOLDER);
        private void OnPasswordFocusIn(FocusInEvent evt) => ClearPasswordPlaceholder(passwordTextField, PASSWORDPLACEHOLDER);
        private void OnPasswordFocusOut(FocusOutEvent evt) => RestorePasswordPlaceholder(passwordTextField, PASSWORDPLACEHOLDER);
        private void OnPasswordRepeatFocusIn(FocusInEvent evt) => ClearPasswordRepeatPlaceholder(passwordRepeatTextField, PASSWORDREPEATPLACEHOLDER);
        private void OnPasswordRepeatFocusOut(FocusOutEvent evt) => RestorePasswordRepeatPlaceholder(passwordRepeatTextField, PASSWORDREPEATPLACEHOLDER);
        
        // Clears the username-placeholder.
        private void ClearUsernamePlaceholder(TextField textField, string placeholder)
        {
            ClearPlaceholder(textField, placeholder);
        }
        
        // Clears the password-placeholder and toggles its visibility.
        private void ClearPasswordPlaceholder(TextField textField, string placeholder)
        {
            ClearPlaceholder(textField, placeholder);
            if (textField.value is PASSWORDPLACEHOLDER or "")
            {
                TogglePasswordVisibility();
            }
        }
        
        // Clears the password-repeat-placeholder and toggles its visibility.
        private void ClearPasswordRepeatPlaceholder(TextField textField, string placeholder)
        {
            ClearPlaceholder(textField, placeholder);
            if (textField.value is PASSWORDREPEATPLACEHOLDER or "")
            {
                TogglePasswordRepeatVisibility();
            }
        }

        // Restores the username-placeholder.
        private void RestoreUsernamePlaceholder(TextField textField, string placeholder)
        {
            RestorePlaceholder(textField, placeholder);
        }
        
        // Restores the password-placeholder and toggles its visibility.
        private void RestorePasswordPlaceholder(TextField textField, string placeholder)
        {
            RestorePlaceholder(textField, placeholder);
            if (textField.value is PASSWORDPLACEHOLDER or "")
            {
                TogglePasswordVisibility();
            }
        }
        
        // Restores the password-repeat-placeholder and toggles its visibility.
        private void RestorePasswordRepeatPlaceholder(TextField textField, string placeholder)
        {
            RestorePlaceholder(textField, placeholder);
            if (textField.value is PASSWORDREPEATPLACEHOLDER or "")
            {
                TogglePasswordRepeatVisibility();
            }
        }

        // Restores the placeholder if there is no input.
        private void RestorePlaceholder(TextField textField, string placeholder)
        {
            if (string.IsNullOrEmpty(textField.value))
            {
                textField.value = placeholder;
            }
        }
        
        // Clears the placeholder to take input.
        private void ClearPlaceholder(TextField textField, string placeholder)
        {
            if (string.Equals(textField.value, placeholder, StringComparison.OrdinalIgnoreCase))
            {
                textField.value = string.Empty;
            }
        }

        /// Handles the event to display the Login screen.
        private void ShowLoginScreen(ClickEvent evt)
        {
            LoginRegisterScreenManager.LoginScreenSelected?.Invoke(true);
        }
    }
    
}
