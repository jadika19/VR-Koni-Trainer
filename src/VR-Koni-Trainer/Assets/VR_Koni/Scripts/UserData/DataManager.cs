using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Threading.Tasks;
using Mono.Data.Sqlite;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using VR_Koni.Localization;

namespace VR_Koni.UserData
{
    public class DataManager
    {
        private static DataManager instance;

        public static DataManager Instance {
            get {
                if (instance == null) {
                    instance = new DataManager();
                    
                    // if (!File.Exists(dbPath)) {
                    //     Debug.LogWarning($"File {dbPath} not found!");
                    //     string crebas = Resources.Load<TextAsset>("crebas.sql").text;

                    //     using IDbConnection con = instance.OpenConnection();
                    //     ExecuteQuery(con, crebas);
                    // }

                    string crebas = Resources.Load<TextAsset>("crebas.sql").text;
                    using IDbConnection con = instance.OpenConnection();

                    try
                    {
                        Debug.Log($"DataManager: Try");
                        ExecuteQuery(con, "SELECT onboarding_completed FROM user_preferences LIMIT 1");
                    }
                    catch (Exception e)
                    {
                        Debug.Log($"DataManager: Catch - {e.Message}");
                        ExecuteQuery(con, "ALTER TABLE user_preferences ADD COLUMN onboarding_completed INTEGER DEFAULT 0;");
                    }
                    
                    ExecuteQuery(con, crebas);

                    if (!Directory.Exists(surgeryDataPath)) {
                        Debug.LogWarning($"Folder {surgeryDataPath} did not exist. Previous Surgeries might be partially unavailable");
                        Directory.CreateDirectory(surgeryDataPath);
                    }

                    instance.LoadAdminOperationSettings();
                }
                return instance;
            }
        }
        
        public User CurrentUser { get; private set; }
        public const string DEBUG_USER_NAME = "debug";
        public static readonly string dbPath = Path.Combine(Application.persistentDataPath, "koni.sqlite");
        public static readonly string surgeryDataPath = Path.Combine(Application.persistentDataPath, "surgeries");

        public AdminOperationSettings AdminSettings { get; private set; }

        private DataManager() { }
        
        private IDbConnection OpenConnection(string customDbPath = "") {
            string dbUri = string.IsNullOrEmpty(customDbPath) ? $"URI=file:{dbPath}" : $"URI=file:{customDbPath}";
            IDbConnection dbConnection = new SqliteConnection(dbUri);
            dbConnection.Open();
            return dbConnection;
        }
        
        private void CloseAllConnections()
        {
            // Clear any cached connections
            SqliteConnection.ClearAllPools();
    
            // Force garbage collection to clean up any lingering connections
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        private static IDataReader ExecuteQuery(IDbConnection con, string query) {
            IDbCommand command = con.CreateCommand();
            command.CommandText = query;
            IDataReader dataReader = command.ExecuteReader();
            return dataReader;
        }
        
        public async Task<bool> PrepareForUpload()
        {
            try
            {
                CloseAllConnections();
        
                // Wait a brief moment for file handles to release
                await Task.Delay(100);
        
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to prepare database for upload: {ex.Message}");
                return false;
            }
        }

        private void LoadAdminOperationSettings()
        {
            using IDbConnection con = OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = AdminOperationSettings.SQLSelectByIdQuery();

            AddParams(cmd, new Dictionary<string, object> {
                ["@id"] = AdminOperationSettings.SINGLETON_ID
            });

            using IDataReader reader = cmd.ExecuteReader();
            if (reader.Read()) {
                AdminSettings = new AdminOperationSettings(reader);
            } else {
                Debug.LogError("admin_operation_settings is missing!");
                AdminSettings = new AdminOperationSettings(); // fallback
            }
        }

        public void SaveAdminOperationSettings()
        {
            if (AdminSettings == null) return;

            using IDbConnection con = OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = AdminOperationSettings.SQLUpdateQuery();

            AddParams(cmd, AdminSettings.GetSqlParameters());
            cmd.ExecuteNonQuery();
        }

        public bool CreateUser(string username, string password) {
            using IDbConnection con = OpenConnection();
            try {
                using (IDbCommand cmd = con.CreateCommand()) {
                    cmd.CommandText = User.SQL_POST_QUERY;
                    AddParams(cmd, new Dictionary<string, object> {
                        ["@username"] = username,
                        ["@password"] = new SecureString(password).Hashed,
                        ["@privilege"] = (int) User.UserPrivileges.Participant
                    });
                    cmd.ExecuteNonQuery();
                }

                using (IDbCommand cmd = con.CreateCommand()) {
                    cmd.CommandText = @"
                        INSERT INTO user_preferences (username, language)
                        VALUES (@username, @language);";
                    AddParams(cmd, new Dictionary<string, object>
                    {
                        ["@username"] = username,
                        ["@language"] = LocalizationUtility.GetLocaleCode()
                    });
                    cmd.ExecuteNonQuery();
                }

                return true;
            }
            catch (SqliteException exp) {
                Debug.LogWarning($"Failed to create user {username}: {exp.Message}");
                return false;
            }
        }
        
       public bool LogInUser(string clearname, string password) {
            using IDbConnection con = OpenConnection();
            string hashedName = new SecureString(clearname).Hashed;

            try {
                bool isHashedUser = false;
                string storedUsername = null;
                SecureString storedHashedPw = null;
                User.UserPrivileges privilege = User.UserPrivileges.Participant;
                
                using (IDbCommand cmd = con.CreateCommand()) {
                    cmd.CommandText = @"
                        SELECT username, password, privilege
                        FROM user
                        WHERE username = @username;
                    ";
                    AddParams(cmd, new Dictionary<string, object> { ["@username"] = hashedName });

                    using (IDataReader reader = cmd.ExecuteReader()) {
                        if (reader.Read()) {
                            isHashedUser = true;
                            storedUsername = reader.GetString(0);
                            storedHashedPw = new SecureString(reader.GetString(1), true);
                            privilege = (User.UserPrivileges)reader.GetInt16(2);
                        }
                    }
                }
                
                if (storedUsername == null) {
                    using (IDbCommand cmd = con.CreateCommand()) {
                        cmd.CommandText = @"
                            SELECT username, password, privilege
                            FROM user
                            WHERE username = @username;
                        ";
                        AddParams(cmd, new Dictionary<string, object> { ["@username"] = clearname });

                        using (IDataReader reader = cmd.ExecuteReader()) {
                            if (reader.Read()) {
                                storedUsername = reader.GetString(0);
                                storedHashedPw = new SecureString(reader.GetString(1), true);
                                privilege = (User.UserPrivileges)reader.GetInt16(2);
                                isHashedUser = false;
                            }
                        }
                    }
                }
                
                if (storedUsername != null && storedHashedPw != null && storedHashedPw.CheckString(password)) {
                    UserPreferences preferences;
                    using (IDbCommand prefCmd = con.CreateCommand()) {
                        prefCmd.CommandText = $@"
                            SELECT {UserPreferences.SQL_SELECT_HEADER}
                            FROM user_preferences
                            WHERE username = @username;
                        ";
                        AddParams(prefCmd, new Dictionary<string, object> { ["@username"] = storedUsername });

                        using (IDataReader prefReader = prefCmd.ExecuteReader()) {
                            preferences = prefReader.Read() ? new UserPreferences(prefReader) : new UserPreferences();
                        }
                    }
                    
                    CurrentUser = new User(clearname, privilege, preferences);
                    CurrentUser.Surgeries = FetchSurgeriesForUser(storedUsername);

                    UpdatePreferencesInGame(preferences);

                    // Migration from old hashed usernames to plain text usernames
                    if (isHashedUser) {
                        using (IDbCommand cmd = con.CreateCommand()) {
                            cmd.CommandText = @"
                                UPDATE user SET username = @newUsername WHERE username = @oldUsername;
                                UPDATE user_preferences SET username = @newUsername WHERE username = @oldUsername;
                                UPDATE surgery SET username = @newUsername WHERE username = @oldUsername;
                            ";
                            AddParams(cmd, new Dictionary<string, object>
                            {
                                ["@newUsername"] = clearname,
                                ["@oldUsername"] = hashedName
                            });
                            cmd.ExecuteNonQuery();
                        }
                    }

                    return true;
                }
            }
            catch (Exception ex) {
                Debug.LogError($"Error during login: {ex.Message}");
            }

            return false;
        }
        
        private void UpdatePreferencesInGame(UserPreferences preferences) {
            if (string.IsNullOrWhiteSpace(preferences.PreferredLanguage))
            {
                preferences.PreferredLanguage = LocalizationUtility.GetSystemLocaleCode();
            }

            Locale currentLocale = LocalizationSettings.AvailableLocales?.GetLocale(preferences.PreferredLanguage)
                                   ?? Locale.CreateLocale(preferences.PreferredLanguage);
            LocalizationUtility.ApplyLocale(currentLocale);
            AudioListener.volume = (float)preferences.PreferredVolume;
        }

        public void LogOutCurrentUser()
        {
            CurrentUser = null;
        }
        
        
        private List<Surgery> FetchSurgeriesForUser(string username) {
            string query = $@"
                SELECT {Surgery.SQL_SELECT_HEADER}
                FROM surgery
                WHERE surgery.username = '{username}'
                ORDER BY timestamp ASC;
            ";
            List<Surgery> surgeryList = new();

            using IDbConnection con = OpenConnection();
            IDataReader result = ExecuteQuery(con, query);
            
            while (result.Read()) {
                surgeryList.Add(new Surgery(result));
            }

            return surgeryList;
        }
        
        public void LogInDebugUser()
        {
            if (!LogInUser(DEBUG_USER_NAME, DEBUG_USER_NAME))
            {
                CreateUser(DEBUG_USER_NAME, DEBUG_USER_NAME);
            }

            LogInUser(DEBUG_USER_NAME, DEBUG_USER_NAME);
        }
        
        // TODO: Dictionary<string, object> move to UserPreferences
        public bool WriteCurrentUserPreferences() {
            if (CurrentUser == null) return false; // ! TODO Temp fix because for some reason this is part of WriteCurrentUser() which calls this is part of the GameManager::UpdateGameState ... why grrr

            try
            {
                using IDbConnection con = OpenConnection();

                Dictionary<string, object> parameters = new()
                {
                    ["@username"] = CurrentUser.Username,
                    ["@language"] = CurrentUser.Preferences.PreferredLanguage,
                    ["@volume"] = CurrentUser.Preferences.PreferredVolume,
                    ["@is_left_handed"] = CurrentUser.Preferences.IsLeftHanded,
                    ["@mirror_movement_controls"] = CurrentUser.Preferences.MirrorMovementControls,
                    ["@patient_height"] = CurrentUser.Preferences.PatientHeight,
                    ["@person_height"] = CurrentUser.Preferences.PersonHeight,
                    ["@magnifier_zoom"] = CurrentUser.Preferences.MagnifierZoom,
                    ["@onboarding_completed"] = CurrentUser.Preferences.IsOnboardingCompleted
                };

                using IDbCommand cmd = con.CreateCommand();
                cmd.CommandText = UserPreferences.UPSERT_QUERY;
                AddParams(cmd, parameters);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex) when (ex is SqliteException)
            {
                return false;
            }
            return true;
        }


        private void AddParams(IDbCommand cmd, Dictionary<string, object> parameters) {
            foreach (var kvp in parameters) {
                var param = cmd.CreateParameter();
                param.ParameterName = kvp.Key;
                param.Value = kvp.Value ?? DBNull.Value;
                cmd.Parameters.Add(param);
            }
        }
        
        
        public List<Surgery> GetAllSurgeriesExceptAdmin()
        {
            List<Surgery> allSurgeries = new();
            using IDbConnection con = OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = $"SELECT {Surgery.SQL_SELECT_HEADER} FROM surgery WHERE username != 'admin' ORDER BY username;";
            IDataReader result = cmd.ExecuteReader();

            while (result.Read())
            {
                allSurgeries.Add(new Surgery(result));
            }

            return allSurgeries;
        }

        public void WriteSurgery(Surgery s)
        {
            using IDbConnection con = OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = Surgery.SQLPostQuery();
            AddParams(cmd, s.GetSqlParameters());
            cmd.ExecuteNonQuery();
            
            cmd.CommandText = "SELECT last_insert_rowid();";
            s.Id = Convert.ToInt32(cmd.ExecuteScalar()); //TODO find better way to pass id to surgery

            CurrentUser?.AddSurgery(s);
        }
    }
}
