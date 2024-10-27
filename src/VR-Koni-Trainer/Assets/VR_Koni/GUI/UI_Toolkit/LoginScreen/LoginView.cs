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


        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            loginButton = rootElement.Q<Button>("LoginButton");
            guestLoginButton = rootElement.Q<Button>("GuestLoginButton");
            usernameTextField = rootElement.Q<TextField>("UsernameTextField");
            passwordTextField = rootElement.Q<TextField>("PasswordTextField");
            errorLabel = rootElement.Q<Label>("ErrorLabel");
            togglePasswordVisibilityButton = rootElement.Q<Button>("TogglePasswordVisibilityButton");
            ResetViewSelections();
        }

        public void SubscribeToEvents()
        {
            loginButton.clicked += Login;
            guestLoginButton.clicked += GuestLogin;
            togglePasswordVisibilityButton.clicked += TogglePasswordVisibility;
        }

        public void UnsubscribeFromEvents()
        {
            loginButton.clicked -= Login;
            guestLoginButton.clicked -= GuestLogin;
            togglePasswordVisibilityButton.clicked -= TogglePasswordVisibility;
        }

        public void ResetViewSelections()
        {
            usernameTextField.value = string.Empty;
            passwordTextField.value = string.Empty;
            passwordTextField.SetPasswordVisibility(togglePasswordVisibilityButton, false);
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
    }
}
