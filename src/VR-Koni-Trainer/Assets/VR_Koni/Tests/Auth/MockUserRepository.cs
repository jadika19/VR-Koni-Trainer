#if UNITY_EDITOR
using System.Collections.Generic;
using System;
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;

namespace VR_Koni.Tests.Authentication
{
    public class MockUserRepository : IUserRepository
    {
        private readonly Dictionary<string, (string hashedPassword, User.UserPrivileges privilege)> store = new();
        private readonly Dictionary<string, User> users = new();

        /// <summary>Set to throw from any method.</summary>
        public Exception ShouldThrow { get; set; }

        public string MigratedFrom { get; private set; }
        public string MigratedTo   { get; private set; }

        public void Seed(string username, string hashedPassword,
                         User.UserPrivileges privilege = User.UserPrivileges.Participant)
        {
            store[username]  = (hashedPassword, privilege);
            users[username]  = new User(username, privilege);
        }

        /// <summary>Seeds credentials without a user row, so GetByUsername returns null.</summary>
        public void SeedCredentialsOnly(string username, string hashedPassword,
                                        User.UserPrivileges privilege = User.UserPrivileges.Participant)
        {
            store[username] = (hashedPassword, privilege);
            // deliberately not adding to users dict
        }

        public User GetByUsername(string username)
        {
            MaybeThrow();
            users.TryGetValue(username, out User u);
            return u;
        }

        public IReadOnlyList<User> GetAll()
        {
            MaybeThrow();
            return new List<User>(users.Values);
        }

        public (string storedUsername, string hashedPassword, User.UserPrivileges privilege)? FindCredentials(string plainUsername)
        {
            MaybeThrow();
            if (store.TryGetValue(plainUsername, out var creds))
                return (plainUsername, creds.hashedPassword, creds.privilege);
            return null;
        }

        public void Insert(User user, string hashedPassword)
        {
            MaybeThrow();
            store[user.Username]  = (hashedPassword, user.Privileges);
            users[user.Username]  = user;
        }

        public void Update(User user)
        {
            MaybeThrow();
            if (store.TryGetValue(user.Username, out var creds))
                store[user.Username] = (creds.hashedPassword, user.Privileges);
        }

        public void Delete(string username)
        {
            MaybeThrow();
            store.Remove(username);
            users.Remove(username);
        }

        public bool UsernameExists(string username)
        {
            MaybeThrow();
            return store.ContainsKey(username);
        }

        public void MigrateHashedUsername(string hashedUsername, string plainUsername)
        {
            MaybeThrow();
            MigratedFrom = hashedUsername;
            MigratedTo   = plainUsername;

            if (store.TryGetValue(hashedUsername, out var creds))
            {
                store.Remove(hashedUsername);
                store[plainUsername] = creds;
            }
            if (users.TryGetValue(hashedUsername, out User u))
            {
                users.Remove(hashedUsername);
                users[plainUsername] = u;
            }
        }

        private void MaybeThrow()
        {
            if (ShouldThrow != null)
                throw ShouldThrow;
        }
    }
}
#endif
