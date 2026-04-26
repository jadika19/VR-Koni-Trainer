using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.UI.Views.LoginRegister.SubViews.Register.Scripts;

namespace VR_Koni.UI.Auth
{
    public class RegisterPresenter : IDisposable
    {
        private readonly ISessionService session;
        private readonly IUserRepository userRepo;
        private readonly RegisterState state;

        private RegisterView view;
        private Action onRegisterSuccess;

        private EventCallback<ClickEvent> onShowDsgvoClicked;
        private EventCallback<ClickEvent> onGoToLoginClicked;

        private readonly LocalizedString dsgvoNotAcceptedMsg = new()
        {
            TableReference      = ProjectConstants.StringTableAuth,
            TableEntryReference = "AcceptTermsRequired"
        };

        private readonly LocalizedString fieldsRequiredMsg = new()
        {
            TableReference      = ProjectConstants.StringTableAuth,
            TableEntryReference = "FieldsRequired"
        };

        private readonly LocalizedString passwordMismatchMsg = new()
        {
            TableReference      = ProjectConstants.StringTableAuth,
            TableEntryReference = "PasswordMismatch"
        };

        private readonly LocalizedString usernameTakenMsg = new()
        {
            TableReference      = ProjectConstants.StringTableAuth,
            TableEntryReference = "UsernameTaken"
        };

        public RegisterPresenter(ISessionService session, IUserRepository userRepo, RegisterState state)
        {
            this.session   = session;
            this.userRepo  = userRepo;
            this.state = state;
        }

        public void Bind(RegisterView view, Action onGoToLogin, Action onShowDsgvo, Action onRegisterSuccess)
        {
            this.view            = view;
            this.onRegisterSuccess = onRegisterSuccess;

            view.RegisterButton.clicked += OnRegisterClicked;
            view.OnSubmitRequested        += OnRegisterClicked;

            onShowDsgvoClicked  = _ => onShowDsgvo?.Invoke();
            onGoToLoginClicked  = _ => onGoToLogin?.Invoke();

            view.ShowPrivacyPolicyLink.RegisterCallback(onShowDsgvoClicked);
            view.LinkToLoginLabel.RegisterCallback(onGoToLoginClicked);
        }

        private async void OnRegisterClicked()
        {
            try
            {
                state.ClearError();
                view.SetDsgvoToggleError(false);

                if (!view.DsgvoAccepted)
                {
                    view.SetDsgvoToggleError(true);
                    state.SetError(dsgvoNotAcceptedMsg.GetLocalizedString());
                    return;
                }

                if (string.IsNullOrWhiteSpace(view.Username) || string.IsNullOrEmpty(view.Password))
                {
                    state.SetError(fieldsRequiredMsg.GetLocalizedString());
                    return;
                }

                if (!view.Password.Equals(view.PasswordRepeat, StringComparison.Ordinal))
                {
                    state.SetError(passwordMismatchMsg.GetLocalizedString());
                    return;
                }

                if (userRepo.UsernameExists(view.Username))
                {
                    state.SetError(usernameTakenMsg.GetLocalizedString());
                    return;
                }

                state.SetLoading(true);

                string hashedPassword = ToSHA256(view.Password);
                userRepo.Insert(new User(view.Username, User.UserPrivileges.Participant), hashedPassword);

                LoginResult result = await session.LoginAsync(view.Username, view.Password);
                state.SetLoading(false);

                if (result.Success)
                    onRegisterSuccess?.Invoke();
                else
                    state.SetError("Server error");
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
            view.RegisterButton.clicked -= OnRegisterClicked;
            view.OnSubmitRequested        -= OnRegisterClicked;
            if (view.ShowPrivacyPolicyLink != null)
                view.ShowPrivacyPolicyLink.UnregisterCallback(onShowDsgvoClicked);
            if (view.LinkToLoginLabel != null)
                view.LinkToLoginLabel.UnregisterCallback(onGoToLoginClicked);
            view = null;
            onRegisterSuccess = null;
            onShowDsgvoClicked = null;
            onGoToLoginClicked = null;
        }

        private static string ToSHA256(string s)
        {
            using SHA256 sha256 = SHA256.Create();
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(s));
            StringBuilder sb = new StringBuilder();
            foreach (byte b in bytes)
            {
                sb.Append(b.ToString("x2"));
            }

            return sb.ToString();
        }
    }
}
