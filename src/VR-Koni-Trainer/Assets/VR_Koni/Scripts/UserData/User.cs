using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;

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
        public SecureString Username { get; set; } // ! Temp fix for export
        public List<Surgery> Surgeries;

        /// <summary>
        /// Gets or sets the user preferences.
        /// </summary>
        public UserPreferences Preferences { get; set; }

        /// <summary>
        /// <c>User</c> constructs an instance of the class User, could either be used manual or by creating an instance from the DB.
        /// </summary>
        /// <param name="clearname">Username.</param>
        /// <param name="clearUserPassword">Password of the User.</param>
        /// <param name="privilege">UserPrivileges of the User. Admin or normal User</param>
        /// <param name="surgeries">List of all Surgeries by the User.
        /// If the Surgeries don't exist at the moment of creation, use the default argument</param>
        /// <param name="needsUpdate">Shows that local (unity) data isn't synced with the DataBase.
        /// <param name="userPreference"> denotes the preferences of this user</param>
        /// If created manually, use the default argument.</param>
        public User(
            string clearname,
            UserPrivileges privilege,
            [CanBeNull] UserPreferences userPreference = null
        )
        {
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
        /// <param name="surgery">Surgery that needs to be added.</param>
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
