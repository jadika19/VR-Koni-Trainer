using System;
using System.Collections.Generic;

namespace UserData
{
    /// <summary>
    /// Class <c>User</c> models a user that can train some surgeries in the simulator.
    /// </summary>
    
    [Serializable]
    public class User
    {
        public enum UserPrivileges
        {
            Participant,
            Guest,
            Admin,
        }

        private UserPrivileges privileges;

        public UserPrivileges Privileges
        {
            get => privileges;
        }
        
        private string username;
        public string Username
        {
            get => username;
        }
        
        private Password userPassword;
        public Password UserPassword
        {
            get => userPassword;
        }
        
        private List<Surgery> surgeries;
        public List<Surgery> Surgeries
        {
            get => surgeries;
        }

        private bool needsUpdate;

        public bool NeedsUpdate
        {
            get => needsUpdate;
            set => needsUpdate = value;
        }
        
        /// <summary>
        /// <c>User</c> constructs an instance of the class User, could either be used manual or by creating an instance from the DB.
        /// </summary>
        /// <param name="username">Username.</param>
        /// <param name="userPassword">Password of the User.</param>
        /// <param name="privileges">UserPrivileges of the User. Admin or normal User</param>
        /// <param name="surgeries">List of all Surgeries by the User.
        /// If the Surgeries don't exist at the moment of creation, use the default argument</param>
        /// <param name="needsUpdate">Shows that local (unity) data isn't synced with the DataBase.
        /// If created manually, use the default argument.</param>
        public User(string username, Password userPassword, UserPrivileges privileges = UserPrivileges.Guest ,List<Surgery> surgeries = null,
            bool needsUpdate = true)
        {
            this.privileges = privileges;
            this.username = username;
            this.userPassword = userPassword;
    
            this.surgeries = surgeries ?? new List<Surgery>();  //if surgeries is null instantiate new one
            
            this.needsUpdate = NeedsUpdate;
        }
        
        
        /// <summary>
        /// <c>Guest</c> creates a new User with Guest-role.
        /// </summary>
        static public User Guest()
        {
            return new User("guest", new Password("guest"));
        }
       
        /// <summary>
        /// <c>AddSurgery</c> adds a new Surgery to the surgeries of the User.
        /// </summary>
        /// <param name="surgery">Surgery that needs to be added.</param>
        public void AddSurgery(Surgery surgery)
        {
            //TODO: encrypted username
            surgery.Username = username;
            surgeries.Add(surgery);
        }
    }
}
