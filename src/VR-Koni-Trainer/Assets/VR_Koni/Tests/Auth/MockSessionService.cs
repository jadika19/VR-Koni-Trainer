#if UNITY_EDITOR
using System;
using System.Threading.Tasks;
using VR_Koni.Core.Services;
using VR_Koni.Domain;

namespace VR_Koni.Tests.Authentication
{
    public class MockSessionService : ISessionService
    {
        public event Action<User> OnLoggedIn;
        public event Action OnLoggedOut;

        public User CurrentUser { get; private set; }
        public bool IsLoggedIn  => CurrentUser != null;

        /// <summary>Configure the result to return from LoginAsync.</summary>
        public LoginResult ResultToReturn { get; set; } = LoginResult.Fail("InvalidCredentials");

        /// <summary>Set to throw an exception from LoginAsync.</summary>
        public Exception ShouldThrow { get; set; }

        public string LastUsername { get; private set; }
        public string LastPassword { get; private set; }
        public int    CallCount    { get; private set; }

        public Task<LoginResult> LoginAsync(string username, string password)
        {
            LastUsername = username;
            LastPassword = password;
            CallCount++;

            if (ShouldThrow != null)
                throw ShouldThrow;

            if (ResultToReturn.Success)
            {
                CurrentUser = ResultToReturn.User;
                OnLoggedIn?.Invoke(CurrentUser);
            }

            return Task.FromResult(ResultToReturn);
        }

        public void Logout()
        {
            CurrentUser = null;
            OnLoggedOut?.Invoke();
        }
    }
}
#endif
