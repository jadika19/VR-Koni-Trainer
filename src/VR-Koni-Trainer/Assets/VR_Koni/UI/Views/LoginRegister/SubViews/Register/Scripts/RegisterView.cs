using System;
using Unity.Properties;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using VR_Koni.Features.Authentication;
using VR_Koni.GUI;
using VR_Koni.UI.Base;

namespace VR_Koni.UI.Views.LoginRegister.SubViews.Register.Scripts
{
    public class RegisterView : IUIView
    {
        // Public for Presenter
        public Button RegisterButton        { get; private set; }
        public Label  ShowPrivacyPolicyLink { get; private set; }
        public Label  LinkToLoginLabel      { get; private set; }
        public string Username              => usernameTextField.value.Trim();
        public string Password              => passwordTextField.value;
        public string PasswordRepeat        => passwordRepeatTextField.value;
        public bool   DsgvoAccepted         => dsgvoToggle.value;

        /// <summary>Fired when user presses Enter on the password repeat field.</summary>
        public event Action SubmitRequested;

        private readonly LocalizedString passwordPlaceholder = new()
        {
            TableReference      = ProjectConstants.StringTableAuth,
            TableEntryReference = "PasswordPlaceholder"
        };

        private readonly LocalizedString passwordRepeatPlaceholder = new()
        {
            TableReference      = ProjectConstants.StringTableAuth,
            TableEntryReference = "PasswordRepeatPlaceholder"
        };

        private readonly LocalizedString usernamePlaceholder = new()
        {
            TableReference      = ProjectConstants.StringTableAuth,
            TableEntryReference = "UsernamePlaceholder"
        };

        private Toggle dsgvoToggle;
        private Label errorLabel;

        private Button togglePasswordVisibilityButton, togglePasswordRepeatVisibilityButton;

        private TextField usernameTextField, passwordTextField, passwordRepeatTextField;
        public VisualElement RootElement { get; private set; }

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            RegisterButton       = rootElement.Q<Button>("RegisterButton");
            usernameTextField    = rootElement.Q<TextField>("UsernameTextField");
            passwordTextField    = rootElement.Q<TextField>("PasswordTextField");
            passwordRepeatTextField = rootElement.Q<TextField>("PasswordRepeatTextField");
            dsgvoToggle          = rootElement.Q<Toggle>("DSGVOToggle");
            errorLabel           = rootElement.Q<Label>("ErrorLabel");
            togglePasswordVisibilityButton       = rootElement.Q<Button>("TogglePasswordVisibilityButton");
            togglePasswordRepeatVisibilityButton = rootElement.Q<Button>("TogglePasswordRepeatVisibilityButton");
            ShowPrivacyPolicyLink = rootElement.Q<Label>("ShowPrivacyPolicyLabel");
            LinkToLoginLabel      = rootElement.Q<Label>("LinkToLoginScreenLabel");
            ResetViewSelections();
        }

        public void SubscribeToEvents()
        {
            togglePasswordVisibilityButton.clicked       += TogglePasswordVisibility;
            togglePasswordRepeatVisibilityButton.clicked += TogglePasswordRepeatVisibility;
            dsgvoToggle.RegisterValueChangedCallback(UpdateBorderColor);

            // Register focus events for placeholders
            usernameTextField.RegisterCallback<FocusInEvent>(OnUsernameFocusIn);
            usernameTextField.RegisterCallback<FocusOutEvent>(OnUsernameFocusOut);
            passwordTextField.RegisterCallback<FocusInEvent>(OnPasswordFocusIn);
            passwordTextField.RegisterCallback<FocusOutEvent>(OnPasswordFocusOut);
            passwordRepeatTextField.RegisterCallback<FocusInEvent>(OnPasswordRepeatFocusIn);
            passwordRepeatTextField.RegisterCallback<FocusOutEvent>(OnPasswordRepeatFocusOut);

            // Subscribe to locale change
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

            // Enter-Key Handling
            usernameTextField.RegisterCallback<KeyDownEvent>(InputFieldOnEnterPressed, TrickleDown.TrickleDown);
            usernameTextField.RegisterCallback<NavigationSubmitEvent>(OnSubmit);
            passwordTextField.RegisterCallback<KeyDownEvent>(InputFieldOnEnterPressed, TrickleDown.TrickleDown);
            passwordTextField.RegisterCallback<NavigationSubmitEvent>(OnSubmit);
            passwordRepeatTextField.RegisterCallback<KeyDownEvent>(InputFieldOnEnterPressed, TrickleDown.TrickleDown);
            passwordRepeatTextField.RegisterCallback<NavigationSubmitEvent>(OnSubmit);

            // NOTE: RegisterButton.clicked, ShowPrivacyPolicyLink and LinkToLoginLabel are wired by Presenter
        }

        public void UnsubscribeFromEvents()
        {
            togglePasswordVisibilityButton.clicked       -= TogglePasswordVisibility;
            togglePasswordRepeatVisibilityButton.clicked -= TogglePasswordRepeatVisibility;
            dsgvoToggle.UnregisterValueChangedCallback(UpdateBorderColor);

            // Unregister focus events for placeholders
            usernameTextField.UnregisterCallback<FocusInEvent>(OnUsernameFocusIn);
            usernameTextField.UnregisterCallback<FocusOutEvent>(OnUsernameFocusOut);
            passwordTextField.UnregisterCallback<FocusInEvent>(OnPasswordFocusIn);
            passwordTextField.UnregisterCallback<FocusOutEvent>(OnPasswordFocusOut);
            passwordRepeatTextField.UnregisterCallback<FocusInEvent>(OnPasswordRepeatFocusIn);
            passwordRepeatTextField.UnregisterCallback<FocusOutEvent>(OnPasswordRepeatFocusOut);

            // Unsubscribe from locale change
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

            usernameTextField.UnregisterCallback<KeyDownEvent>(InputFieldOnEnterPressed, TrickleDown.TrickleDown);
            usernameTextField.UnregisterCallback<NavigationSubmitEvent>(OnSubmit);
            passwordTextField.UnregisterCallback<KeyDownEvent>(InputFieldOnEnterPressed, TrickleDown.TrickleDown);
            passwordTextField.UnregisterCallback<NavigationSubmitEvent>(OnSubmit);
            passwordRepeatTextField.UnregisterCallback<KeyDownEvent>(InputFieldOnEnterPressed, TrickleDown.TrickleDown);
            passwordRepeatTextField.UnregisterCallback<NavigationSubmitEvent>(OnSubmit);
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
                passwordRepeatTextField.Focus();
            }
            else if (ReferenceEquals(target, passwordRepeatTextField))
            {
                SubmitRequested?.Invoke();
            }
        }

        public void ResetViewSelections()
        {
            UpdatePlaceholders();
            passwordTextField.SetPasswordVisibility(togglePasswordVisibilityButton, true);
            passwordRepeatTextField.SetPasswordVisibility(togglePasswordRepeatVisibilityButton, true);
            usernameTextField.Focus();
        }

        /// <summary>
        /// Updates the placeholder text in the username and password text fields.
        /// </summary>
        private void UpdatePlaceholders()
        {
            usernameTextField.value = usernamePlaceholder.GetLocalizedString();

            passwordTextField.value = passwordPlaceholder.GetLocalizedString();
            passwordTextField.isPasswordField = false;

            passwordRepeatTextField.value = passwordRepeatPlaceholder.GetLocalizedString();
            passwordRepeatTextField.isPasswordField = false;
        }

        private void OnLocaleChanged(Locale newLocale)
        {
            UpdatePlaceholders();
        }

        private void TogglePasswordVisibility()
        {
            passwordTextField.TogglePasswordVisibility(togglePasswordVisibilityButton);
        }

        private void TogglePasswordRepeatVisibility()
        {
            passwordRepeatTextField.TogglePasswordVisibility(togglePasswordRepeatVisibilityButton);
        }

        private void UpdateBorderColor(ChangeEvent<bool> evt)
        {
            // Clear error state when user interacts with the toggle
            dsgvoToggle.RemoveFromClassList("dsgvo-toggle-error-state");
        }

        /// <summary>Called by Presenter to show or clear DSGVO toggle error state.</summary>
        public void SetDsgvoToggleError(bool hasError)
        {
            if (hasError) dsgvoToggle.AddToClassList("dsgvo-toggle-error-state");
            else          dsgvoToggle.RemoveFromClassList("dsgvo-toggle-error-state");
        }

        /// <summary>
        /// Injects the ViewModel, sets it as dataSource, and wires data bindings for error label and register button.
        /// Called by ConsultationRoomEntryPoint before Presenter.Bind().
        /// </summary>
        public void SetViewModel(RegisterViewModel vm)
        {
            RootElement.dataSource = vm;
            errorLabel.SetBinding("text", new DataBinding
            {
                dataSourcePath = new PropertyPath(nameof(RegisterViewModel.ErrorMessage)),
                bindingMode    = BindingMode.ToTarget
            });
            RegisterButton.SetBinding("enabledSelf", new DataBinding
            {
                dataSourcePath = new PropertyPath(nameof(RegisterViewModel.IsNotLoading)),
                bindingMode    = BindingMode.ToTarget
            });
            vm.propertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(RegisterViewModel.IsErrorVisible))
                    errorLabel.SetIsVisible(vm.IsErrorVisible);
            };
            errorLabel.SetIsVisible(false);
        }

        // Methods to handle focus events
        private void OnUsernameFocusIn(FocusInEvent evt)
        {
            ClearUsernamePlaceholder(usernameTextField, usernamePlaceholder.GetLocalizedString());
        }

        private void OnUsernameFocusOut(FocusOutEvent evt)
        {
            RestoreUsernamePlaceholder(usernameTextField, usernamePlaceholder.GetLocalizedString());
        }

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

        private void OnPasswordRepeatFocusIn(FocusInEvent evt)
        {
            if (passwordRepeatTextField.value == passwordRepeatPlaceholder.GetLocalizedString())
            {
                passwordRepeatTextField.value = string.Empty;
                passwordRepeatTextField.isPasswordField = true;
            }
        }

        private void OnPasswordRepeatFocusOut(FocusOutEvent evt)
        {
            if (string.IsNullOrEmpty(passwordRepeatTextField.value))
            {
                passwordRepeatTextField.value = passwordRepeatPlaceholder.GetLocalizedString();
                passwordRepeatTextField.isPasswordField = false;
            }
        }

        // Clears the username-placeholder.
        private void ClearUsernamePlaceholder(TextField textField, string placeholder)
        {
            ClearPlaceholder(textField, placeholder);
        }

        // Restores the username-placeholder.
        private void RestoreUsernamePlaceholder(TextField textField, string placeholder)
        {
            RestorePlaceholder(textField, placeholder);
        }

        // Restores the placeholder if there is no input.
        private void RestorePlaceholder(TextField textField, string placeholder)
        {
            if (string.IsNullOrEmpty(textField.value))
                textField.value = placeholder;
        }

        // Clears the placeholder to take input.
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
            passwordRepeatTextField.SetPasswordVisibility(togglePasswordRepeatVisibilityButton, true);
            dsgvoToggle.value = false;
            errorLabel.text = string.Empty;
            errorLabel.SetIsVisible(false);
            dsgvoToggle.RemoveFromClassList("dsgvo-toggle-error-state");
        }
    }
}
