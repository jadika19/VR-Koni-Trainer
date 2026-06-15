using System;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.UI.Auth;
using VR_Koni.UI.Base;
using VR_Koni.UI.Components.Spinner;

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

        /// <summary>Fired when Enter is pressed on the last field or the login button is clicked.</summary>
        public event Action OnSubmitRequested;

        private Button togglePasswordVisibilityButton;
        private TextField usernameTextField, passwordTextField;
        private FormNavigationManipulator formNav;
        private Label errorLabel;
        private Spinner loadingSpinner;
        private LoginState state;
        
        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            LoginButton  = rootElement.Q<Button>("LoginButton");
            usernameTextField = rootElement.Q<TextField>("UsernameTextField");
            passwordTextField = rootElement.Q<TextField>("PasswordTextField");
            errorLabel = rootElement.Q<Label>("ErrorLabel");
            togglePasswordVisibilityButton = rootElement.Q<Button>("TogglePasswordVisibilityButton");
            RegisterLink = rootElement.Q<Label>("LinkToRegisterScreenLabel");
            loadingSpinner = rootElement.Q<Spinner>("LoadingSpinner");

            ResetViewSelections();
        }

        // While loading the spinner replaces the login button: button hidden, spinner shown.
        private void ApplyLoadingVisuals(bool loading)
        {
            loadingSpinner?.SetIsVisible(loading);
            LoginButton?.SetIsVisible(!loading);
        }
     

        public void SubscribeToEvents()
        {
            togglePasswordVisibilityButton.clicked += TogglePasswordVisibility;
            formNav = new FormNavigationManipulator(() => OnSubmitRequested?.Invoke(), usernameTextField, passwordTextField);
            RootElement.AddManipulator(formNav);

            // NOTE: LoginButton.clicked and RegisterLink click are wired by Presenter
        }

        public void UnsubscribeFromEvents()
        {
            togglePasswordVisibilityButton.clicked -= TogglePasswordVisibility;
            if (formNav != null) { RootElement.RemoveManipulator(formNav); formNav = null; }
            if (state != null)
            {
                state.propertyChanged -= OnViewModelChanged;
                state = null;
            }

        }

        public void ResetViewSelections()
        {
            passwordTextField.SetPasswordVisibility(togglePasswordVisibilityButton, false);
            errorLabel.SetIsVisible(false);
            ApplyLoadingVisuals(false);
        }

        

        /// <summary>
        /// Injects the ViewModel, sets it as dataSource, and wires data bindings for error label and login button.
        /// Called by ConsultationRoomEntryPoint before Presenter.Bind().
        /// </summary>
        public void SetViewModel(LoginState vm)
        {
            if (state != null)
                state.propertyChanged -= OnViewModelChanged;

            state = vm;
            RootElement.dataSource = vm;
            errorLabel.SetBinding("text", new DataBinding
            {
                dataSourcePath = new PropertyPath(nameof(LoginState.ErrorMessage)),
                bindingMode    = BindingMode.ToTarget
            });
            LoginButton.SetBinding("enabledSelf", new DataBinding
            {
                dataSourcePath = new PropertyPath(nameof(LoginState.IsNotLoading)),
                bindingMode    = BindingMode.ToTarget
            });
            vm.propertyChanged += OnViewModelChanged;
            errorLabel.SetIsVisible(false);
        }

        private void OnViewModelChanged(object sender, BindablePropertyChangedEventArgs e)
        {
            if (state == null) return;

            errorLabel.SetIsVisible(state.IsErrorVisible);
            ApplyLoadingVisuals(state.IsLoading);
        }

        private void TogglePasswordVisibility() =>
            passwordTextField.TogglePasswordVisibility(togglePasswordVisibilityButton);
        
        public void ClearAll()
        {
            usernameTextField.value = string.Empty;
            passwordTextField.value = string.Empty;
            passwordTextField.SetPasswordVisibility(togglePasswordVisibilityButton, false);
            errorLabel.text = string.Empty;
            errorLabel.SetIsVisible(false);
        }

    }
}
