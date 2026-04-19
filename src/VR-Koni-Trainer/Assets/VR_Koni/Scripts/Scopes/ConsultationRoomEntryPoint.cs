using System;
using UnityEngine.UIElements;
using VContainer.Unity;
using VR_Koni.Core.Services;
using VR_Koni.Features.Authentication;
using VR_Koni.Localization;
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
        private readonly LoginViewModel loginViewModel;
        private readonly RegisterViewModel registerViewModel;
        private readonly LoginRegisterScreenManager loginScreenManager;
        private readonly IPatientSelectionService patientSelectionService;
        private readonly MainMenuScreenManager mainMenuScreenManager;
        private readonly ISessionService session;
        private readonly INavigationService navigationService;
        private string initializedPatientSelectionForUser;
        private bool selectInitialMainMenuView;

        public ConsultationRoomEntryPoint(
            UIDocument loginDoc,
            UIDocument mainMenuDoc,
            LoginPresenter loginPresenter,
            RegisterPresenter registerPresenter,
            DsgvoPresenter dsgvoPresenter,
            LoginViewModel loginViewModel,
            RegisterViewModel registerViewModel,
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
            this.loginViewModel             = loginViewModel;
            this.registerViewModel          = registerViewModel;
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
            if (session.CurrentUser == null)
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

            loginScreenManager.LoginView.SetViewModel(loginViewModel);
            loginScreenManager.RegisterView.SetViewModel(registerViewModel);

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
            initializedPatientSelectionForUser = null;
            LocalizationUtility.ApplySystemLocale();

            loginDoc.gameObject.SetActive(true);
            mainMenuDoc.gameObject.SetActive(false);

            loginScreenManager.Initialize();
        }

        private void ShowMainMenu()
        {
            loginDoc.gameObject.SetActive(false);
            mainMenuDoc.gameObject.SetActive(true);
            EnsurePatientSelectionInitialized();
            ApplyPendingMainMenuTarget();
            selectInitialMainMenuView = true;
            mainMenuScreenManager.Initialize();
        }

        private void OnLoginVisualTreeReady()
        {
            if (!loginDoc.gameObject.activeInHierarchy)
                return;

            BindPresenters();
            loginScreenManager.SwitchToLoginView();
        }

        private void OnMainMenuVisualTreeReady()
        {
            if (!mainMenuDoc.gameObject.activeInHierarchy)
                return;

            mainMenuScreenManager.RefreshUserDisplay();

            if (!selectInitialMainMenuView)
                return;

            mainMenuScreenManager.SelectInitialView();
            selectInitialMainMenuView = false;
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
            mainMenuScreenManager.SetInitialView(target);
        }

        private void EnsurePatientSelectionInitialized()
        {
            string username = session.CurrentUser?.Username;
            if (string.IsNullOrEmpty(username)) return;
            if (initializedPatientSelectionForUser == username) return;

            patientSelectionService.Initialize(username);
            initializedPatientSelectionForUser = username;
        }
    }
}
