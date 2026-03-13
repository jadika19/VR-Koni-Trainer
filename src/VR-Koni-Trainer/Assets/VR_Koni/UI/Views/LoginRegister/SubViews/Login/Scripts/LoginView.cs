using System;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.Features.Authentication;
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
        public event Action OnSubmitRequested;

        private Button togglePasswordVisibilityButton;
        private TextField usernameTextField, passwordTextField;
        private Label errorLabel;
        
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
            
            // NOTE: LoginButton.clicked and RegisterLink click are wired by Presenter
        }

        public void UnsubscribeFromEvents()
        {
            togglePasswordVisibilityButton.clicked -= TogglePasswordVisibility;
        }

        public void ResetViewSelections()
        {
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
            vm.propertyChanged += (_, _) => errorLabel.SetIsVisible(vm.IsErrorVisible);
            errorLabel.SetIsVisible(false);
        }

        private void TogglePasswordVisibility() =>
            passwordTextField.TogglePasswordVisibility(togglePasswordVisibilityButton);
        
        public void ClearAll()
        {
            usernameTextField.value = string.Empty;
            passwordTextField.value = string.Empty;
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
                passwordTextField.Focus();
            else if (ReferenceEquals(target, passwordTextField))
                OnSubmitRequested?.Invoke();
        }
    }
}
