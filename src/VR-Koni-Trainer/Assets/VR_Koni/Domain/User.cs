using System;

namespace VR_Koni.Domain
{
    [Serializable]
    public class User
    {
        public enum UserPrivileges { Participant, Admin }

        public UserPrivileges  Privileges  { get; private set; }
        public string          Username    { get; private set; }
        public UserPreferences Preferences { get; set; }
        
        public User(string username, UserPrivileges privilege, UserPreferences preferences = null)
        {
            Username    = username;
            Privileges  = privilege;
            Preferences = preferences ?? new UserPreferences();
        }

        public bool IsAdmin() => Privileges == UserPrivileges.Admin;
        public bool IsUser()  => Privileges == UserPrivileges.Participant;
    }
}
