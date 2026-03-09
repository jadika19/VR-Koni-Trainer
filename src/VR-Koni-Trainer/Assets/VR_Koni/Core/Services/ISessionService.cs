using System;
using System.Threading.Tasks;
using VR_Koni.Domain;

namespace VR_Koni.Core.Services
{
    /// <summary>
    /// Defines login/logout operations and holds the state of the currently logged-in user.
    /// </summary>
    public interface ISessionService
    {
        /// <summary>Fired after a user has successfully logged in.</summary>
        event Action<User> OnLoggedIn;

        /// <summary>Fired after a user has logged out.</summary>
        event Action OnLoggedOut;

        /// <summary>The currently logged-in user. Null when not logged in.</summary>
        User CurrentUser { get; }

        /// <summary>Returns true if a user is currently logged in.</summary>
        bool IsLoggedIn { get; }

        /// <summary>Validates the credentials and logs the user in on success.</summary>
        Task<LoginResult> LoginAsync(string username, string password);

        /// <summary>Logs out the current user and fires the LoggedOut event.</summary>
        void Logout();
    }
}
