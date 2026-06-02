using System;
using UnityEngine.UIElements;
using VContainer.Unity;
using VR_Koni.Core.Services;
using VR_Koni.Localization;
using VR_Koni.UI.Auth;
using VR_Koni.UI.Base;
using VR_Koni.UI.Views.LoginRegister.Scripts;
using VR_Koni.UI.Views.MainMenu.Scripts;

namespace VR_Koni.Scopes
{
    public class ConsultationRoomEntryPoint : IStartable, IDisposable
    {
        private readonly UIDocument loginDoc;
        private readonly UIDocument mainMenuDoc;
        private readonly LoginPresenter loginPresenter;
        private readonly RegisterPresenter registerPresenter;
        private readonly DsgvoPresenter dsgvoPresenter;
        private readonly LoginState loginState;
        private readonly RegisterState registerState;
        private readonly LoginRegisterScreenManager loginScreenManager;
        private readonly IPatientSelectionService patientSelectionService;
        private readonly MainMenuScreenManager mainMenuScreenManager;
        private readonly ISessionService session;
        private readonly INavigationService navigationService;
        private string initializedPatientSelectionForUser;
        private ScreenMode desiredScreenMode = ScreenMode.Login;

        private enum ScreenMode
        {
            Login,
            MainMenu
        }

        public ConsultationRoomEntryPoint(
            UIDocument loginDoc,
            UIDocument mainMenuDoc,
            LoginPresenter loginPresenter,
            RegisterPresenter registerPresenter,
            DsgvoPresenter dsgvoPresenter,
            LoginState loginState,
            RegisterState registerState,
            LoginRegisterScreenManager loginScreenManager,
            IPatientSelectionService patientSelectionService,
            MainMenuScreenManager mainMenuScreenManager,
            ISessionService session,
            INavigationService navigationService)
        {
            this.loginDoc                   = loginDoc;
            this.mainMenuDoc                = mainMenuDoc;
            this.loginPresenter             = loginPresenter;
            this.registerPresenter          = registerPresenter;
            this.dsgvoPresenter             = dsgvoPresenter;
            this.loginState             = loginState;
            this.registerState          = registerState;
            this.loginScreenManager         = loginScreenManager;
            this.patientSelectionService    = patientSelectionService;
            this.mainMenuScreenManager      = mainMenuScreenManager;
            this.session                    = session;
            this.navigationService          = navigationService;
        }

        public void Start()
        {
            session.OnLoggedOut += OnLoggedOut;
            loginScreenManager.VisualTreeWillDetach += UnbindPresenters;
            loginScreenManager.VisualTreeReady += OnLoginVisualTreeReady;
            mainMenuScreenManager.VisualTreeReady += OnMainMenuVisualTreeReady;

            // Apply system locale if no user is logged in
            if (session.CurrentUser == null && !LocalizationUtility.TryApplySavedLocale())
                LocalizationUtility.ApplySystemLocale();

            bool showLogin = navigationService.ConsumePendingLogin() || session.CurrentUser == null;
            if (showLogin)
                ShowLogin();
            else
                ShowMainMenu();
        }

        // UIDocument recreates its visual tree when SetActive(true) is called,
        // so all presenter bindings must be re-registered after every re-activation.
        // Dispose first to avoid accumulating duplicate handlers on the LoginView events.
        private void BindPresenters()
        {
            UnbindPresenters();

            loginScreenManager.LoginView.SetViewModel(loginState);
            loginScreenManager.RegisterView.SetViewModel(registerState);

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
        }

        public void Dispose()
        {
            session.OnLoggedOut -= OnLoggedOut;
            loginScreenManager.VisualTreeWillDetach -= UnbindPresenters;
            loginScreenManager.VisualTreeReady -= OnLoginVisualTreeReady;
            mainMenuScreenManager.VisualTreeReady -= OnMainMenuVisualTreeReady;
            UnbindPresenters();
        }

        // ── Session event handlers ────────────────────────────────────────────────

        private void OnLoggedOut()
        {
            ShowLogin();
        }

        // ── Navigation ───────────────────────────────────────────────────────────

        private void ShowLogin()
        {
            desiredScreenMode = ScreenMode.Login;
            initializedPatientSelectionForUser = null;
            
            if (!LocalizationUtility.TryApplySavedLocale())
                LocalizationUtility.ApplySystemLocale();

            ApplyDesiredScreenMode();

            loginScreenManager.Initialize();
        }

        private void ShowMainMenu()
        {
            desiredScreenMode = ScreenMode.MainMenu;
            ApplyCurrentUserLanguage();
            EnsurePatientSelectionInitialized();
            ApplyPendingMainMenuTarget();
            ApplyDesiredScreenMode();
            mainMenuScreenManager.Initialize();
        }

        private void OnLoginVisualTreeReady()
        {
            ApplyDesiredScreenMode();

            if (desiredScreenMode != ScreenMode.Login || !loginDoc.gameObject.activeInHierarchy)
                return;

            BindPresenters();
            loginScreenManager.SwitchToLoginView();
        }

        private void OnMainMenuVisualTreeReady()
        {
            ApplyDesiredScreenMode();

            if (desiredScreenMode != ScreenMode.MainMenu || !mainMenuDoc.gameObject.activeInHierarchy)
                return;

            EnsurePatientSelectionInitialized();
            mainMenuScreenManager.RefreshUserDisplay();
            mainMenuScreenManager.SelectInitialView();
        }

        private void UnbindPresenters()
        {
            loginPresenter.Dispose();
            registerPresenter.Dispose();
            dsgvoPresenter.Dispose();
        }

        private void ApplyPendingMainMenuTarget()
        {
            MainMenuTarget? pendingTarget = navigationService.PendingMainMenuTarget;
            if (!pendingTarget.HasValue) return;

            MainMenuScreenManager.MainMenuView target = pendingTarget.Value switch
            {
                MainMenuTarget.Home => MainMenuScreenManager.MainMenuView.Home,
                MainMenuTarget.Statistics => MainMenuScreenManager.MainMenuView.Statistics,
                MainMenuTarget.Guide => MainMenuScreenManager.MainMenuView.Guide,
                MainMenuTarget.Settings => MainMenuScreenManager.MainMenuView.Settings,
                MainMenuTarget.Tutorials => MainMenuScreenManager.MainMenuView.Tutorials,
                MainMenuTarget.Admin => MainMenuScreenManager.MainMenuView.Admin,
                MainMenuTarget.About => MainMenuScreenManager.MainMenuView.About,
                _ => MainMenuScreenManager.MainMenuView.Home
            };
            mainMenuScreenManager.SetDesiredView(target);
        }

        private void ApplyDesiredScreenMode()
        {
            bool showLogin = desiredScreenMode == ScreenMode.Login;
            bool showMainMenu = desiredScreenMode == ScreenMode.MainMenu;

            if (loginDoc.gameObject.activeSelf != showLogin)
                loginDoc.gameObject.SetActive(showLogin);

            if (mainMenuDoc.gameObject.activeSelf != showMainMenu)
                mainMenuDoc.gameObject.SetActive(showMainMenu);
        }

        private void EnsurePatientSelectionInitialized()
        {
            string username = session.CurrentUser?.Username;
            if (string.IsNullOrEmpty(username)) return;
            if (initializedPatientSelectionForUser == username) return;

            patientSelectionService.Initialize(username);
            initializedPatientSelectionForUser = username;
        }
        
        private void ApplyCurrentUserLanguage()
        {
            string languageCode = session.CurrentUser?.Preferences?.PreferredLanguage;

            if (string.IsNullOrWhiteSpace(languageCode))
                return;

            LocalizationUtility.SaveSelectedLocaleCode(languageCode);
            LocalizationUtility.ApplyLocaleCode(languageCode);
        }
    }
}
