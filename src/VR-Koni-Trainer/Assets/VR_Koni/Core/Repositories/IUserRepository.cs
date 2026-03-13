using System.Collections.Generic;
using VR_Koni.Domain;

namespace VR_Koni.Core.Repositories
{
    /// <summary>
    /// Defines access to the user table in SQLite.
    /// </summary>
    public interface IUserRepository
    {
        /// <summary>Returns the user with the given username, or null if not found.</summary>
        User GetByUsername(string username);

        /// <summary>Returns all stored users.</summary>
        IReadOnlyList<User> GetAll();

        /// <summary>
        /// Looks up stored credentials for login. Tries the hashed form of the username first
        /// (legacy migration), then plain text. Returns null if no matching user exists.
        /// </summary>
        (string storedUsername, string hashedPassword, User.UserPrivileges privilege)? FindCredentials(string plainUsername);

        /// <summary>Inserts a new user and creates a default user_preferences row.</summary>
        void Insert(User user, string hashedPassword);

        /// <summary>Updates the privilege of an existing user.</summary>
        void Update(User user);

        /// <summary>Deletes the user with the given username.</summary>
        void Delete(string username);

        /// <summary>Returns true if the username is already taken.</summary>
        bool UsernameExists(string username);

        /// <summary>
        /// Renames all rows that reference the old hashed username to the plain-text username.
        /// Used once during login when a legacy hashed-username account is detected.
        /// </summary>
        void MigrateHashedUsername(string hashedUsername, string plainUsername);
    }
}
