using System;
using Unity.Properties;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using VR_Koni.Features.Authentication;
using VR_Koni.GUI;
using VR_Koni.UI.Base;

namespace VR_Koni.UI.Views.LoginRegister.SubViews.Login.Scripts
{
    public class LoginView : IUIView
    {
        public VisualElement RootElement { get; private set; }

        // Public for Presenter
        public Button LoginButton   { get; private set; }
        public Label  RegisterLink  { get; private set; }
        public string Username      => usernameTextField.value.Trim();
        public string Password      => passwordTextField.value;

        /// <summary>Fired when user presses Enter on the password field.</summary>
        public event Action SubmitRequested;

        private Button togglePasswordVisibilityButton;
        private TextField usernameTextField, passwordTextField;
        private Label errorLabel;

        #region LocalizationStrings

        private readonly LocalizedString usernamePlaceholder = new()
        {
            TableReference      = ProjectConstants.StringTableAuth,
            TableEntryReference = "UsernamePlaceholder"
        };

        private readonly LocalizedString passwordPlaceholder = new()
        {
            TableReference      = ProjectConstants.StringTableAuth,
            TableEntryReference = "PasswordPlaceholder"
        };

        #endregion

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            LoginButton  = rootElement.Q<Button>("LoginButton");
            usernameTextField = rootElement.Q<TextField>("UsernameTextField");
            passwordTextField = rootElement.Q<TextField>("PasswordTextField");
            errorLabel = rootElement.Q<Label>("ErrorLabel");
            togglePasswordVisibilityButton = rootElement.Q<Button>("TogglePasswordVisibilityButton");
            RegisterLink = rootElement.Q<Label>("LinkToRegisterScreenLabel");

            ResetViewSelections();
        }

        public void SubscribeToEvents()
        {
            togglePasswordVisibilityButton.clicked += TogglePasswordVisibility;

            // Register focus events for placeholders.
            usernameTextField.RegisterCallback<FocusInEvent>(OnUsernameFocusIn);
            usernameTextField.RegisterCallback<FocusOutEvent>(OnUsernameFocusOut);
            usernameTextField.RegisterCallback<KeyDownEvent>(InputFieldOnEnterPressed, TrickleDown.TrickleDown);
            usernameTextField.RegisterCallback<NavigationSubmitEvent>(OnSubmit);
            passwordTextField.RegisterCallback<FocusInEvent>(OnPasswordFocusIn);
            passwordTextField.RegisterCallback<FocusOutEvent>(OnPasswordFocusOut);
            passwordTextField.RegisterCallback<KeyDownEvent>(InputFieldOnEnterPressed, TrickleDown.TrickleDown);
            passwordTextField.RegisterCallback<NavigationSubmitEvent>(OnSubmit);

            // Subscribe to locale change
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

            // NOTE: LoginButton.clicked and RegisterLink click are wired by Presenter
        }

        public void UnsubscribeFromEvents()
        {
            togglePasswordVisibilityButton.clicked -= TogglePasswordVisibility;

            // Unregister focus events for placeholders.
            usernameTextField.UnregisterCallback<FocusInEvent>(OnUsernameFocusIn);
            usernameTextField.UnregisterCallback<FocusOutEvent>(OnUsernameFocusOut);
            usernameTextField.UnregisterCallback<KeyDownEvent>(InputFieldOnEnterPressed, TrickleDown.TrickleDown);
            usernameTextField.UnregisterCallback<NavigationSubmitEvent>(OnSubmit);
            passwordTextField.UnregisterCallback<FocusInEvent>(OnPasswordFocusIn);
            passwordTextField.UnregisterCallback<FocusOutEvent>(OnPasswordFocusOut);
            passwordTextField.UnregisterCallback<KeyDownEvent>(InputFieldOnEnterPressed, TrickleDown.TrickleDown);
            passwordTextField.UnregisterCallback<NavigationSubmitEvent>(OnSubmit);

            // Unsubscribe from locale change
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        public void ResetViewSelections()
        {
            UpdatePlaceholders();
            passwordTextField.SetPasswordVisibility(togglePasswordVisibilityButton, true);
            errorLabel.SetIsVisible(false);
        }

        /// <summary>
        /// Injects the ViewModel, sets it as dataSource, and wires data bindings for error label and login button.
        /// Called by ConsultationRoomEntryPoint before Presenter.Bind().
        /// </summary>
        public void SetViewModel(LoginViewModel vm)
        {
            RootElement.dataSource = vm;
            errorLabel.SetBinding("text", new DataBinding
            {
                dataSourcePath = new PropertyPath(nameof(LoginViewModel.ErrorMessage)),
                bindingMode    = BindingMode.ToTarget
            });
            LoginButton.SetBinding("enabledSelf", new DataBinding
            {
                dataSourcePath = new PropertyPath(nameof(LoginViewModel.IsNotLoading)),
                bindingMode    = BindingMode.ToTarget
            });
            vm.propertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(LoginViewModel.IsErrorVisible))
                    errorLabel.SetIsVisible(vm.IsErrorVisible);
            };
            errorLabel.SetIsVisible(false);
        }

        /// <summary>
        /// Updates the placeholder text in the username and password text fields.
        /// </summary>
        private void UpdatePlaceholders()
        {
            usernameTextField.value = usernamePlaceholder.GetLocalizedString();

            passwordTextField.value = passwordPlaceholder.GetLocalizedString();
            passwordTextField.isPasswordField = false;
        }

        private void OnLocaleChanged(Locale newLocale)
        {
            UpdatePlaceholders();
        }

        private void TogglePasswordVisibility() =>
            passwordTextField.TogglePasswordVisibility(togglePasswordVisibilityButton);

        // Methods to handle focus events.
        private void OnUsernameFocusIn(FocusInEvent evt) =>
            ClearUsernamePlaceholder(usernameTextField, usernamePlaceholder.GetLocalizedString());

        private void OnUsernameFocusOut(FocusOutEvent evt) =>
            RestoreUsernamePlaceholder(usernameTextField, usernamePlaceholder.GetLocalizedString());

        private void OnPasswordFocusIn(FocusInEvent evt)
        {
            if (passwordTextField.value == passwordPlaceholder.GetLocalizedString())
            {
                passwordTextField.value = string.Empty;
                passwordTextField.isPasswordField = true;
            }
        }

        private void OnPasswordFocusOut(FocusOutEvent evt)
        {
            if (string.IsNullOrEmpty(passwordTextField.value))
            {
                passwordTextField.value = passwordPlaceholder.GetLocalizedString();
                passwordTextField.isPasswordField = false;
            }
        }

        // Clears username-placeholder.
        private void ClearUsernamePlaceholder(TextField textField, string placeholder)
        {
            ClearPlaceholder(textField, placeholder);
        }

        // Restores username-placeholder.
        private void RestoreUsernamePlaceholder(TextField textField, string placeholder)
        {
            RestorePlaceholder(textField, placeholder);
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
                textField.textEdition.placeholder = string.Empty;
            }
        }

        private bool IsTextFieldEmptyOrPlaceholder(TextField textField, string placeholder)
        {
            return string.Equals(textField.value, placeholder, StringComparison.OrdinalIgnoreCase) ||
                   string.IsNullOrEmpty(textField.value);
        }

        // Clear all placeholders when switching to other screen.
        public void ClearAll()
        {
            UpdatePlaceholders();
            passwordTextField.SetPasswordVisibility(togglePasswordVisibilityButton, true);
            errorLabel.text = string.Empty;
            errorLabel.SetIsVisible(false);
        }

        private void OnSubmit(NavigationSubmitEvent evt)
        {
            HandleSubmit(evt.currentTarget);
            evt.StopPropagation();
            evt.StopImmediatePropagation();
        }

        private void InputFieldOnEnterPressed(KeyDownEvent evt)
        {
            if (evt.keyCode is KeyCode.Return or KeyCode.KeypadEnter)
            {
                HandleSubmit(evt.currentTarget);
                evt.StopPropagation();
                evt.StopImmediatePropagation();
            }
        }

        private void HandleSubmit(object target)
        {
            if (ReferenceEquals(target, usernameTextField))
            {
                passwordTextField.Focus();
            }
            else if (ReferenceEquals(target, passwordTextField))
            {
                SubmitRequested?.Invoke();
            }
        }
    }
}
