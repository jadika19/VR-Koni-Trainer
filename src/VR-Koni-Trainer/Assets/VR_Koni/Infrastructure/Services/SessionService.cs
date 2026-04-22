using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Domain;

namespace VR_Koni.Infrastructure.Services
{
    /// <summary>
    /// Manages the login state of the current user and fires events on state changes.
    /// Password verification uses SHA256 to match the SecureString hashing used at registration.
    /// </summary>
    public class SessionService : ISessionService
    {
        private readonly IUserRepository userRepo;
        private readonly IPreferencesRepository prefsRepo;

        /// <inheritdoc/>
        public event Action<User> OnLoggedIn;

        /// <inheritdoc/>
        public event Action OnLoggedOut;

        /// <inheritdoc/>
        public User CurrentUser { get; private set; }

        /// <inheritdoc/>
        public bool IsLoggedIn => CurrentUser != null;

        public SessionService(IUserRepository userRepo, IPreferencesRepository prefsRepo)
        {
            this.userRepo  = userRepo;
            this.prefsRepo = prefsRepo;
        }

        /// <inheritdoc/>
        public Task<LoginResult> LoginAsync(string username, string password)
        {
            try
            {
                (string storedUsername, string hashedPassword, User.UserPrivileges privilege)? credentials = userRepo.FindCredentials(username);
                if (credentials == null)
                    return Task.FromResult(LoginResult.Fail("InvalidCredentials"));

                (string storedUsername, string hashedPassword, User.UserPrivileges privilege) = credentials.Value;

                if (ToSHA256(password) != hashedPassword)
                    return Task.FromResult(LoginResult.Fail("InvalidCredentials"));

                // Migrate legacy hashed username to plain text on first successful login.
                if (storedUsername != username)
                    userRepo.MigrateHashedUsername(storedUsername, username);

                User user = userRepo.GetByUsername(username)
                         ?? new User(username, privilege);
                user.Preferences = prefsRepo.GetForUser(username);
                CurrentUser = user;
                OnLoggedIn?.Invoke(user);
                return Task.FromResult(LoginResult.Ok(user));
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SessionService] Login error: {ex.Message}");
                return Task.FromResult(LoginResult.Fail("ServerError"));
            }
        }

        /// <inheritdoc/>
        public void Logout()
        {
            CurrentUser = null;
            OnLoggedOut?.Invoke();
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
