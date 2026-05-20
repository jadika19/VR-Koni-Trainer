using UnityEngine.UIElements;
using VR_Koni.UI.Views.LoginRegister.SubViews.Dsgvo.Scripts;
using VR_Koni.UI.Views.LoginRegister.SubViews.Login.Scripts;
using VR_Koni.UI.Views.LoginRegister.SubViews.Register.Scripts;
using VR_Koni.UI.Base;
using VR_Koni.Core.Services;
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
        private IPlatformService platformService;

        // Public sub-view accessors for ConsultationRoomEntryPoint
        public LoginView LoginView => loginView;
        public RegisterView RegisterView => registerView;
        public DsgvoView DsgvoView => dsgvoView;

        [Inject]
        public void Construct(ApplicationManager applicationManager, IPlatformService platformService)
        {
            this.applicationManager = applicationManager;
            this.platformService = platformService;
        }

        public override void SetupVisualElements(VisualElement rootElement)
        {
            loginView.SetupVisualElements(rootElement.Q("LoginView"));
            registerView.SetupVisualElements(rootElement.Q("RegisterView"));
            dsgvoView.SetupVisualElements(rootElement.Q("DsgvoView"));
            dsgvoView.RootElement.SetIsVisible(false);
            quitButton = rootElement.Q<Button>("QuitButton");
            quitButton.focusable = false;

            VisualElement mainPanelHeader = rootElement.Q<VisualElement>("MainPanelHeader");
            if (mainPanelHeader != null)
            {
                mainPanelHeader.pickingMode = PickingMode.Ignore;
            }

            PlatformScreenBackground.Apply(rootElement, platformService);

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
            loginView.FocusUsernameField();
        }

        public void SwitchToRegisterView()
        {
            registerView.ClearAll();
            registerView.RootElement.SetIsVisible(true);
            loginView.RootElement.SetIsVisible(false);
            registerView.FocusUsernameField();
        }

        public void ShowPrivacyPolicy(bool show)
        {
            registerView.RootElement.SetIsVisible(!show);
            dsgvoView.RootElement.SetIsVisible(show);

            if (!show)
                registerView.FocusUsernameField();
        }

        private void QuitButtonClicked()
        {
            applicationManager.AskToQuit(RootElement);
        }
    }
}
