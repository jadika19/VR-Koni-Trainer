using System;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.Features.Authentication;
using VR_Koni.Localization;
using VR_Koni.UI.Base;
using VR_Koni.UI.Views.LoginRegister.Scripts;
using VR_Koni.UI.Views.MainMenu.Scripts;
using VR_Koni.UserData;

namespace VR_Koni.Scopes
{
    public class ConsultationRoomEntryPoint : IStartable, IDisposable
    {
        private const string Trace = "[VRKONI_FLOW]";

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
            Debug.Log($"{Trace} ConsultationRoomEntryPoint.Start user={session.CurrentUser?.Username ?? "null"}");
            session.OnLoggedIn  += OnLoggedIn;
            session.OnLoggedOut += OnLoggedOut;

            // Apply system locale if no user is logged in
            if (session.CurrentUser == null)
                LocalizationUtility.ApplySystemLocale();

            loginDoc.gameObject.SetActive(true);
            mainMenuDoc.gameObject.SetActive(false);

            BindPresenters();

            // Returning from VR — user is already authenticated, go straight to main menu
            if (session.CurrentUser != null)
                ShowMainMenu();
        }

        // UIDocument recreates its visual tree when SetActive(true) is called,
        // so all presenter bindings must be re-registered after every re-activation.
        // Dispose first to avoid accumulating duplicate handlers on the LoginView events.
        private void BindPresenters()
        {
            Debug.Log($"{Trace} ConsultationRoomEntryPoint.BindPresenters");
            loginPresenter.Dispose();
            registerPresenter.Dispose();
            dsgvoPresenter.Dispose();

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
            session.OnLoggedIn  -= OnLoggedIn;
            session.OnLoggedOut -= OnLoggedOut;
        }

        // ── Session event handlers ────────────────────────────────────────────────

        private void OnLoggedIn(User user)
        {
            Debug.Log($"{Trace} ConsultationRoomEntryPoint.OnLoggedIn user={user?.Username ?? "null"}");
            DataManager.Instance.AcceptLogin(user);
        }

        private void OnLoggedOut()
        {
            Debug.Log($"{Trace} ConsultationRoomEntryPoint.OnLoggedOut");
            DataManager.Instance.LogOutCurrentUser();
            initializedPatientSelectionForUser = null;
            LocalizationUtility.ApplySystemLocale();
            loginDoc.gameObject.SetActive(true);
            mainMenuDoc.gameObject.SetActive(false);
            BindPresenters();
            loginScreenManager.SwitchToLoginView();
        }

        // ── Navigation ───────────────────────────────────────────────────────────

        private void ShowMainMenu()
        {
            Debug.Log($"{Trace} ShowMainMenu begin loginActive={loginDoc.gameObject.activeSelf} mainActive={mainMenuDoc.gameObject.activeSelf}");
            loginDoc.gameObject.SetActive(false);
            mainMenuDoc.gameObject.SetActive(true);
            EnsurePatientSelectionInitialized();
            ApplyPendingMainMenuTarget();
            Debug.Log($"{Trace} ShowMainMenu before Initialize next={MainMenuScreenManager.NextViewToSelect?.ToString() ?? "null"}");
            mainMenuScreenManager.Initialize();
            mainMenuScreenManager.RefreshUserDisplay();
            mainMenuScreenManager.SelectInitialView();
            Debug.Log($"{Trace} ShowMainMenu end");
        }

        private void ApplyPendingMainMenuTarget()
        {
            MainMenuTarget? pendingTarget = navigationService.PendingMainMenuTarget;
            Debug.Log($"{Trace} ApplyPendingMainMenuTarget pending={pendingTarget?.ToString() ?? "null"}");
            if (!pendingTarget.HasValue) return;

            MainMenuScreenManager.NextViewToSelect = pendingTarget.Value switch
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
        }

        private void EnsurePatientSelectionInitialized()
        {
            string username = session.CurrentUser?.Username;
            Debug.Log($"{Trace} EnsurePatientSelectionInitialized username={username ?? "null"} initialized={initializedPatientSelectionForUser ?? "null"}");
            if (string.IsNullOrEmpty(username)) return;
            if (initializedPatientSelectionForUser == username) return;

            patientSelectionService.Initialize(username);
            initializedPatientSelectionForUser = username;
        }
    }
}
