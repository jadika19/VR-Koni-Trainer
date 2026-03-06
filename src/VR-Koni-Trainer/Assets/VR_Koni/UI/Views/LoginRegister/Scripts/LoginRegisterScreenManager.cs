using System;
using UnityEngine.UIElements;
using VR_Koni.UI.Views.LoginRegister.SubViews.Dsgvo.Scripts;
using VR_Koni.UI.Views.LoginRegister.SubViews.Login.Scripts;
using VR_Koni.UI.Views.LoginRegister.SubViews.Register.Scripts;
using VR_Koni.Localization;
using VR_Koni.Domain;
using VR_Koni.UI.Base;
using VR_Koni.UserData;

namespace VR_Koni.UI.Views.LoginRegister.Scripts
{
    public class LoginRegisterScreenManager : UIManager
    {
        private readonly LoginView loginView = new();
        private readonly RegisterView registerView = new();
        private readonly DsgvoView dsgvoView = new();
        private Button quitButton;
        public static Action<bool> PrivacyPolicyIsOpen;
        public static Action<bool> LoginScreenSelected;

        public override void SetupVisualElements(VisualElement rootElement)
        {
            loginView.SetupVisualElements(rootElement.Q("LoginView"));
            registerView.SetupVisualElements(rootElement.Q("RegisterView")); 
            dsgvoView.SetupVisualElements(rootElement.Q("DsgvoView"));
            quitButton = rootElement.Q<Button>("QuitButton");
            quitButton.focusable = false;
            
            VisualElement mainPanelHeader = rootElement.Q<VisualElement>("MainPanelHeader");
            if (mainPanelHeader != null)
            {
                mainPanelHeader.pickingMode = PickingMode.Ignore;
            }

            if (DataManager.Instance?.CurrentUser == null)
            {
                LocalizationUtility.ApplySystemLocale();
            }
            SwitchToLoginView();
        }

        public override void SubscribeToEvents()
        {
            LoginScreenSelected += ToggleScreens;
            PrivacyPolicyIsOpen += ShowPrivacyPolicy;
            quitButton.clicked +=  QuitButtonClicked;
            loginView.SubscribeToEvents();
            registerView.SubscribeToEvents();
            dsgvoView.SubscribeToEvents();
        }

        public override void UnsubscribeFromEvents()
        {
            quitButton.clicked -=  QuitButtonClicked;
            loginView.UnsubscribeFromEvents();
            registerView.UnsubscribeFromEvents();
            dsgvoView.UnsubscribeFromEvents();
            LoginScreenSelected -= ToggleScreens;
            PrivacyPolicyIsOpen -= ShowPrivacyPolicy;
        }

        public override void ResetViewSelections()
        {
            loginView.ResetViewSelections();
            registerView.ResetViewSelections();
        }

        private void SwitchToLoginView()
        {
            loginView.ClearAll();
            registerView.RootElement.SetIsVisible(false);
            loginView.RootElement.SetIsVisible(true);
        }

        private void SwitchToRegisterView()
        {
            registerView.ClearAll();
            registerView.RootElement.SetIsVisible(true);
            loginView.RootElement.SetIsVisible(false);
        }

        
        private void ToggleScreens(bool showLoginScreen)
        {
            if (showLoginScreen)
            {
                SwitchToLoginView();
                
                //exit if showLoginScreen is true
                return;
            }
            SwitchToRegisterView();
        }
        
        private void ShowPrivacyPolicy(bool showPrivacyPolicy)
        {
            registerView.RootElement.SetIsVisible(!showPrivacyPolicy);
            dsgvoView.RootElement.SetIsVisible(showPrivacyPolicy);
        }
        
        private void QuitButtonClicked() {
            ApplicationManager.AskToQuit(RootElement);
        }
    }
}
