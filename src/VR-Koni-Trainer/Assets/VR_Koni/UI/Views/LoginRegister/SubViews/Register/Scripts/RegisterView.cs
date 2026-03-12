using System;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.Features.Authentication;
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
        public event Action OnSubmitRequested;
        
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
                passwordTextField.Focus();
            else if (ReferenceEquals(target, passwordTextField))
                passwordRepeatTextField.Focus();
            else if (ReferenceEquals(target, passwordRepeatTextField))
                OnSubmitRequested?.Invoke();
        }

        public void ResetViewSelections()
        {
            passwordTextField.SetPasswordVisibility(togglePasswordVisibilityButton, true);
            passwordRepeatTextField.SetPasswordVisibility(togglePasswordRepeatVisibilityButton, true);
            usernameTextField.Focus();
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
            vm.propertyChanged += (_, _) => errorLabel.SetIsVisible(vm.IsErrorVisible);
            errorLabel.SetIsVisible(false);
        }
        // Clear all placeholders when switching to other screen.
        public void ClearAll()
        {
            passwordTextField.SetPasswordVisibility(togglePasswordVisibilityButton, true);
            passwordRepeatTextField.SetPasswordVisibility(togglePasswordRepeatVisibilityButton, true);
            dsgvoToggle.value = false;
            errorLabel.text = string.Empty;
            errorLabel.SetIsVisible(false);
            dsgvoToggle.RemoveFromClassList("dsgvo-toggle-error-state");
        }
    }
}
