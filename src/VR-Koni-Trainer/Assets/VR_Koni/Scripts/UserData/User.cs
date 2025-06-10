using System;
using System.Collections.Generic;

namespace VR_Koni.UserData
{
    /// <summary>
    /// Class <c>User</c> models a user that can train some surgeries in the simulator.
    /// </summary>
    [Serializable]
    public class User
    {
        public enum UserPrivileges
        {
            Guest,
            Participant,
            Admin,
        }

        public UserPrivileges Privileges { get; private set; }
        public string Clearname { get; private set; }
        public SecureString Username { get; private set; }
        public List<Surgery> Surgeries;
        public const string SQL_POST_QUERY = @"
            INSERT INTO user (username, password, privilege)
            VALUES (@username, @password, @privilege);";

        /// <summary>
        /// Gets or sets the user preferences.
        /// </summary>
        public UserPreferences Preferences { get; set; }

        /// <summary>
        /// <c>User</c> constructs an instance of the class User, could either be used manual or by creating an instance from the DB.
        /// </summary>
        public User(string clearname, UserPrivileges privilege, UserPreferences userPreference = null) {
            Privileges = privilege;
            Username = new SecureString(clearname);
            Clearname = clearname;
            Surgeries = new List<Surgery>();
            Preferences = userPreference ?? new UserPreferences();
        }

        /// <summary>
        /// <c>Guest</c> creates a new User with Guest-role.
        /// </summary>
        public static User CreateGuest() {
            return new User("Guest", UserPrivileges.Guest);
        }

        /// <summary>
        /// <c>AddSurgery</c> adds a new Surgery to the surgeries of the User.
        /// </summary>
        public void AddSurgery(Surgery surgery)
        {
            if (Privileges != UserPrivileges.Guest)
            {
                surgery.Username = Username.ToString();
                Surgeries.Add(surgery);
            }
        }

        public bool IsGuest() => Privileges == UserPrivileges.Guest;

        public bool IsAdmin() => Privileges == UserPrivileges.Admin;

        public bool IsUser() => Privileges == UserPrivileges.Participant;
    }
}
