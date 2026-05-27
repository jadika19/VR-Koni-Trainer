using System;
using Unity.Properties;
using UnityEngine.UIElements;
using VR_Koni.UI.Auth;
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

        /// <summary>Fired when Enter is pressed on the last field or the login button is clicked.</summary>
        public event Action OnSubmitRequested;

        private Button togglePasswordVisibilityButton;
        private TextField usernameTextField, passwordTextField;
        private FormNavigationManipulator formNav;
        private Label errorLabel;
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

            ResetViewSelections();
        }
        private void OnUsernamePointerDown(PointerDownEvent evt)
        {
            if (usernameTextField.focusController?.focusedElement == usernameTextField)
            {
                usernameTextField.Blur();
                usernameTextField.schedule.Execute(() => usernameTextField.Focus());
            }
        }


        public void SubscribeToEvents()
        {
            togglePasswordVisibilityButton.clicked += TogglePasswordVisibility;
            formNav = new FormNavigationManipulator(() => OnSubmitRequested?.Invoke(), usernameTextField, passwordTextField);
            RootElement.AddManipulator(formNav);
            usernameTextField.RegisterCallback<PointerDownEvent>(OnUsernamePointerDown);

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
            usernameTextField.UnregisterCallback<PointerDownEvent>(OnUsernamePointerDown);

        }

        public void ResetViewSelections()
        {
            passwordTextField.SetPasswordVisibility(togglePasswordVisibilityButton, false);
            errorLabel.SetIsVisible(false);
        }

        public void FocusUsernameField()
        {
            usernameTextField?.schedule.Execute(() => usernameTextField.Focus());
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
            if (state != null)
                errorLabel.SetIsVisible(state.IsErrorVisible);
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
