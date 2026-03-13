using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Threading.Tasks;
using System.Linq;
using Mono.Data.Sqlite;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using VR_Koni.Domain;
using VR_Koni.Localization;
using VR_Koni.ScriptableObjects;

namespace VR_Koni.UserData
{
    public class DataManager
    {
        private static DataManager instance;
        
        public static DataManager Instance {
            get {
                if (instance == null) {
                    instance = new DataManager();

                    dbPath = Path.Combine(Application.persistentDataPath, "koni.sqlite");
                    surgeryDataPath = Path.Combine(Application.persistentDataPath, "surgeries");

                    instance.Patients = Resources.LoadAll<PatientSO>("UI/Patients").ToList();
                    instance.InitializeDatabase();
                    instance.SetSelectedPatient(instance.FetchSelectedPatientID());
                }
                return instance;
            }
        }


        public const int TARGET_DB_VERSION = 3;

        public User CurrentUser { get; private set; }

        [SerializeField]
        public List<PatientSO> Patients;
        public PatientSO selectedPatient { get; private set; }
        public const string DEBUG_USER_NAME = "debug";
        public static string dbPath {get; private set;}
        public static string surgeryDataPath {get; private set;}
        public AdminOperationSettings AdminSettings { get; private set; }

        public Texture2D cancerText;

        // private void Awake()
        // {
        //     if (Instance != null && Instance != this)
        //     {
        //         Debug.LogWarning("Duplicate DataManager found. Destroying this instance.");
        //         Destroy(gameObject);
        //         return;
        //     }

        //     Instance = this;
        //     DontDestroyOnLoad(gameObject);

        //     dbPath = Path.Combine(Application.persistentDataPath, "koni.sqlite");
        //     surgeryDataPath = Path.Combine(Application.persistentDataPath, "surgeries");

        //     InitializeDatabase();
        //     SetSelectedPatient(FetchSelectedPatient());
        // }

        public void SetSelectedPatient(int id, bool updateDB = false)
        {
            selectedPatient = Patients.FirstOrDefault(p => p.ID == id) ?? selectedPatient;
            cancerText = selectedPatient.CervixCancerTexture;
            if (updateDB)
            {
                using IDbConnection con = OpenConnection();
                try {
                    using (IDbCommand cmd = con.CreateCommand()) {
                        cmd.CommandText = "UPDATE admin_operation_settings SET selected_patient_so = @patientID;";
                        AddParams(cmd, new Dictionary<string, object> {
                            ["@patientID"] = selectedPatient.ID
                        });
                        cmd.ExecuteNonQuery();
                    }
                }
                catch (SqliteException exp) {
                    Debug.LogWarning($"Failed to update selected patient: {selectedPatient} with exception {exp.Data}");
                }
            }
        }


        public void SetKoniTexture(int id)
        {
            cancerText = Patients.First(p => p.ID == id).CervixCancerTexture;
        }

        private int FetchSelectedPatientID() {
            string query = $@"
                SELECT selected_patient_so
                FROM admin_operation_settings;
            ";
            using IDbConnection con = OpenConnection();
            IDataReader result = ExecuteQuery(con, query);

            int selectedPatientID = 0;
            
            while (result.Read()) {
                selectedPatientID = result.GetInt16(0);
            }

            return selectedPatientID;
        }

        private void InitializeDatabase()
        {
            bool dbExists = File.Exists(dbPath);

            using (IDbConnection con = OpenConnection())
            {
                if (dbExists) {
                    RunMigrations(con);
                } else {
                    string crebas = Resources.Load<TextAsset>("crebas.sql").text;
                    ExecuteNonQueryScript(con, crebas);
                    SetUserVersion(con, TARGET_DB_VERSION);
                }
            }

            if (!Directory.Exists(surgeryDataPath)) {
                Debug.LogWarning($"Folder {surgeryDataPath} did not exist. Previous Surgeries might be partially unavailable");
                Directory.CreateDirectory(surgeryDataPath);
            }

            LoadAdminOperationSettings();
        }

        private void RunMigrations(IDbConnection con)
        {
            int userVersion = GetUserVersion(con);

            while (userVersion < TARGET_DB_VERSION)
            {
                int nextVersion = userVersion + 1;
                MigrateDB(con, nextVersion);
                SetUserVersion(con, nextVersion);
                userVersion = nextVersion;
            }
        }

        private int GetUserVersion(IDbConnection con)
        {
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = "PRAGMA user_version;";
            object result = cmd.ExecuteScalar();
            return Convert.ToInt32(result);
        }

        private void SetUserVersion(IDbConnection con, int version)
        {
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = $"PRAGMA user_version = {version};";
            cmd.ExecuteNonQuery();
        }

        private void MigrateDB(IDbConnection con, int versionNumber)
        {
            switch (versionNumber)
            {
                case 1:
                    // V1 -> V2: add new Tables for admin_operation_settings and user_operation_settings
                    // add selected_patient_so to admin_operation_settings & user_operation_settings
                    // add onboarding_completed to user_preferences

                    using (IDbCommand cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
                            CREATE TABLE IF NOT EXISTS admin_operation_settings (
                                id INTEGER PRIMARY KEY CHECK (id = 1),
                                tool_too_deep                            BOOLEAN NOT NULL DEFAULT 1,
                                tool_handle_contact_with_donut           BOOLEAN NOT NULL DEFAULT 1,
                                tool_turned_on_inside                    BOOLEAN NOT NULL DEFAULT 1,
                                tool_turned_off_inside                   BOOLEAN NOT NULL DEFAULT 1,
                                tool_dropped_inside                      BOOLEAN NOT NULL DEFAULT 1,
                                tool_contact_with_cylinder_while_active  BOOLEAN NOT NULL DEFAULT 1,
                                tool_dropped_while_active                BOOLEAN NOT NULL DEFAULT 1,
                                wire_hit_wrong_object                    BOOLEAN NOT NULL DEFAULT 1,
                                surgery_took_too_long                    BOOLEAN NOT NULL DEFAULT 1,
                                tool_contact_with_speculum_while_active  BOOLEAN NOT NULL DEFAULT 1
                            );
                        ";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
                            CREATE TABLE IF NOT EXISTS user_operation_settings (
                                username                                 VARCHAR(256) PRIMARY KEY,
                                surgery_took_too_long                    BOOLEAN NOT NULL DEFAULT 1,
                                tool_too_deep                            BOOLEAN NOT NULL DEFAULT 1,
                                tool_handle_contact_with_donut           BOOLEAN NOT NULL DEFAULT 1,
                                tool_turned_on_inside                    BOOLEAN NOT NULL DEFAULT 1,
                                tool_turned_off_inside                   BOOLEAN NOT NULL DEFAULT 1,
                                tool_dropped_inside                      BOOLEAN NOT NULL DEFAULT 1,
                                tool_contact_with_cylinder_while_active  BOOLEAN NOT NULL DEFAULT 1,
                                tool_dropped_while_active                BOOLEAN NOT NULL DEFAULT 1,
                                wire_hit_wrong_object                    BOOLEAN NOT NULL DEFAULT 1,
                                CONSTRAINT fk_uops_user
                                    FOREIGN KEY (username) REFERENCES user(username) ON DELETE CASCADE
                            );
                            INSERT OR IGNORE INTO admin_operation_settings (id) VALUES (1);
                        ";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
                            ALTER TABLE admin_operation_settings
                            ADD COLUMN selected_patient_so INTEGER NOT NULL DEFAULT 1;
                        ";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
                            ALTER TABLE user_operation_settings
                            ADD COLUMN selected_patient_so INTEGER NOT NULL DEFAULT 1;
                        ";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
                            ALTER TABLE user_preferences ADD COLUMN onboarding_completed INTEGER DEFAULT 0;
                        ";
                        cmd.ExecuteNonQuery();

                    }
                    break;

                case 2:
                    using (IDbCommand cmd = con.CreateCommand())
                        {
                            cmd.CommandText = @"
                                ALTER TABLE surgery
                                ADD COLUMN koni_transform BLOB DEFAULT '(0.7816359,0.79655,0.0);(0.3535534,-0.6123724,0.3535534,0.6123724);(5.0,5.0,5.0)';
                                ";
                            cmd.ExecuteNonQuery();
                        }
                    break;
                case 3:
                    using (IDbCommand cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
                                ALTER TABLE user_preferences
                                ADD COLUMN nextcloud_url TEXT DEFAULT '';
                                ";
                        cmd.ExecuteNonQuery();
                    }
                    break;

                default:
                    Debug.LogWarning($"No migration defined for version {versionNumber}");
                    break;
            }
        }

        /// <summary>
        /// Executes a SQL script that may contain multiple statements and is not expected to return rows.
        /// </summary>
        private static void ExecuteNonQueryScript(IDbConnection con, string script)
        {
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = script;
            cmd.ExecuteNonQuery();
        }

        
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
            cmd.CommandText = AdminOperationSettings.SqlSelectByIdQuery();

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
            cmd.CommandText = AdminOperationSettings.SqlUpdateQuery();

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

        public void SortSurgeries(
            bool desc = false,
            Func<Surgery, object> orderBy = null)
        {
            Func<Surgery, object> actualOrder = orderBy ?? (s => s.Timestamp);
            CurrentUser.Surgeries = desc 
                ? CurrentUser.Surgeries.OrderByDescending(orderBy).ToList()
                : CurrentUser.Surgeries.OrderBy(orderBy).ToList();
        }
        
        
        private List<Surgery> FetchSurgeriesForUser(string username) {
            string query = $@"
                SELECT {Surgery.SQL_SELECT_HEADER}
                FROM surgery
                WHERE surgery.username = '{username}'
                ORDER BY Timestamp ASC;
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
                    ["@onboarding_completed"] = CurrentUser.Preferences.IsOnboardingCompleted,
                    ["@nextcloud_url"] = CurrentUser.Preferences.NextcloudUrl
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
        
        
        public List<Domain.Surgery> GetAllSurgeriesExceptAdmin()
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
            cmd.CommandText = Surgery.SqlPostQuery();
            AddParams(cmd, s.GetSqlParameters());
            cmd.ExecuteNonQuery();
            
            cmd.CommandText = "SELECT last_insert_rowid();";
            s.Id = Convert.ToInt32(cmd.ExecuteScalar()); //TODO find better way to pass id to surgery

            CurrentUser?.AddSurgery(s);
        }
    }
}
