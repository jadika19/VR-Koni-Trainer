using UnityEngine.UIElements;
using VContainer.Unity;
using VR_Koni.Features.Authentication;
using VR_Koni.Localization;
using VR_Koni.UI.Base;
using VR_Koni.UI.Views.LoginRegister.Scripts;
using VR_Koni.UserData;

namespace VR_Koni.Scopes
{
    public class ConsultationRoomEntryPoint : IStartable
    {
        private readonly UIDocument loginDoc;
        private readonly UIDocument mainMenuDoc;
        private readonly LoginPresenter loginPresenter;
        private readonly RegisterPresenter registerPresenter;
        private readonly DsgvoPresenter dsgvoPresenter;
        private readonly LoginViewModel loginViewModel;
        private readonly RegisterViewModel registerViewModel;
        private readonly LoginRegisterScreenManager loginScreenManager;

        public ConsultationRoomEntryPoint(
            UIDocument loginDoc,
            UIDocument mainMenuDoc,
            LoginPresenter loginPresenter,
            RegisterPresenter registerPresenter,
            DsgvoPresenter dsgvoPresenter,
            LoginViewModel loginViewModel,
            RegisterViewModel registerViewModel,
            LoginRegisterScreenManager loginScreenManager)
        {
            this.loginDoc           = loginDoc;
            this.mainMenuDoc        = mainMenuDoc;
            this.loginPresenter     = loginPresenter;
            this.registerPresenter  = registerPresenter;
            this.dsgvoPresenter     = dsgvoPresenter;
            this.loginViewModel     = loginViewModel;
            this.registerViewModel  = registerViewModel;
            this.loginScreenManager = loginScreenManager;
        }

        public void Start()
        {
            // Apply system locale if no user is logged in
            if (DataManager.Instance?.CurrentUser == null)
                LocalizationUtility.ApplySystemLocale();

            // Inject ViewModels — sets dataSource and wires bindings on error labels + buttons
            loginScreenManager.LoginView.SetViewModel(loginViewModel);
            loginScreenManager.RegisterView.SetViewModel(registerViewModel);

            // Wire presenter button callbacks
            loginPresenter.Bind(
                loginScreenManager.LoginView,
                onGoToRegister: loginScreenManager.SwitchToRegisterView,
                onLoginSuccess:  ShowMainMenu);

            registerPresenter.Bind(
                loginScreenManager.RegisterView,
                onGoToLogin:       loginScreenManager.SwitchToLoginView,
                onShowDsgvo:       () => loginScreenManager.ShowPrivacyPolicy(true),
                onRegisterSuccess: ShowMainMenu);

            dsgvoPresenter.Bind(
                loginScreenManager.DsgvoView,
                onBack: () => loginScreenManager.ShowPrivacyPolicy(false));

            // Initial state: show login, hide main menu
            loginDoc.rootVisualElement.SetIsVisible(true);
            mainMenuDoc.rootVisualElement.SetIsVisible(false);
        }

        private void ShowMainMenu()
        {
            loginDoc.rootVisualElement.SetIsVisible(false);
            mainMenuDoc.rootVisualElement.SetIsVisible(true);
        }
    }
}
