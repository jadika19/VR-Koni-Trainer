using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using VR_Koni.GUI;
using VR_Koni.UI.Views.LoginRegister.Scripts;
using VR_Koni.Domain;
using VR_Koni.UI.Base;
using VR_Koni.UserData;

namespace VR_Koni.UI.Views.LoginRegister.SubViews.Register.Scripts
{
    public class RegisterView : IUIView
    {
        private readonly LocalizedString dsgvoNotAcceptedError = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "RegisterErrorDSGVONotAccepted"
        };

        private readonly LocalizedString emptyFieldsError = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "EmptyFieldsError"
        };

        private readonly LocalizedString passwordNotMatchingError = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "RegisterErrorPasswordNotMatching"
        };

        private readonly LocalizedString passwordPlaceholder = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "PasswordPlaceholder"
        };

        private readonly LocalizedString passwordRepeatPlaceholder = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "PasswordRepeatPlaceholder"
        };

        private readonly LocalizedString userAlreadyExistsError = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "RegisterErrorUserAlreadyExists"
        };

        private readonly LocalizedString usernamePlaceholder = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "UsernamePlaceholder"
        };

        private Toggle dsgvoToggle;
        private Label errorLabel;
        private Label linkToLoginScreenLabel;

        private Button registerButton, togglePasswordVisibilityButton, togglePasswordRepeatVisibilityButton;

        private Label showPrivacyPolicyLabel;
        private TextField usernameTextField, passwordTextField, passwordRepeatTextField;
        public VisualElement RootElement { get; private set; }

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            registerButton = rootElement.Q<Button>("RegisterButton");
            usernameTextField = rootElement.Q<TextField>("UsernameTextField");
            passwordTextField = rootElement.Q<TextField>("PasswordTextField");
            passwordRepeatTextField = rootElement.Q<TextField>("PasswordRepeatTextField");
            dsgvoToggle = rootElement.Q<Toggle>("DSGVOToggle");
            errorLabel = rootElement.Q<Label>("ErrorLabel");
            togglePasswordVisibilityButton = rootElement.Q<Button>("TogglePasswordVisibilityButton");
            togglePasswordRepeatVisibilityButton = rootElement.Q<Button>("TogglePasswordRepeatVisibilityButton");
            showPrivacyPolicyLabel = rootElement.Q<Label>("ShowPrivacyPolicyLabel");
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
            showPrivacyPolicyLabel.RegisterCallback<ClickEvent>(ShowPrivacyPolicyScreen);
            linkToLoginScreenLabel.RegisterCallback<ClickEvent>(ShowLoginScreen);

            // Subscribe to locale change
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            
            // Enter-Key Handling
            usernameTextField.RegisterCallback<KeyDownEvent>(InputFieldOnEnterPressed, TrickleDown.TrickleDown);
            usernameTextField.RegisterCallback<NavigationSubmitEvent>(OnSubmit);

            passwordTextField.RegisterCallback<KeyDownEvent>(InputFieldOnEnterPressed, TrickleDown.TrickleDown);
            passwordTextField.RegisterCallback<NavigationSubmitEvent>(OnSubmit);

            passwordRepeatTextField.RegisterCallback<KeyDownEvent>(InputFieldOnEnterPressed, TrickleDown.TrickleDown);
            passwordRepeatTextField.RegisterCallback<NavigationSubmitEvent>(OnSubmit);

        }

        public void UnsubscribeFromEvents()
        {
            registerButton.clicked -= Register;
            togglePasswordVisibilityButton.clicked -= TogglePasswordVisibility;
            togglePasswordRepeatVisibilityButton.clicked -= TogglePasswordRepeatVisibility;
            dsgvoToggle.UnregisterValueChangedCallback(UpdateBorderColor);

            //Unregister focus events for placeholders
            usernameTextField.UnregisterCallback<FocusInEvent>(OnUsernameFocusIn);
            usernameTextField.UnregisterCallback<FocusOutEvent>(OnUsernameFocusOut);
            passwordTextField.UnregisterCallback<FocusInEvent>(OnPasswordFocusIn);
            passwordTextField.UnregisterCallback<FocusOutEvent>(OnPasswordFocusOut);
            passwordRepeatTextField.UnregisterCallback<FocusInEvent>(OnPasswordRepeatFocusIn);
            passwordRepeatTextField.UnregisterCallback<FocusOutEvent>(OnPasswordRepeatFocusOut);

            //Unregister Click event for label
            showPrivacyPolicyLabel.UnregisterCallback<ClickEvent>(ShowPrivacyPolicyScreen);
            linkToLoginScreenLabel.UnregisterCallback<ClickEvent>(ShowLoginScreen);

            // Subscribe to locale change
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
                Register();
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
        ///     Updates the placeholder text in the username and password text fields.
        ///     Retrieves the localized placeholder values for the username, password and passwordRepeat fields
        ///     and sets them as the text field values to reflect the current language settings.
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
            // Update placeholders when the locale changes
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
            dsgvoToggle.RemoveFromClassList("dsgvo-toggle-error-state");
            if (!evt.newValue)
                dsgvoToggle.AddToClassList("dsgvo-toggle-error-state");
        }

        private void Register()
        {
            //Unset border color for the dsgvo toggle
            dsgvoToggle.RemoveFromClassList("dsgvo-toggle-error-state");
            dsgvoToggle.UnregisterValueChangedCallback(UpdateBorderColor);
            if (dsgvoToggle.value == false)
            {
                dsgvoToggle.RegisterValueChangedCallback(UpdateBorderColor);

                dsgvoToggle.AddToClassList("dsgvo-toggle-error-state");
                errorLabel.text = dsgvoNotAcceptedError.GetLocalizedString();
                errorLabel.SetIsVisible(true);
                return;
            }

            if (string.Equals(passwordTextField.value, passwordPlaceholder.GetLocalizedString()) ||
                string.Equals(usernameTextField.value, usernamePlaceholder.GetLocalizedString()))
            {
                errorLabel.text = emptyFieldsError.GetLocalizedString();
                errorLabel.SetIsVisible(true);
                return;
            }

            if (!passwordTextField.value.Equals(passwordRepeatTextField.value, StringComparison.CurrentCulture))
            {
                errorLabel.text = passwordNotMatchingError.GetLocalizedString();
                errorLabel.SetIsVisible(true);
                return;
            }

            if (!DataManager.Instance.CreateUser(usernameTextField.value, passwordTextField.value))
            {
                errorLabel.text = userAlreadyExistsError.GetLocalizedString();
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

        // Clears the password-placeholder and toggles its visibility.
        private void ClearPasswordPlaceholder(TextField textField, string placeholder)
        {
            ClearPlaceholder(textField, placeholder);
            if (IsTextFieldEmptyOrPlaceholder(textField, placeholder))
                TogglePasswordVisibility();
        }

        // Clears the password-repeat-placeholder and toggles its visibility.
        private void ClearPasswordRepeatPlaceholder(TextField textField, string placeholder)
        {
            ClearPlaceholder(textField, placeholder);
            if (IsTextFieldEmptyOrPlaceholder(textField, placeholder))
                TogglePasswordRepeatVisibility();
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
            if (IsTextFieldEmptyOrPlaceholder(textField, placeholder))
                TogglePasswordVisibility();
        }

        // Restores the password-repeat-placeholder and toggles its visibility.
        private void RestorePasswordRepeatPlaceholder(TextField textField, string placeholder)
        {
            RestorePlaceholder(textField, placeholder);
            if (IsTextFieldEmptyOrPlaceholder(textField, placeholder))
                TogglePasswordRepeatVisibility();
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

        /// Handles the event to display the Privacy Policy.
        private void ShowPrivacyPolicyScreen(ClickEvent evt)
        {
            LoginRegisterScreenManager.PrivacyPolicyIsOpen?.Invoke(true);
        }

        /// Handles the event to display the Login screen.
        private void ShowLoginScreen(ClickEvent evt)
        {
            LoginRegisterScreenManager.LoginScreenSelected?.Invoke(true);
        }

        /// <summary>
        ///     Checks if the text field is either empty or contains the specified placeholder text.
        /// </summary>
        /// <param name="textField">The text field to check.</param>
        /// <param name="placeholder">The placeholder text to compare against.</param>
        /// <returns>Returns true if the text field is empty or contains the placeholder text; otherwise, false.</returns>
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
            dsgvoToggle.UnregisterValueChangedCallback(UpdateBorderColor);
        }
    }
}
