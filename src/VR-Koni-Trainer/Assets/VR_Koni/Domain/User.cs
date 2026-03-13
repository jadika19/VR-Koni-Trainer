using System;
using System.Collections.Generic;

namespace VR_Koni.Domain
{
    [Serializable]
    public class User
    {
        public enum UserPrivileges { Participant, Admin }

        public UserPrivileges  Privileges  { get; private set; }
        public string          Username    { get; private set; }
        public List<Surgery>   Surgeries { get; set; } = new();
        public UserPreferences Preferences { get; set; }

        public const string SQL_POST_QUERY = @"
            INSERT INTO user (username, password, privilege)
            VALUES (@username, @password, @privilege);";

        public User(string username, UserPrivileges privilege, UserPreferences preferences = null)
        {
            Username    = username;
            Privileges  = privilege;
            Preferences = preferences ?? new UserPreferences();
        }

        public void AddSurgery(Surgery surgery)
        {
            surgery.Username = Username;
            Surgeries.Add(surgery);
        }

        public bool IsAdmin() => Privileges == UserPrivileges.Admin;
        public bool IsUser()  => Privileges == UserPrivileges.Participant;
    }
}
