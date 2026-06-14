using UnityEngine.UIElements;
using UnityEngine.Accessibility;
using VR_Koni.UI.Views.LoginRegister.SubViews.Dsgvo.Scripts;
using VR_Koni.UI.Views.LoginRegister.SubViews.Login.Scripts;
using VR_Koni.UI.Views.LoginRegister.SubViews.Register.Scripts;
using VR_Koni.UI.Base;
using VR_Koni.UI.Accessibility;
using VContainer;

namespace VR_Koni.UI.Views.LoginRegister.Scripts
{
    public class LoginRegisterScreenManager : UIManager
    {
        private readonly LoginView loginView = new();
        private readonly RegisterView registerView = new();
        private readonly DsgvoView dsgvoView = new();
        private Button quitButton;
        private ApplicationManager applicationManager;
        private ScreenReaderHierarchyController accessibility;

        // Public sub-view accessors for ConsultationRoomEntryPoint
        public LoginView    LoginView    => loginView;
        public RegisterView RegisterView => registerView;
        public DsgvoView    DsgvoView    => dsgvoView;

        [Inject]
        public void Construct(ApplicationManager applicationManager)
        {
            this.applicationManager = applicationManager;
        }

        public override void SetupVisualElements(VisualElement rootElement)
        {
            accessibility?.Dispose();

            loginView.SetupVisualElements(rootElement.Q("LoginView"));
            registerView.SetupVisualElements(rootElement.Q("RegisterView"));
            dsgvoView.SetupVisualElements(rootElement.Q("DsgvoView"));
            dsgvoView.RootElement.SetIsVisible(false);
            quitButton = rootElement.Q<Button>("QuitButton");
            quitButton.focusable = false;

            VisualElement mainPanelHeader = rootElement.Q<VisualElement>("MainPanelHeader");
            if (mainPanelHeader != null)
                mainPanelHeader.pickingMode = PickingMode.Ignore;

            accessibility = new ScreenReaderHierarchyController();
            RegisterAccessibilityNodes();

            SwitchToLoginView();
        }

        public override void SubscribeToEvents()
        {
            quitButton.clicked += QuitButtonClicked;
            loginView.SubscribeToEvents();
            registerView.SubscribeToEvents();
            dsgvoView.SubscribeToEvents();
        }

        public override void UnsubscribeFromEvents()
        {
            quitButton.clicked -= QuitButtonClicked;
            loginView.UnsubscribeFromEvents();
            registerView.UnsubscribeFromEvents();
            dsgvoView.UnsubscribeFromEvents();
            accessibility?.Dispose();
            accessibility = null;
        }

        public override void ResetViewSelections()
        {
            loginView.ResetViewSelections();
            registerView.ResetViewSelections();
        }

        public void SwitchToLoginView()
        {
            loginView.ClearAll();
            registerView.RootElement.SetIsVisible(false);
            loginView.RootElement.SetIsVisible(true);
            accessibility?.Refresh();
        }

        public void SwitchToRegisterView()
        {
            registerView.ClearAll();
            registerView.RootElement.SetIsVisible(true);
            loginView.RootElement.SetIsVisible(false);
            accessibility?.Refresh();
        }

        public void ShowPrivacyPolicy(bool show)
        {
            registerView.RootElement.SetIsVisible(!show);
            dsgvoView.RootElement.SetIsVisible(show);
            accessibility?.Refresh();
        }

        private void RegisterAccessibilityNodes()
        {
            if (accessibility == null)
                return;

            accessibility.RegisterElement(
                quitButton,
                AccessibilityRole.Button,
                onInvoked: () => ScreenReaderHierarchyController.InvokeAsSubmit(quitButton),
                labelProvider: () => "Quit");

            RegisterLoginNodes();
            RegisterRegisterNodes();
            RegisterDsgvoNodes();
            accessibility.Refresh();
        }

        private void RegisterLoginNodes()
        {
            VisualElement loginRoot = loginView.RootElement;
            if (loginRoot == null)
                return;

            TextField username = loginRoot.Q<TextField>("UsernameTextField");
            TextField password = loginRoot.Q<TextField>("PasswordTextField");
            Button loginButton = loginRoot.Q<Button>("LoginButton");
            Button togglePasswordVisibilityButton = loginRoot.Q<Button>("TogglePasswordVisibilityButton");
            Label goToRegisterLabel = loginRoot.Q<Label>("LinkToRegisterScreenLabel");

            accessibility.RegisterElement(username, AccessibilityRole.TextField);
            accessibility.RegisterElement(password, AccessibilityRole.TextField);
            accessibility.RegisterElement(
                loginButton,
                AccessibilityRole.Button,
                onInvoked: () => ScreenReaderHierarchyController.InvokeAsSubmit(loginButton));
            accessibility.RegisterElement(
                togglePasswordVisibilityButton,
                AccessibilityRole.Button,
                onInvoked: () => ScreenReaderHierarchyController.InvokeAsSubmit(togglePasswordVisibilityButton),
                labelProvider: () => "Toggle password visibility");
            accessibility.RegisterElement(
                goToRegisterLabel,
                AccessibilityRole.Button,
                onInvoked: () => ScreenReaderHierarchyController.InvokeAsClick(goToRegisterLabel),
                labelProvider: () => goToRegisterLabel?.text);
        }

        private void RegisterRegisterNodes()
        {
            VisualElement registerRoot = registerView.RootElement;
            if (registerRoot == null)
                return;

            TextField username = registerRoot.Q<TextField>("UsernameTextField");
            TextField password = registerRoot.Q<TextField>("PasswordTextField");
            TextField passwordRepeat = registerRoot.Q<TextField>("PasswordRepeatTextField");
            Toggle dsgvoToggle = registerRoot.Q<Toggle>("DSGVOToggle");
            Label showPrivacyPolicyLabel = registerRoot.Q<Label>("ShowPrivacyPolicyLabel");
            Button registerButton = registerRoot.Q<Button>("RegisterButton");
            Button togglePasswordVisibilityButton = registerRoot.Q<Button>("TogglePasswordVisibilityButton");
            Button togglePasswordRepeatVisibilityButton = registerRoot.Q<Button>("TogglePasswordRepeatVisibilityButton");
            Label goToLoginLabel = registerRoot.Q<Label>("LinkToLoginScreenLabel");

            accessibility.RegisterElement(username, AccessibilityRole.TextField);
            accessibility.RegisterElement(password, AccessibilityRole.TextField);
            accessibility.RegisterElement(passwordRepeat, AccessibilityRole.TextField);

            accessibility.RegisterElement(
                togglePasswordVisibilityButton,
                AccessibilityRole.Button,
                onInvoked: () => ScreenReaderHierarchyController.InvokeAsSubmit(togglePasswordVisibilityButton),
                labelProvider: () => "Toggle password visibility");
            accessibility.RegisterElement(
                togglePasswordRepeatVisibilityButton,
                AccessibilityRole.Button,
                onInvoked: () => ScreenReaderHierarchyController.InvokeAsSubmit(togglePasswordRepeatVisibilityButton),
                labelProvider: () => "Toggle repeated password visibility");

            accessibility.RegisterElement(
                dsgvoToggle,
                AccessibilityRole.Toggle,
                onInvoked: () =>
                {
                    dsgvoToggle.value = !dsgvoToggle.value;
                    accessibility.Refresh();
                    return true;
                },
                stateProvider: () => dsgvoToggle.value ? AccessibilityState.Selected : AccessibilityState.None);

            accessibility.RegisterElement(
                showPrivacyPolicyLabel,
                AccessibilityRole.Button,
                onInvoked: () => ScreenReaderHierarchyController.InvokeAsClick(showPrivacyPolicyLabel),
                labelProvider: () => showPrivacyPolicyLabel?.text);

            accessibility.RegisterElement(
                registerButton,
                AccessibilityRole.Button,
                onInvoked: () => ScreenReaderHierarchyController.InvokeAsSubmit(registerButton));

            accessibility.RegisterElement(
                goToLoginLabel,
                AccessibilityRole.Button,
                onInvoked: () => ScreenReaderHierarchyController.InvokeAsClick(goToLoginLabel),
                labelProvider: () => goToLoginLabel?.text);
        }

        private void RegisterDsgvoNodes()
        {
            VisualElement dsgvoRoot = dsgvoView.RootElement;
            if (dsgvoRoot == null)
                return;

            Label goBackLabel = dsgvoRoot.Q<Label>("GoBackToRegisterScreenLabel");
            ScrollView privacyPolicyScrollView = dsgvoRoot.Q<ScrollView>("PrivacyPolicyScrollView");

            accessibility.RegisterElement(
                goBackLabel,
                AccessibilityRole.Button,
                onInvoked: () => ScreenReaderHierarchyController.InvokeAsClick(goBackLabel),
                labelProvider: () => goBackLabel?.text);
            accessibility.RegisterElement(privacyPolicyScrollView, AccessibilityRole.ScrollView);
        }

        private void QuitButtonClicked()
        {
            applicationManager.AskToQuit(RootElement);
        }
    }
}
