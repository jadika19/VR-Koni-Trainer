Plan to implement                                                                                                    │
│                                                                                                                      │
│ Plan: Wire Authentication Presenters + Remove Old Loader                                                             │
│                                                                                                                      │
│ Issue Description                                                                                                    │
│                                                                                                                      │
│ The VR Koni Trainer uses Unity UI Toolkit and VContainer for dependency injection. The login and                     │
│ registration flow currently runs via DataManager (singleton) and static ApplicationManager events                    │
│ wired directly inside the view classes (LoginView.Login(), RegisterView.Register()). This tightly                    │
│ couples UI and business logic, makes unit testing impossible without GameObjects, and conflicts with                 │
│ the new service layer (ISessionService, IUserRepository) introduced in branch 810.                                   │
│                                                                                                                      │
│ Goal: Introduce an MVP presenter layer for the authentication feature that:                                          │
│ - Moves all business logic (credential validation, service calls) out of the View classes                            │
│ - Wires button callbacks in Presenters, not in Views                                                                 │
│ - Uses ISessionService.LoginAsync() / IUserRepository.Insert() instead of DataManager directly                       │
│ - Binds reactive state (error message, loading indicator) via INotifyBindablePropertyChanged ViewModels              │
│ - Registers everything via VContainer (ConsultationRoomScope) so presenters are testable with mock services          │
│ - Replaces the old UILoginMainMenuLoader (dynamic prefab instantiation) with a static-scene,                         │
│ display-toggle approach managed by ConsultationRoomEntryPoint                                                        │
│                                                                                                                      │
│ Acceptance criteria:                                                                                                 │
│ 1. Project compiles with no errors                                                                                   │
│ 2. Play ConsultationRoom scene → login UI shows; valid credentials → main menu appears                               │
│ 3. Invalid credentials → localized error label appears; login button re-enables after attempt                        │
│ 4. Test Runner EditMode → SessionServiceTests + LoginPresenterTests all green                                        │
│                                                                                                                      │
│ ---                                                                                                                  │
│ Context                                                                                                              │
│                                                                                                                      │
│ Create the authentication presenter layer so the project compiles and the login→main menu flow                       │
│ works end-to-end under VContainer. UILoginMainMenuLoader (dynamic instantiate approach) conflicts                    │
│ with the new static UIDocument approach and must be removed from the ConsultationRoom scene.                         │
│                                                                                                                      │
│ Both ConsultationRoomEntryPoint.cs and ConsultationRoomScope.cs do NOT exist yet — both are new files.               │
│                                                                                                                      │
│ ---                                                                                                                  │
│ Architecture                                                                                                         │
│                                                                                                                      │
│ Sub-view ownership                                                                                                   │
│                                                                                                                      │
│ LoginRegisterScreenManager (MonoBehaviour) continues to own LoginView, RegisterView, DsgvoView                       │
│ instances (private readonly ... = new()). They are not registered in VContainer.                                     │
│ This avoids MonoBehaviour injection-timing issues (OnEnable fires before VContainer injects).                        │
│                                                                                                                      │
│ ViewModels in VContainer                                                                                             │
│                                                                                                                      │
│ LoginViewModel, RegisterViewModel — pure [GeneratePropertyBag] classes, no deps.                                     │
│ Registered in VContainer. Injected into ConsultationRoomEntryPoint.                                                  │
│ Entry point calls view.SetViewModel(vm) before loginPresenter.Bind(view, ...).                                       │
│                                                                                                                      │
│ Presenter constructor: service + ViewModel only (no View)                                                            │
│                                                                                                                      │
│ View is passed at Bind(view, callbacks) time (after screen manager has set it up).                                   │
│                                                                                                                      │
│ Navigation routing                                                                                                   │
│                                                                                                                      │
│ Static events LoginScreenSelected / PrivacyPolicyIsOpen are removed.                                                 │
│ LoginRegisterScreenManager's routing methods (SwitchToLoginView, SwitchToRegisterView,                               │
│ ShowPrivacyPolicy) become public. Presenters receive Action callbacks wired in entry point.                          │
│                                                                                                                      │
│ Screen manager registered as VContainer component                                                                    │
│                                                                                                                      │
│ ConsultationRoomScope has [SerializeField] private LoginRegisterScreenManager loginRegisterScreenManager             │
│ → builder.RegisterComponent(loginRegisterScreenManager) so entry point can inject it.                                │
│                                                                                                                      │
│ ---                                                                                                                  │
│ Localization Table Migration                                                                                         │
│                                                                                                                      │
│ ADD to GUI/ProjectConstants.cs                                                                                       │
│                                                                                                                      │
│ public static readonly TableReference StringTableAuth = "Auth";                                                      │
│ (Joins existing StringTableCommon = "Common" and StringTableExport = "Export")                                       │
│                                                                                                                      │
│ New Auth string table — Features/Authentication/                                                                     │
│                                                                                                                      │
│ Create Unity String Table Collection named "Auth":                                                                   │
│                                                                                                                      │
│ ┌───────────────────────────┬─────────────────────────────────────────────────────────┐                              │
│ │            Key            │                   Example Value (DE)                    │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ UsernameLabel             │ Benutzername                                            │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ PasswordLabel             │ Passwort                                                │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ PasswordRepeatLabel       │ Passwort wiederholen                                    │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ UsernamePlaceholder       │ Benutzername eingeben                                   │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ PasswordPlaceholder       │ Passwort eingeben                                       │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ PasswordRepeatPlaceholder │ Passwort wiederholen                                    │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ Login                     │ Anmelden                                                │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ Register                  │ Registrieren                                            │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ NotRegisteredYet          │ Noch nicht registriert?                                 │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ AlreadyRegistered         │ Bereits registriert?                                    │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ PrivacyPolicy             │ Datenschutzerklärung anzeigen                           │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ PrivacyPolicyCheckbox     │ Ich habe die Datenschutzerklärung gelesen und stimme zu │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ PrivacyPolicyText         │ <full DSGVO text>                                       │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ PasswordImmutableHint     │ Passwort ist nach Registrierung unveränderbar.          │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ FieldsRequired            │ Bitte alle Felder ausfüllen.                            │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ LoginFailed               │ Benutzername oder Passwort falsch.                      │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ PasswordMismatch          │ Passwörter stimmen nicht überein.                       │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ AcceptTermsRequired       │ Bitte Datenschutzerklärung akzeptieren.                 │                              │
│ ├───────────────────────────┼─────────────────────────────────────────────────────────┤                              │
│ │ UsernameTaken             │ Benutzername bereits vergeben.                          │                              │
│ └───────────────────────────┴─────────────────────────────────────────────────────────┘                              │
│                                                                                                                      │
│ Existing Common string table — confirm Back key exists (used by DsgvoView)                                           │
│                                                                                                                      │
│ If missing, add: Back = "Zurück"                                                                                     │
│                                                                                                                      │
│ Keys to DROP (dead code in LoginView.cs, referenced nowhere in the method body)                                      │
│                                                                                                                      │
│ - LoginViewPopupHeaderText                                                                                           │
│ - LoginViewPopupDescriptionText                                                                                      │
│ - LoginViewPopupLeftButtonText                                                                                       │
│ - LoginViewPopupRightButtonText                                                                                      │
│                                                                                                                      │
│ ---                                                                                                                  │
│ UXML Changes                                                                                                         │
│                                                                                                                      │
│ UI/Views/LoginRegister/SubViews/Login/UXML/LoginView.uxml                                                            │
│                                                                                                                      │
│ Update all <localize:LocalizedString> and <Bindings> entries:                                                        │
│                                                                                                                      │
│ ┌───────────────────────────┬──────────┬──────────────────────────────────────────────────────┬───────────────────┐  │
│ │          Element          │ Property │                  Old table / entry                   │ New table / entry │  │
│ ├───────────────────────────┼──────────┼──────────────────────────────────────────────────────┼───────────────────┤  │
│ │ UsernameTextField         │ label    │ UIToolkitStringTableCollection /                     │ Auth /            │  │
│ │                           │          │ LoginRegisterViewUsernameTextfieldLabelText          │ UsernameLabel     │  │
│ ├───────────────────────────┼──────────┼──────────────────────────────────────────────────────┼───────────────────┤  │
│ │ PasswordTextField         │ label    │ UIToolkitStringTableCollection /                     │ Auth /            │  │
│ │                           │          │ LoginRegisterViewPasswordTextfieldLabelText          │ PasswordLabel     │  │
│ ├───────────────────────────┼──────────┼──────────────────────────────────────────────────────┼───────────────────┤  │
│ │ LoginButton               │ text     │ UIToolkitStringTableCollection /                     │ Auth / Login      │  │
│ │                           │          │ LoginViewLoginButtonLabelText                        │                   │  │
│ ├───────────────────────────┼──────────┼──────────────────────────────────────────────────────┼───────────────────┤  │
│ │ NotRegisteredLabel        │ text     │ UIToolkitStringTableCollection /                     │ Auth /            │  │
│ │                           │          │ LoginViewNotRegisteredLabelText                      │ NotRegisteredYet  │  │
│ ├───────────────────────────┼──────────┼──────────────────────────────────────────────────────┼───────────────────┤  │
│ │ LinkToRegisterScreenLabel │ text     │ UIToolkitStringTableCollection /                     │ Auth / Register   │  │
│ │                           │          │ LoginViewLinkToRegisterScreenLabelText               │                   │  │
│ └───────────────────────────┴──────────┴──────────────────────────────────────────────────────┴───────────────────┘  │
│                                                                                                                      │
│ No structural UXML changes. ErrorLabel has no text in UXML — bound via C# SetViewModel().                            │
│                                                                                                                      │
│ UI/Views/LoginRegister/SubViews/Register/UXML/RegisterView.uxml                                                      │
│                                                                                                                      │
│ ┌─────────────────────────┬──────────┬──────────────────────────────────────────────┬──────────────────────────────┐ │
│ │         Element         │ Property │                  Old entry                   │      New table / entry       │ │
│ ├─────────────────────────┼──────────┼──────────────────────────────────────────────┼──────────────────────────────┤ │
│ │ UsernameTextField       │ label    │ LoginRegisterViewUsernameTextfieldLabelText  │ Auth / UsernameLabel         │ │
│ ├─────────────────────────┼──────────┼──────────────────────────────────────────────┼──────────────────────────────┤ │
│ │ PasswordTextField       │ label    │ LoginRegisterViewPasswordTextfieldLabelText  │ Auth / PasswordLabel         │ │
│ ├─────────────────────────┼──────────┼──────────────────────────────────────────────┼──────────────────────────────┤ │
│ │ PasswordRepeatTextField │ label    │ RegisterViewPasswordRepeatTextfieldLabelText │ Auth / PasswordRepeatLabel   │ │
│ ├─────────────────────────┼──────────┼──────────────────────────────────────────────┼──────────────────────────────┤ │
│ │ DSGVOLabel              │ text     │ RegisterViewPrivacyPolicyLabelText           │ Auth / PrivacyPolicyCheckbox │ │
│ ├─────────────────────────┼──────────┼──────────────────────────────────────────────┼──────────────────────────────┤ │
│ │ ShowPrivacyPolicyLabel  │ text     │ RegisterViewShowPrivacyPolicyLabelText       │ Auth / PrivacyPolicy         │ │
│ ├─────────────────────────┼──────────┼──────────────────────────────────────────────┼──────────────────────────────┤ │
│ │ RegisterButton          │ text     │ RegisterViewRegisterButtonLabelText          │ Auth / Register              │ │
│ ├─────────────────────────┼──────────┼──────────────────────────────────────────────┼──────────────────────────────┤ │
│ │ RegisterButtonHint      │ text     │ RegisterViewHintLabelText                    │ Auth / PasswordImmutableHint │ │
│ ├─────────────────────────┼──────────┼──────────────────────────────────────────────┼──────────────────────────────┤ │
│ │ AlreadyRegistered       │ text     │ RegisterViewAlreadyRegisteredLabelText       │ Auth / AlreadyRegistered     │ │
│ ├─────────────────────────┼──────────┼──────────────────────────────────────────────┼──────────────────────────────┤ │
│ │ LinkToLoginScreenLabel  │ text     │ RegisterViewLinkToLoginScreenLabelText       │ Auth / Login                 │ │
│ └─────────────────────────┴──────────┴──────────────────────────────────────────────┴──────────────────────────────┘ │
│                                                                                                                      │
│ UI/Views/LoginRegister/SubViews/Dsgvo/UXML/DsgvoView.uxml                                                            │
│                                                                                                                      │
│ ┌─────────────────────────────┬──────────┬──────────────────────────────────────────────────┬─────────────────────┐  │
│ │           Element           │ Property │                    Old entry                     │  New table / entry  │  │
│ ├─────────────────────────────┼──────────┼──────────────────────────────────────────────────┼─────────────────────┤  │
│ │ GoBackToRegisterScreenLabel │ text     │ UIToolkitStringTableCollection /                 │ Common / Back       │  │
│ │                             │          │ DsgvoViewLinkToRegisterScreenLabelText           │                     │  │
│ ├─────────────────────────────┼──────────┼──────────────────────────────────────────────────┼─────────────────────┤  │
│ │ PrivacyPolicyLabel          │ text     │ UIToolkitStringTableCollection /                 │ Auth /              │  │
│ │                             │          │ DsgvoViewPrivacyPolicyText                       │ PrivacyPolicyText   │  │
│ └─────────────────────────────┴──────────┴──────────────────────────────────────────────────┴─────────────────────┘  │
│                                                                                                                      │
│ UI/Views/LoginRegister/UXML/LoginRegisterScreen.uxml — NO CHANGES                                                    │
│                                                                                                                      │
│ ---                                                                                                                  │
│ Files to Create                                                                                                      │
│                                                                                                                      │
│ Features/Authentication/LoginViewModel.cs                                                                            │
│                                                                                                                      │
│ using System;                                                                                                        │
│ using System.Runtime.CompilerServices;                                                                               │
│ using Unity.Properties;                                                                                              │
│ using UnityEngine.UIElements;                                                                                        │
│                                                                                                                      │
│ namespace VR_Koni.Features.Authentication                                                                            │
│ {                                                                                                                    │
│     [GeneratePropertyBag]                                                                                            │
│     public partial class LoginViewModel : INotifyBindablePropertyChanged                                             │
│     {                                                                                                                │
│         public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;                                 │
│                                                                                                                      │
│         [CreateProperty]                                                                                             │
│         public string ErrorMessage { get => _errorMessage; private set { _errorMessage = value; Notify(); } }        │
│         private string _errorMessage;                                                                                │
│                                                                                                                      │
│         [CreateProperty]                                                                                             │
│         public bool IsErrorVisible { get => _isErrorVisible; private set { _isErrorVisible = value; Notify(); } }    │
│         private bool _isErrorVisible;                                                                                │
│                                                                                                                      │
│         [CreateProperty]                                                                                             │
│         public bool IsNotLoading { get => !_isLoading; }                                                             │
│                                                                                                                      │
│         [CreateProperty]                                                                                             │
│         public bool IsLoading { get => _isLoading; private set { _isLoading = value; Notify();                       │
│ Notify(nameof(IsNotLoading)); } }                                                                                    │
│         private bool _isLoading;                                                                                     │
│                                                                                                                      │
│         public void SetError(string message) { ErrorMessage = message; IsErrorVisible = true; }                      │
│         public void ClearError()             { ErrorMessage = null;    IsErrorVisible = false; }                     │
│         public void SetLoading(bool loading) { IsLoading = loading; }                                                │
│         public void Reset()                  { ClearError(); IsLoading = false; }                                    │
│                                                                                                                      │
│         private void Notify([CallerMemberName] string property = "") =>                                              │
│             propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(property));                           │
│     }                                                                                                                │
│ }                                                                                                                    │
│                                                                                                                      │
│ Features/Authentication/RegisterViewModel.cs                                                                         │
│                                                                                                                      │
│ Same pattern as LoginViewModel — ErrorMessage, IsErrorVisible, IsLoading, IsNotLoading.                              │
│ Same state-transition methods: SetError, ClearError, SetLoading, Reset.                                              │
│                                                                                                                      │
│ Features/Authentication/LoginPresenter.cs                                                                            │
│                                                                                                                      │
│ Injects ISessionService + LoginViewModel. Implements IDisposable.                                                    │
│ View passed at Bind() time.                                                                                          │
│                                                                                                                      │
│ using System;                                                                                                        │
│ using System.Threading.Tasks;                                                                                        │
│ using VR_Koni.Core.Services;                                                                                         │
│ using VR_Koni.Domain;                                                                                                │
│ using VR_Koni.UI.Views.LoginRegister.SubViews.Login.Scripts;                                                         │
│                                                                                                                      │
│ namespace VR_Koni.Features.Authentication                                                                            │
│ {                                                                                                                    │
│     public class LoginPresenter : IDisposable                                                                        │
│     {                                                                                                                │
│         private readonly ISessionService session;                                                                    │
│         private readonly LoginViewModel viewModel;                                                                   │
│                                                                                                                      │
│         private LoginView view;                                                                                      │
│         private Action onLoginSuccess;                                                                               │
│         private EventCallback<ClickEvent> onRegisterLinkClicked;                                                     │
│                                                                                                                      │
│         public LoginPresenter(ISessionService session, LoginViewModel viewModel)                                     │
│         {                                                                                                            │
│             this.session   = session;                                                                                │
│             this.viewModel = viewModel;                                                                              │
│         }                                                                                                            │
│                                                                                                                      │
│         public void Bind(LoginView view, Action onGoToRegister, Action onLoginSuccess)                               │
│         {                                                                                                            │
│             this.view           = view;                                                                              │
│             this.onLoginSuccess = onLoginSuccess;                                                                    │
│             view.LoginButton.clicked      += OnLoginClicked;                                                         │
│             view.SubmitRequested          += OnLoginClicked;                                                         │
│             onRegisterLinkClicked = _ => onGoToRegister?.Invoke();                                                   │
│             view.RegisterLink.RegisterCallback(onRegisterLinkClicked);                                               │
│         }                                                                                                            │
│                                                                                                                      │
│         /// <summary>Testable: call directly with a mock ISessionService.</summary>                                  │
│         public Task<LoginResult> SubmitAsync(string username, string password)                                       │
│             => session.LoginAsync(username, password);                                                               │
│                                                                                                                      │
│         private async void OnLoginClicked()                                                                          │
│         {                                                                                                            │
│             viewModel.ClearError();                                                                                  │
│             viewModel.SetLoading(true);                                                                              │
│             LoginResult result = await SubmitAsync(view.Username, view.Password);                                    │
│             viewModel.SetLoading(false);                                                                             │
│             if (result.Success)                                                                                      │
│                 onLoginSuccess?.Invoke();                                                                            │
│             else                                                                                                     │
│                 viewModel.SetError(result.Error == "InvalidCredentials"                                              │
│                     ? viewModel.LocalizedLoginFailed   // resolved via LocalizedString in view                       │
│                     : "Server error");                                                                               │
│         }                                                                                                            │
│                                                                                                                      │
│         public void Dispose()                                                                                        │
│         {                                                                                                            │
│             if (view == null) return;                                                                                │
│             view.LoginButton.clicked  -= OnLoginClicked;                                                             │
│             view.SubmitRequested      -= OnLoginClicked;                                                             │
│             if (view.RegisterLink != null)                                                                           │
│                 view.RegisterLink.UnregisterCallback(onRegisterLinkClicked);                                         │
│         }                                                                                                            │
│     }                                                                                                                │
│ }                                                                                                                    │
│                                                                                                                      │
│ Note on error strings: viewModel.SetError(...) accepts a string. Localized error strings                             │
│ are resolved inside LoginView (via LocalizedString.GetLocalizedString()) and passed through                          │
│ view.GetLoginFailedMessage() / view.GetFieldsRequiredMessage() — OR the presenter resolves them                      │
│ via LocalizedString fields on the presenter itself (same pattern as other views). Use presenter-side                 │
│ LocalizedString fields for error messages (same as old LoginView.cs) with Auth table:                                │
│ private readonly LocalizedString loginFailedMsg = new()                                                              │
│     { TableReference = ProjectConstants.StringTableAuth, TableEntryReference = "LoginFailed" };                      │
│ private readonly LocalizedString fieldsRequiredMsg = new()                                                           │
│     { TableReference = ProjectConstants.StringTableAuth, TableEntryReference = "FieldsRequired" };                   │
│ Then viewModel.SetError(loginFailedMsg.GetLocalizedString()).                                                        │
│                                                                                                                      │
│ Features/Authentication/RegisterPresenter.cs                                                                         │
│                                                                                                                      │
│ Injects ISessionService + IUserRepository + RegisterViewModel. Implements IDisposable.                               │
│                                                                                                                      │
│ Bind(RegisterView view, Action onGoToLogin, Action onShowDsgvo, Action onRegisterSuccess) wires:                     │
│ - view.RegisterButton.clicked += OnRegisterClicked                                                                   │
│ - view.SubmitRequested += OnRegisterClicked                                                                          │
│ - view.ShowPrivacyPolicyLink.RegisterCallback(...) → onShowDsgvo()                                                   │
│ - view.LinkToLoginLabel.RegisterCallback(...) → onGoToLogin()                                                        │
│                                                                                                                      │
│ Validation logic (moved from RegisterView.Register()):                                                               │
│ 1. view.DsgvoAccepted == false → viewModel.SetError(dsgvoNotAcceptedMsg.GetLocalizedString())                        │
│   - also calls view.SetDsgvoToggleError(true) (visual indicator stays in view)                                       │
│ 2. view.Username == placeholder || view.Password == placeholder → FieldsRequired                                     │
│ 3. view.Password != view.PasswordRepeat → PasswordMismatch                                                           │
│ 4. IUserRepository.UsernameExists(view.Username) → UsernameTaken                                                     │
│ 5. Insert via IUserRepository.Insert(new User(view.Username), hashedPassword) (SHA256 inline)                        │
│ 6. Auto-login: session.LoginAsync(view.Username, view.Password) → if success onRegisterSuccess()                     │
│                                                                                                                      │
│ Localized error strings as LocalizedString fields (same Auth table).                                                 │
│                                                                                                                      │
│ Dispose() unregisters all callbacks using stored EventCallback<ClickEvent> fields.                                   │
│                                                                                                                      │
│ Features/Authentication/DsgvoPresenter.cs                                                                            │
│                                                                                                                      │
│ No services. Implements IDisposable.                                                                                 │
│ public void Bind(DsgvoView view, Action onBack)                                                                      │
│ {                                                                                                                    │
│     this.view = view;                                                                                                │
│     onGoBackClicked = _ => onBack?.Invoke();                                                                         │
│     view.GoBackLabel.RegisterCallback(onGoBackClicked);                                                              │
│ }                                                                                                                    │
│ public void Dispose()                                                                                                │
│ {                                                                                                                    │
│     if (view?.GoBackLabel != null)                                                                                   │
│         view.GoBackLabel.UnregisterCallback(onGoBackClicked);                                                        │
│ }                                                                                                                    │
│                                                                                                                      │
│ Scripts/Scopes/ConsultationRoomScope.cs                                                                              │
│                                                                                                                      │
│ using UnityEngine;                                                                                                   │
│ using UnityEngine.UIElements;                                                                                        │
│ using VContainer;                                                                                                    │
│ using VContainer.Unity;                                                                                              │
│ using VR_Koni.Features.Authentication;                                                                               │
│ using VR_Koni.UI.Views.LoginRegister.Scripts;                                                                        │
│                                                                                                                      │
│ namespace VR_Koni.Scopes                                                                                             │
│ {                                                                                                                    │
│     public class ConsultationRoomScope : LifetimeScope                                                               │
│     {                                                                                                                │
│         [SerializeField] private UIDocument loginDoc;                                                                │
│         [SerializeField] private UIDocument mainMenuDoc;                                                             │
│         [SerializeField] private LoginRegisterScreenManager loginRegisterScreenManager;                              │
│                                                                                                                      │
│         protected override void Configure(IContainerBuilder builder)                                                 │
│         {                                                                                                            │
│             // MonoBehaviour component — VContainer injects into it                                                  │
│             builder.RegisterComponent(loginRegisterScreenManager);                                                   │
│                                                                                                                      │
│             // ViewModels (no deps)                                                                                  │
│             builder.Register<LoginViewModel>(Lifetime.Scoped);                                                       │
│             builder.Register<RegisterViewModel>(Lifetime.Scoped);                                                    │
│                                                                                                                      │
│             // Presenters (inject service + viewmodel)                                                               │
│             builder.Register<LoginPresenter>(Lifetime.Scoped);                                                       │
│             builder.Register<RegisterPresenter>(Lifetime.Scoped);                                                    │
│             builder.Register<DsgvoPresenter>(Lifetime.Scoped);                                                       │
│                                                                                                                      │
│             // EntryPoint: UIDocuments disambiguated by parameter name                                               │
│             builder.RegisterEntryPoint<ConsultationRoomEntryPoint>()                                                 │
│                    .WithParameter("loginDoc",    loginDoc)                                                           │
│                    .WithParameter("mainMenuDoc", mainMenuDoc);                                                       │
│         }                                                                                                            │
│     }                                                                                                                │
│ }                                                                                                                    │
│                                                                                                                      │
│ Scripts/Scopes/ConsultationRoomEntryPoint.cs                                                                         │
│                                                                                                                      │
│ using UnityEngine;                                                                                                   │
│ using UnityEngine.UIElements;                                                                                        │
│ using VContainer.Unity;                                                                                              │
│ using VR_Koni.Features.Authentication;                                                                               │
│ using VR_Koni.Scripts.Localization;  // LocalizationUtility                                                          │
│ using VR_Koni.UI.Common.Scripts;      // SetIsVisible extension                                                      │
│ using VR_Koni.UI.Views.LoginRegister.Scripts;                                                                        │
│ using VR_Koni.UserData;               // DataManager                                                                 │
│                                                                                                                      │
│ namespace VR_Koni.Scopes                                                                                             │
│ {                                                                                                                    │
│     public class ConsultationRoomEntryPoint : IStartable                                                             │
│     {                                                                                                                │
│         private readonly UIDocument loginDoc;                                                                        │
│         private readonly UIDocument mainMenuDoc;                                                                     │
│         private readonly LoginPresenter loginPresenter;                                                              │
│         private readonly RegisterPresenter registerPresenter;                                                        │
│         private readonly DsgvoPresenter dsgvoPresenter;                                                              │
│         private readonly LoginViewModel loginViewModel;                                                              │
│         private readonly RegisterViewModel registerViewModel;                                                        │
│         private readonly LoginRegisterScreenManager loginScreenManager;                                              │
│                                                                                                                      │
│         public ConsultationRoomEntryPoint(                                                                           │
│             UIDocument loginDoc,                                                                                     │
│             UIDocument mainMenuDoc,                                                                                  │
│             LoginPresenter loginPresenter,                                                                           │
│             RegisterPresenter registerPresenter,                                                                     │
│             DsgvoPresenter dsgvoPresenter,                                                                           │
│             LoginViewModel loginViewModel,                                                                           │
│             RegisterViewModel registerViewModel,                                                                     │
│             LoginRegisterScreenManager loginScreenManager)                                                           │
│         {                                                                                                            │
│             this.loginDoc           = loginDoc;                                                                      │
│             this.mainMenuDoc        = mainMenuDoc;                                                                   │
│             this.loginPresenter     = loginPresenter;                                                                │
│             this.registerPresenter  = registerPresenter;                                                             │
│             this.dsgvoPresenter     = dsgvoPresenter;                                                                │
│             this.loginViewModel     = loginViewModel;                                                                │
│             this.registerViewModel  = registerViewModel;                                                             │
│             this.loginScreenManager = loginScreenManager;                                                            │
│         }                                                                                                            │
│                                                                                                                      │
│         public void Start()                                                                                          │
│         {                                                                                                            │
│             // Apply system locale if no user is logged in (was in LoginRegisterScreenManager)                       │
│             if (DataManager.Instance?.CurrentUser == null)                                                           │
│                 LocalizationUtility.ApplySystemLocale();                                                             │
│                                                                                                                      │
│             // Inject ViewModels — sets dataSource and wires bindings on error labels + buttons                      │
│             loginScreenManager.LoginView.SetViewModel(loginViewModel);                                               │
│             loginScreenManager.RegisterView.SetViewModel(registerViewModel);                                         │
│                                                                                                                      │
│             // Wire presenter button callbacks                                                                       │
│             loginPresenter.Bind(                                                                                     │
│                 loginScreenManager.LoginView,                                                                        │
│                 onGoToRegister: loginScreenManager.SwitchToRegisterView,                                             │
│                 onLoginSuccess: ShowMainMenu);                                                                       │
│                                                                                                                      │
│             registerPresenter.Bind(                                                                                  │
│                 loginScreenManager.RegisterView,                                                                     │
│                 onGoToLogin:       loginScreenManager.SwitchToLoginView,                                             │
│                 onShowDsgvo:       () => loginScreenManager.ShowPrivacyPolicy(true),                                 │
│                 onRegisterSuccess: ShowMainMenu);                                                                    │
│                                                                                                                      │
│             dsgvoPresenter.Bind(                                                                                     │
│                 loginScreenManager.DsgvoView,                                                                        │
│                 onBack: () => loginScreenManager.ShowPrivacyPolicy(false));                                          │
│                                                                                                                      │
│             // Initial state: show login, hide main menu                                                             │
│             loginDoc.rootVisualElement.SetIsVisible(true);                                                           │
│             mainMenuDoc.rootVisualElement.SetIsVisible(false);                                                       │
│         }                                                                                                            │
│                                                                                                                      │
│         private void ShowMainMenu()                                                                                  │
│         {                                                                                                            │
│             loginDoc.rootVisualElement.SetIsVisible(false);                                                          │
│             mainMenuDoc.rootVisualElement.SetIsVisible(true);                                                        │
│         }                                                                                                            │
│     }                                                                                                                │
│ }                                                                                                                    │
│                                                                                                                      │
│ ---                                                                                                                  │
│ Files to Modify                                                                                                      │
│                                                                                                                      │
│ UI/Views/LoginRegister/SubViews/Login/Scripts/LoginView.cs                                                           │
│                                                                                                                      │
│ Remove:                                                                                                              │
│ - Login() method (DataManager.LogInUser + ApplicationManager.SwitchToMainMenu)                                       │
│ - loginButton.clicked += Login from SubscribeToEvents()                                                              │
│ - linkToRegisterScreenLabel.RegisterCallback<ClickEvent>(ShowRegisterScreen) from SubscribeToEvents()                │
│ - ShowRegisterScreen() method (calls static LoginRegisterScreenManager.LoginScreenSelected)                          │
│ - loginButton.clicked -= Login and label unregister from UnsubscribeFromEvents()                                     │
│ - All four unused popup LocalizedString fields (LoginViewPopupHeaderText etc.)                                       │
│ - Replace UIToolkitStringTableCollection table reference with ProjectConstants.StringTableAuth                       │
│ - Update all key names per localization table above                                                                  │
│                                                                                                                      │
│ Keep (pure visual logic):                                                                                            │
│ - TogglePasswordVisibility() + togglePasswordVisibilityButton.clicked wiring                                         │
│ - All FocusIn/FocusOut events for placeholders                                                                       │
│ - KeyDownEvent / NavigationSubmitEvent handlers — but HandleSubmit on password field                                 │
│ fires SubmitRequested event instead of Login()                                                                       │
│ - LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged                                                      │
│ - ResetViewSelections(), ClearAll(), UpdatePlaceholders()                                                            │
│                                                                                                                      │
│ Add:                                                                                                                 │
│ // Element properties for Presenter                                                                                  │
│ public Button LoginButton   { get; private set; }                                                                    │
│ public Label  RegisterLink  { get; private set; }                                                                    │
│ public string Username      => usernameTextField.value.Trim();                                                       │
│ public string Password      => passwordTextField.value;                                                              │
│                                                                                                                      │
│ // Called by Presenter when Enter pressed on password field                                                          │
│ public event Action SubmitRequested;                                                                                 │
│                                                                                                                      │
│ // Called by entry point to inject ViewModel and wire bindings                                                       │
│ public void SetViewModel(LoginViewModel vm)                                                                          │
│ {                                                                                                                    │
│     RootElement.dataSource = vm;                                                                                     │
│     errorLabel.SetBinding("text", new DataBinding                                                                    │
│     {                                                                                                                │
│         dataSourcePath = new PropertyPath(nameof(LoginViewModel.ErrorMessage)),                                      │
│         bindingMode    = BindingMode.ToTarget                                                                        │
│     });                                                                                                              │
│     loginButton.SetBinding("enabledSelf", new DataBinding                                                            │
│     {                                                                                                                │
│         dataSourcePath = new PropertyPath(nameof(LoginViewModel.IsNotLoading)),                                      │
│         bindingMode    = BindingMode.ToTarget                                                                        │
│     });                                                                                                              │
│     // IsErrorVisible handled via propertyChanged subscription:                                                      │
│     vm.propertyChanged += (_, e) =>                                                                                  │
│     {                                                                                                                │
│         if (e.PropertyName == nameof(LoginViewModel.IsErrorVisible))                                                 │
│             errorLabel.SetIsVisible(vm.IsErrorVisible);                                                              │
│     };                                                                                                               │
│     errorLabel.SetIsVisible(false); // initial state                                                                 │
│ }                                                                                                                    │
│                                                                                                                      │
│ Update SetupVisualElements():                                                                                        │
│ LoginButton  = rootElement.Q<Button>("LoginButton");                                                                 │
│ RegisterLink = rootElement.Q<Label>("LinkToRegisterScreenLabel");                                                    │
│ (Private fields become public properties, assignments remain.)                                                       │
│                                                                                                                      │
│ Update HandleSubmit():                                                                                               │
│ else if (ReferenceEquals(target, passwordTextField))                                                                 │
│     SubmitRequested?.Invoke();  // was: Login()                                                                      │
│                                                                                                                      │
│ Update SubscribeToEvents() — remove login wiring, keep visual:                                                       │
│ togglePasswordVisibilityButton.clicked += TogglePasswordVisibility;                                                  │
│ usernameTextField.RegisterCallback<FocusInEvent>(...); // etc.                                                       │
│ LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;                                                       │
│ // NOTE: LoginButton.clicked and RegisterLink NOT wired here — Presenter does that                                   │
│                                                                                                                      │
│ UI/Views/LoginRegister/SubViews/Register/Scripts/RegisterView.cs                                                     │
│                                                                                                                      │
│ Remove:                                                                                                              │
│ - Register() method (DataManager.CreateUser + DataManager.LogInUser + ApplicationManager)                            │
│ - registerButton.clicked += Register from SubscribeToEvents()                                                        │
│ - showPrivacyPolicyLabel.RegisterCallback<ClickEvent>(ShowPrivacyPolicyScreen) — Presenter wires                     │
│ - linkToLoginScreenLabel.RegisterCallback<ClickEvent>(ShowLoginScreen) — Presenter wires                             │
│ - ShowPrivacyPolicyScreen() (calls LoginRegisterScreenManager.PrivacyPolicyIsOpen?.Invoke(true))                     │
│ - ShowLoginScreen() (calls LoginRegisterScreenManager.LoginScreenSelected?.Invoke(true))                             │
│ - Update UIToolkitStringTableCollection → ProjectConstants.StringTableAuth + new key names                           │
│                                                                                                                      │
│ Keep (pure visual logic):                                                                                            │
│ - TogglePasswordVisibility(), TogglePasswordRepeatVisibility(), button wiring                                        │
│ - All FocusIn/FocusOut events for placeholders                                                                       │
│ - UpdateBorderColor() DSGVO toggle error state — called by Presenter via SetDsgvoToggleError(bool)                   │
│ - KeyDownEvent / NavigationSubmitEvent handlers (focus advancement + SubmitRequested)                                │
│ - LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged                                                      │
│ - ResetViewSelections(), ClearAll(), UpdatePlaceholders()                                                            │
│                                                                                                                      │
│ Add:                                                                                                                 │
│ // Element properties for Presenter                                                                                  │
│ public Button RegisterButton       { get; private set; }                                                             │
│ public Label  ShowPrivacyPolicyLink { get; private set; }                                                            │
│ public Label  LinkToLoginLabel     { get; private set; }                                                             │
│ public string Username             => usernameTextField.value.Trim();                                                │
│ public string Password             => passwordTextField.value;                                                       │
│ public string PasswordRepeat       => passwordRepeatTextField.value;                                                 │
│ public bool   DsgvoAccepted        => dsgvoToggle.value;                                                             │
│                                                                                                                      │
│ // Used by Presenter for Enter-key triggered submit                                                                  │
│ public event Action SubmitRequested;                                                                                 │
│                                                                                                                      │
│ // Called by Presenter to set DSGVO toggle error state                                                               │
│ public void SetDsgvoToggleError(bool hasError)                                                                       │
│ {                                                                                                                    │
│     if (hasError) dsgvoToggle.AddToClassList("dsgvo-toggle-error-state");                                            │
│     else          dsgvoToggle.RemoveFromClassList("dsgvo-toggle-error-state");                                       │
│ }                                                                                                                    │
│                                                                                                                      │
│ // Called by entry point to inject ViewModel                                                                         │
│ public void SetViewModel(RegisterViewModel vm)                                                                       │
│ {                                                                                                                    │
│     RootElement.dataSource = vm;                                                                                     │
│     errorLabel.SetBinding("text", new DataBinding                                                                    │
│     {                                                                                                                │
│         dataSourcePath = new PropertyPath(nameof(RegisterViewModel.ErrorMessage)),                                   │
│         bindingMode    = BindingMode.ToTarget                                                                        │
│     });                                                                                                              │
│     registerButton.SetBinding("enabledSelf", new DataBinding                                                         │
│     {                                                                                                                │
│         dataSourcePath = new PropertyPath(nameof(RegisterViewModel.IsNotLoading)),                                   │
│         bindingMode    = BindingMode.ToTarget                                                                        │
│     });                                                                                                              │
│     vm.propertyChanged += (_, e) =>                                                                                  │
│     {                                                                                                                │
│         if (e.PropertyName == nameof(RegisterViewModel.IsErrorVisible))                                              │
│             errorLabel.SetIsVisible(vm.IsErrorVisible);                                                              │
│     };                                                                                                               │
│     errorLabel.SetIsVisible(false);                                                                                  │
│ }                                                                                                                    │
│                                                                                                                      │
│ Update HandleSubmit() last field:                                                                                    │
│ else if (ReferenceEquals(target, passwordRepeatTextField))                                                           │
│     SubmitRequested?.Invoke();  // was: Register()                                                                   │
│                                                                                                                      │
│ UI/Views/LoginRegister/SubViews/Dsgvo/Scripts/DsgvoView.cs                                                           │
│                                                                                                                      │
│ Remove:                                                                                                              │
│ - goBackToRegisterScreenLabel.RegisterCallback<ClickEvent>(GoBackToRegisterScreen) — Presenter wires                 │
│ - GoBackToRegisterScreen() method (calls static LoginRegisterScreenManager.PrivacyPolicyIsOpen?.Invoke(false))       │
│ - Unregister call from UnsubscribeFromEvents()                                                                       │
│                                                                                                                      │
│ Add:                                                                                                                 │
│ public Label GoBackLabel { get; private set; }                                                                       │
│                                                                                                                      │
│ Update SetupVisualElements():                                                                                        │
│ GoBackLabel = rootElement.Q<Label>("GoBackToRegisterScreenLabel");                                                   │
│                                                                                                                      │
│ SubscribeToEvents() and UnsubscribeFromEvents() become empty (no visual-only events in DsgvoView).                   │
│                                                                                                                      │
│ UI/Views/LoginRegister/Scripts/LoginRegisterScreenManager.cs                                                         │
│                                                                                                                      │
│ Remove:                                                                                                              │
│ - public static Action<bool> PrivacyPolicyIsOpen — replaced by entry point callbacks                                 │
│ - public static Action<bool> LoginScreenSelected — replaced by entry point callbacks                                 │
│ - LoginScreenSelected += ToggleScreens from SubscribeToEvents()                                                      │
│ - PrivacyPolicyIsOpen += ShowPrivacyPolicy from SubscribeToEvents()                                                  │
│ - LoginScreenSelected -= ToggleScreens from UnsubscribeFromEvents()                                                  │
│ - PrivacyPolicyIsOpen -= ShowPrivacyPolicy from UnsubscribeFromEvents()                                              │
│ - DataManager.Instance?.CurrentUser == null check + LocalizationUtility.ApplySystemLocale() → moved to entry point   │
│                                                                                                                      │
│ Change to public:                                                                                                    │
│ public void SwitchToLoginView()    { ... }   // was private                                                          │
│ public void SwitchToRegisterView() { ... }   // was private                                                          │
│ public void ShowPrivacyPolicy(bool show) { ... }   // was private                                                    │
│                                                                                                                      │
│ Expose sub-view instances for entry point:                                                                           │
│ public LoginView    LoginView    => loginView;                                                                       │
│ public RegisterView RegisterView => registerView;                                                                    │
│ public DsgvoView    DsgvoView    => dsgvoView;                                                                       │
│                                                                                                                      │
│ Keep:                                                                                                                │
│ - SwitchToLoginView(), SwitchToRegisterView(), ShowPrivacyPolicy() logic — pure view routing                         │
│ - quitButton.clicked += QuitButtonClicked — view-level quit handling                                                 │
│ - loginView.SubscribeToEvents() etc. in SubscribeToEvents() — wires visual events                                    │
│ - ToggleScreens() can be removed (now called directly by entry point via SwitchToX())                                │
│                                                                                                                      │
│ ---                                                                                                                  │
│ UILoginMainMenuLoader — Remove from Scene (Manual)                                                                   │
│                                                                                                                      │
│ Keep Scripts/GUI/UILoginMainMenuLoader.cs. In Unity Editor, ConsultationRoom scene:                                  │
│                                                                                                                      │
│ Why "static" = prefab instances dragged into the scene                                                               │
│                                                                                                                      │
│ UILoginMainMenuLoader called Instantiate(loginRegisterUI, transform) at runtime, creating                            │
│ GameObjects on demand and then Destroy()ing them — the UIDocument GameObjects only existed                           │
│ transiently while needed.                                                                                            │
│                                                                                                                      │
│ The new approach is simpler: drag the prefab into the ConsultationRoom scene in the Editor.                          │
│ This creates a prefab instance that is saved in the scene file and always present when the                           │
│ scene loads. ConsultationRoomEntryPoint then just calls SetIsVisible(true/false) on the already-                     │
│ loaded rootVisualElement — no Instantiate, no Destroy, no pooling.                                                   │
│                                                                                                                      │
│ You absolutely get a real UIDocument instance — it's on the prefab's root GameObject in the                          │
│ scene hierarchy, just like any other scene component you reference in [SerializeField] fields.                       │
│                                                                                                                      │
│ Steps                                                                                                                │
│                                                                                                                      │
│ 1. Remove UILoginMainMenuLoader component from its GameObject (or delete the GameObject if                           │
│ it has no other components). The prefabs it referenced still exist and can be dragged into the                       │
│ scene in the next steps.                                                                                             │
│ 2. LoginRegister UIDocument: If not already a scene object, drag the LoginRegister UI prefab                         │
│ into the ConsultationRoom scene. Verify the resulting scene GameObject has:                                          │
│   - UIDocument component pointing at LoginRegisterScreen.uxml                                                        │
│   - LoginRegisterScreenManager MonoBehaviour (required by [RequireComponent(UIDocument)])                            │
│   - UIPanelSettingsSwitcher if screen-space/world-space switching is needed                                          │
│   - GameObject is active so UIManager.OnEnable() fires on scene load                                                 │
│ 3. MainMenu UIDocument: Drag the MainMenu UI prefab into the scene. Verify it has:                                   │
│   - UIDocument component pointing at the MainMenu UXML                                                               │
│   - MainMenuScreenManager MonoBehaviour                                                                              │
│   - GameObject is active (its rootVisualElement will be toggled by the entry point)                                  │
│ 4. ConsultationRoomScope: Add ConsultationRoomScope MonoBehaviour to a scene GameObject.                             │
│ In the Inspector drag-assign:                                                                                        │
│   - loginDoc → the UIDocument component on the LoginRegister scene instance                                          │
│   - mainMenuDoc → the UIDocument component on the MainMenu scene instance                                            │
│   - loginRegisterScreenManager → the LoginRegisterScreenManager component on the LoginRegister scene instance        │
│ 5. Set ConsultationRoomScope.ParentScope → RootLifetimeScope in the Inspector.                                       │
│                                                                                                                      │
│ ---                                                                                                                  │
│ Unit Tests (Phase B)                                                                                                 │
│                                                                                                                      │
│ Tests/Authentication/MockSessionService.cs — hand-rolled, ISessionService                                            │
│ Tests/Authentication/MockUserRepository.cs — hand-rolled, IUserRepository                                            │
│                                                                                                                      │
│ Tests/Authentication/SessionServiceTests.cs — 10 NUnit, #if UNITY_EDITOR, .GetAwaiter().GetResult():                 │
│ - Happy path: Ok, fires OnLoggedIn, sets CurrentUser                                                                 │
│ - Fallback: GetByUsername null → creates User from credentials tuple                                                 │
│ - Unknown user → InvalidCredentials                                                                                  │
│ - Wrong password → InvalidCredentials                                                                                │
│ - Repository throws → ServerError                                                                                    │
│ - Legacy hashed-username migration fires                                                                             │
│ - Legacy migration skipped when plain username matches                                                               │
│ - Logout: clears user, fires OnLoggedOut                                                                             │
│                                                                                                                      │
│ Tests/Authentication/LoginPresenterTests.cs:                                                                         │
│ - SubmitAsync_ValidCredentials_ReturnsOk                                                                             │
│ - SubmitAsync_InvalidCredentials_ReturnsFail                                                                         │
│ - SubmitAsync_ForwardsUsernameAndPassword                                                                            │
│                                                                                                                      │
│ No new .asmdef — same #if UNITY_EDITOR convention as export tests.                                                   │
│                                                                                                                      │
│ ---                                                                                                                  │
│ File Summary                                                                                                         │
│                                                                                                                      │
│ ┌──────────────────────────────────────────────────────────────────┬─────────────────────────────────────────┐       │
│ │                               File                               │                 Action                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ GUI/ProjectConstants.cs                                          │ Modify — add StringTableAuth = "Auth"   │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ Features/Authentication/LoginViewModel.cs                        │ Create                                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ Features/Authentication/RegisterViewModel.cs                     │ Create                                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ Features/Authentication/LoginPresenter.cs                        │ Create                                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ Features/Authentication/RegisterPresenter.cs                     │ Create                                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ Features/Authentication/DsgvoPresenter.cs                        │ Create                                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ Scripts/Scopes/ConsultationRoomScope.cs                          │ Create                                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ Scripts/Scopes/ConsultationRoomEntryPoint.cs                     │ Create                                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ UI/Views/LoginRegister/SubViews/Login/Scripts/LoginView.cs       │ Modify                                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ UI/Views/LoginRegister/SubViews/Register/Scripts/RegisterView.cs │ Modify                                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ UI/Views/LoginRegister/SubViews/Dsgvo/Scripts/DsgvoView.cs       │ Modify                                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ UI/Views/LoginRegister/Scripts/LoginRegisterScreenManager.cs     │ Modify                                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ UI/Views/LoginRegister/SubViews/Login/UXML/LoginView.uxml        │ Modify — update localization table+keys │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ UI/Views/LoginRegister/SubViews/Register/UXML/RegisterView.uxml  │ Modify — update localization table+keys │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ UI/Views/LoginRegister/SubViews/Dsgvo/UXML/DsgvoView.uxml        │ Modify — update localization table+keys │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ Tests/Authentication/MockSessionService.cs                       │ Create                                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ Tests/Authentication/MockUserRepository.cs                       │ Create                                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ Tests/Authentication/SessionServiceTests.cs                      │ Create                                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ Tests/Authentication/LoginPresenterTests.cs                      │ Create                                  │       │
│ ├──────────────────────────────────────────────────────────────────┼─────────────────────────────────────────┤       │
│ │ Scripts/GUI/UILoginMainMenuLoader.cs                             │ Keep file; remove component from scene  │       │
│ └──────────────────────────────────────────────────────────────────┴─────────────────────────────────────────┘       │
│                                                                                                                      │
│ ---                                                                                                                  │
│ Verification                                                                                                         │
│                                                                                                                      │
│ 1. Project compiles without errors                                                                                   │
│ 2. Play ConsultationRoom scene → login UI visible; enter credentials → main menu shows                               │
│ 3. Enter wrong credentials → localized error message appears, login button re-enables                                │
│ 4. Register flow: DSGVO toggle error visual shows if unchecked; successful register → main menu                      │
│ 5. Back from DSGVO → register view                                                                                   │
│ 6. Test Runner → EditMode → SessionServiceTests + LoginPresenterTests → all green   