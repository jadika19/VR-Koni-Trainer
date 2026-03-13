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

        /// <summary>Inserts a new user into the database.</summary>
        void Insert(User user);

        /// <summary>Updates the data of an existing user.</summary>
        void Update(User user);

        /// <summary>Deletes the user with the given username.</summary>
        void Delete(string username);

        /// <summary>Returns true if the username is already taken.</summary>
        bool UsernameExists(string username);
    }
}
