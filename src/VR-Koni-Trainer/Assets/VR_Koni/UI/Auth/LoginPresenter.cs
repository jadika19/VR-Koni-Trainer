using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.Features.Study;
using VR_Koni.UI.Views.LoginRegister.SubViews.Login.Scripts;

namespace VR_Koni.UI.Auth
{
    public class LoginPresenter : IDisposable
    {
        private readonly ISessionService session;
        private readonly LoginState state;

        private LoginView view;
        private Action onLoginSuccess;
        private EventCallback<ClickEvent> onRegisterLinkClicked;

        private readonly LocalizedString loginFailedMsg = new()
        {
            TableReference      = ProjectConstants.StringTableAuth,
            TableEntryReference = "LoginFailed"
        };

        public LoginPresenter(ISessionService session, LoginState state)
        {
            this.session   = session;
            this.state = state;
        }

        public void Bind(LoginView view, Action onGoToRegister, Action onLoginSuccess)
        {
            this.view           = view;
            this.onLoginSuccess = onLoginSuccess;
            view.LoginButton.clicked += OnLoginClicked;
            view.OnSubmitRequested     += OnLoginClicked;
            onRegisterLinkClicked = _ => onGoToRegister?.Invoke();
            view.RegisterLink.RegisterCallback(onRegisterLinkClicked);
        }

        /// <summary>Testable: call directly with a mock ISessionService.</summary>
        public Task<LoginResult> SubmitAsync(string username, string password)
            => session.LoginAsync(username, password);

        private async void OnLoginClicked()
        {
            try
            {
                state.ClearError();
                state.SetLoading(true);
                LoginResult result = await SubmitAsync(view.Username, view.Password);
                state.SetLoading(false);
                if (result.Success)
                {
                    StudyLogger.Enable(view.Username);
                    onLoginSuccess?.Invoke();
                }
                else
                {
                    state.SetError(result.Error == "InvalidCredentials"
                                           ? loginFailedMsg.GetLocalizedString()
                                           : "Server error");
                }
            }
            catch (Exception e)
            {
                state.SetLoading(false);
                Debug.LogException( e );
            }
        }

        public void Dispose()
        {
            if (view == null) return;
            view.LoginButton.clicked -= OnLoginClicked;
            view.OnSubmitRequested     -= OnLoginClicked;
            if (view.RegisterLink != null)
                view.RegisterLink.UnregisterCallback(onRegisterLinkClicked);
            view = null;
            onLoginSuccess = null;
            onRegisterLinkClicked = null;
        }
    }
}
