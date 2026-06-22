using System;
using Unity.Properties;
using UnityEngine.UIElements;
using VR_Koni.UI.Auth;
using VR_Koni.UI.Base;
using VR_Koni.UI.Components.Spinner;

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
        /// <summary>Fired when Enter is pressed on the last field or the register button is clicked.</summary>
        public event Action OnSubmitRequested;

        private FormNavigationManipulator formNav;
        private Toggle dsgvoToggle;
        private Label errorLabel;
        private Spinner loadingSpinner;

        private Button togglePasswordVisibilityButton, togglePasswordRepeatVisibilityButton;

        private TextField usernameTextField, passwordTextField, passwordRepeatTextField;
        private RegisterState state;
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
            loadingSpinner = rootElement.Q<Spinner>("LoadingSpinner");
            ResetViewSelections();
        }
       
        

        public void SubscribeToEvents()
        {
            togglePasswordVisibilityButton.clicked       += TogglePasswordVisibility;
            togglePasswordRepeatVisibilityButton.clicked += TogglePasswordRepeatVisibility;
            dsgvoToggle.RegisterValueChangedCallback(UpdateBorderColor);
            formNav = new FormNavigationManipulator(() => OnSubmitRequested?.Invoke(), usernameTextField, passwordTextField, passwordRepeatTextField);
            RootElement.AddManipulator(formNav);

            // NOTE: RegisterButton.clicked, ShowPrivacyPolicyLink and LinkToLoginLabel are wired by Presenter
        }

        public void UnsubscribeFromEvents()
        {
            togglePasswordVisibilityButton.clicked       -= TogglePasswordVisibility;
            togglePasswordRepeatVisibilityButton.clicked -= TogglePasswordRepeatVisibility;
            dsgvoToggle.UnregisterValueChangedCallback(UpdateBorderColor);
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
            passwordRepeatTextField.SetPasswordVisibility(togglePasswordRepeatVisibilityButton, false);
            ApplyLoadingVisuals(false);
        }
        
        // While loading the spinner replaces the register button: button hidden, spinner shown.
        private void ApplyLoadingVisuals(bool loading)
        {
            loadingSpinner?.SetIsVisible(loading);
            RegisterButton?.SetIsVisible(!loading);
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
        public void SetViewModel(RegisterState vm)
        {
            if (state != null)
                state.propertyChanged -= OnViewModelChanged;

            state = vm;
            RootElement.dataSource = vm;
            errorLabel.SetBinding("text", new DataBinding
            {
                dataSourcePath = new PropertyPath(nameof(RegisterState.ErrorMessage)),
                bindingMode    = BindingMode.ToTarget
            });
            RegisterButton.SetBinding("enabledSelf", new DataBinding
            {
                dataSourcePath = new PropertyPath(nameof(RegisterState.IsNotLoading)),
                bindingMode    = BindingMode.ToTarget
            });
            vm.propertyChanged += OnViewModelChanged;
            errorLabel.SetIsVisible(false);
        }

        private void OnViewModelChanged(object sender, BindablePropertyChangedEventArgs e)
        {
            if (state == null)
                return;
            
            errorLabel.SetIsVisible(state.IsErrorVisible);
            ApplyLoadingVisuals(state.IsLoading);
        }
        // Clear all placeholders when switching to other screen.
        public void ClearAll()
        {
            passwordTextField.SetPasswordVisibility(togglePasswordVisibilityButton, false);
            passwordRepeatTextField.SetPasswordVisibility(togglePasswordRepeatVisibilityButton, false);
            dsgvoToggle.value = false;
            errorLabel.text = string.Empty;
            errorLabel.SetIsVisible(false);
            dsgvoToggle.RemoveFromClassList("dsgvo-toggle-error-state");
        }
    }
}
