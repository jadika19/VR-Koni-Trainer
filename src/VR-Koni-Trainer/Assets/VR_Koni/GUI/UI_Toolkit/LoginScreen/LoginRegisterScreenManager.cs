using UnityEngine.UIElements;
using VR_Koni.GUI.UI_Toolkit.Helper;

namespace VR_Koni.GUI.UI_Toolkit.LoginScreen
{
    public class LoginRegisterScreenManager : UIManager
    {
        private readonly LoginView loginView = new();
        private readonly RegisterView registerView = new();
        private Button switchLoginViewButton, switchRegisterViewButton, quitButton;

        public override void SetupVisualElements(VisualElement rootElement)
        {
            loginView.SetupVisualElements(rootElement.Q("LoginView"));
            registerView.SetupVisualElements(rootElement.Q("RegisterView"));

            switchLoginViewButton = rootElement.Q<Button>("SwitchToLoginButton");
            switchRegisterViewButton = rootElement.Q<Button>("SwitchToRegisterButton");
            quitButton = rootElement.Q<Button>("QuitButton");

            SwitchToLoginView();
        }

        public override void SubscribeToEvents()
        {
            switchLoginViewButton.clicked += SwitchToLoginView;
            switchRegisterViewButton.clicked += SwitchToRegisterView;
            quitButton.clicked += ApplicationManager.AskToQuit;
            loginView.SubscribeToEvents();
            registerView.SubscribeToEvents();
        }

        public override void UnsubscribeFromEvents()
        {
            switchLoginViewButton.clicked -= SwitchToLoginView;
            switchRegisterViewButton.clicked -= SwitchToRegisterView;
            quitButton.clicked -= ApplicationManager.AskToQuit;
            loginView.UnsubscribeFromEvents();
            registerView.UnsubscribeFromEvents();
        }

        public override void ResetViewSelections()
        {
            loginView.ResetViewSelections();
            registerView.ResetViewSelections();
        }

        private void SwitchToLoginView()
        {
            registerView.RootElement.SetIsVisible(false);
            loginView.RootElement.SetIsVisible(true);
        }

        private void SwitchToRegisterView()
        {
            registerView.RootElement.SetIsVisible(true);
            loginView.RootElement.SetIsVisible(false);
        }
    }
}
