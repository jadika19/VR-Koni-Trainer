using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using JetBrains.Annotations;
using Mono.Data.Sqlite;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using VR_Koni.OperationRoom;
using VR_Koni.UserData.Export;
using System.Text.Json.Nodes;
using System.Threading;

namespace VR_Koni.UserData
{
    /// <summary>
    /// Class <c>DataManager</c> acts as an interface between the backend (namespace UserData) and the ui-integration.
    /// To ensure that there's only one instance in each scene of the application, it's implemented as singleton.
    /// </summary>
    public class DataManager
    {
        private static DataManager instance;

        public static DataManager Instance {
            get {
                if (instance == null) {
                    instance = new DataManager();
                    
                    if (!File.Exists(dbPath)) {
                        Debug.LogWarning($"File {dbPath} not found!");
                        string crebas = Resources.Load<TextAsset>("crebas.sql").text;

                        using IDbConnection con = instance.OpenConnection();
                        ExecuteQuery(con, crebas);
                        SaveBackup();
                    }
                    if (!Directory.Exists(surgeryDataPath)) {
                        Debug.LogWarning($"Folder {surgeryDataPath} did not exist. Previous Surgeries might be partially unavailable");
                        Directory.CreateDirectory(surgeryDataPath);
                    }
                }
                return instance;
            }
        }
        
        public User CurrentUser { get; private set; }
        public Surgery LastSurgery { get; private set; }
        private const string DB_BACKUP_PATH = "_backup";
        private const string DEBUG_USER_NAME = "debug";
        private static readonly string dbPath = Path.Combine(Application.persistentDataPath, "koni.sqlite");
        private static readonly string dbDirectory = Application.persistentDataPath;
        private static readonly string backupPath = Path.Combine(dbDirectory, DB_BACKUP_PATH);
        private static readonly string surgeryDataPath = Path.Combine(Application.persistentDataPath, "surgeries");

        private DataManager() { }
        
        private IDbConnection OpenConnection(string customDbPath = "") {
            string dbUri = string.IsNullOrEmpty(customDbPath) ? $"URI=file:{dbPath}" : $"URI=file:{customDbPath}";
            IDbConnection dbConnection = new SqliteConnection(dbUri);
            dbConnection.Open();
            return dbConnection;
        }

        private static IDataReader ExecuteQuery(IDbConnection con, string query) {
            IDbCommand command = con.CreateCommand();
            command.CommandText = query;
            IDataReader dataReader = command.ExecuteReader();
            return dataReader;
        }


        // TODO: USER_INSERT_QUERY should be moved to the User class
        // TODO: PREF_INSERT_QUERY should be moved to the UserPreferences class
        public bool CreateUser(string username, string password) {
            using IDbConnection con = OpenConnection();
            try {
                const string USER_INSERT_QUERY = @"
                    INSERT INTO user (username, password, privilege)
                    VALUES (@username, @password, @privilege);
                ";

                using (IDbCommand cmd = con.CreateCommand()) {
                    cmd.CommandText = USER_INSERT_QUERY;
                    AddParams(cmd, new Dictionary<string, object> {
                        ["@username"] = new SecureString(username).Hashed,
                        ["@password"] = new SecureString(password).Hashed,
                        ["@privilege"] = (int)User.UserPrivileges.Participant
                    });
                    cmd.ExecuteNonQuery();
                }

                const string PREF_INSERT_QUERY = @"
                    INSERT INTO user_preferences (username, language, volume, is_left_handed, mirror_movement_controls)
                    VALUES (@username, @language, @volume, @is_left_handed, @mirror_movement_controls);
                ";

                using (IDbCommand cmd = con.CreateCommand()) {
                    cmd.CommandText = PREF_INSERT_QUERY;
                    AddParams(cmd, new Dictionary<string, object> {
                        ["@username"] = new SecureString(username).Hashed,
                        ["@language"] = "en",
                        ["@volume"] = 1.0,
                        ["@is_left_handed"] = false,
                        ["@mirror_movement_controls"] = false
                    });
                    cmd.ExecuteNonQuery();
                }

                Debug.Log($"User {username} with default preferences has been created.");
                return true;
            }
            catch (SqliteException exp) {
                Debug.LogWarning($"Failed to create user {username}: {exp.Message}");
                return false;
            }
        }
        
        public bool LogInUser(string clearname, string password) {
            using IDbConnection con = OpenConnection();

            try {
                IDataReader userResult = ExecuteQuery(con, $@"
                    SELECT password, privilege
                    FROM user
                    WHERE user.username = '{new SecureString(clearname)}';
                ");

                if (userResult.Read()) {
                    SecureString hashedPw = new(userResult.GetString(0), true);
                    User.UserPrivileges privilege = (User.UserPrivileges)userResult.GetInt16(1);
                    
                    if (hashedPw.CheckString(password)) {
                        IDataReader preferencesResult = ExecuteQuery(con, $@"
                            SELECT {UserPreferences.SQL_SELECT_HEADER}
                            FROM user_preferences
                            WHERE user_preferences.username = '{new SecureString(clearname)}';
                        ");

                        UserPreferences preferences = preferencesResult.Read() ? new UserPreferences(preferencesResult) : new();
                        CurrentUser = new User(clearname, privilege, preferences);

                        // TODO: Only sort once
                        CurrentUser.Surgeries = FetchSurgeriesForUser(CurrentUser.Username.Hashed).OrderBy(s => s.Timestamp).ToList();
                        UpdatePreferencesInGame(preferences);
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
            Locale currentLocale = Locale.CreateLocale(preferences.PreferredLanguage);
            LocalizationSettings.SelectedLocale = currentLocale;
            AudioListener.volume = (float)preferences.PreferredVolume;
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
        
        
        public void LogInGuest()
        {
            CurrentUser = User.CreateGuest();
            UpdatePreferencesInGame(CurrentUser?.Preferences);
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

                Dictionary<string, object> parameters = new Dictionary<string, object>
                {
                    ["@username"] = CurrentUser.Username,
                    ["@language"] = CurrentUser.Preferences.PreferredLanguage,
                    ["@volume"] = CurrentUser.Preferences.PreferredVolume,
                    ["@is_left_handed"] = CurrentUser.Preferences.IsLeftHanded,
                    ["@mirror_movement_controls"] = CurrentUser.Preferences.MirrorMovementControls,
                    ["@patient_height"] = CurrentUser.Preferences.PatientHeight,
                    ["@magnifier_zoom"] = CurrentUser.Preferences.MagnifierZoom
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

        // TODO: Remove this method, we load the surgeries at login
        public string FetchCuttingData(int id)
        {
            IDbConnection con = OpenConnection();
            IDataReader result = ExecuteQuery(con, $@"
                SELECT data
                FROM surgery
                WHERE surgery.id = {id};
            ");

            return result.Read() ? result.GetString(0) : string.Empty;
        }


        public List<List<Surgery>> GetAllSurgeriesGroupedByUsername()
        {
            
            List<List<Surgery>> allSurgeries = new();
            using IDbConnection con = OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = $"SELECT DISTINCT username FROM surgery;";
            IDataReader result = cmd.ExecuteReader();

            while (result.Read())
            {
                string username = result.GetString(0);
                Debug.Log($"Fetched username: {username}");
                List<Surgery> surgeries = FetchSurgeriesForUser(username);
                Debug.Log($"Surgeries count for {username}: {surgeries.Count}");
                allSurgeries.Add(surgeries);
            }
            
            return allSurgeries;
        }
        
        // TODO: Remove Excel Part Redundant, CSV should be called elsewhere
        public void ExportAllStats(string path = "surgeries")
        {
            if (CurrentUser?.Privileges == User.UserPrivileges.Admin)
            {
                List<Surgery> surgeries = new();

                using IDbConnection con = OpenConnection();
                using IDbCommand cmd = con.CreateCommand();
                cmd.CommandText = $"SELECT {Surgery.SQL_SELECT_HEADER} FROM surgery;";
                IDataReader result = cmd.ExecuteReader();
                
                while (result.Read()) {
                    surgeries.Add(new Surgery(result));
                }
                
                ExportExcel.Export(surgeries, path);
                ExportCSV.Export(surgeries, path);
            }
        }

        public void PostSurgery(SurgeryRecording surgeryRecording) {
            Surgery s = new (CurrentUser, surgeryRecording);

            if (!CurrentUser.IsGuest()) {
                using IDbConnection con = OpenConnection();
                using IDbCommand cmd = con.CreateCommand();
                cmd.CommandText = Surgery.SQLPostQuery();
                
                foreach (IDbDataParameter param in s.GetSqlParameters()) {
                    cmd.Parameters.Add(param);
                }
                
                cmd.ExecuteNonQuery();
                cmd.CommandText = "SELECT last_insert_rowid();";
                s.Id = Convert.ToInt32(cmd.ExecuteScalar());
                SaveSurgeryRecordingToDisc(surgeryRecording, s.Id);
            }
            
            CurrentUser.AddSurgery(s);
            LastSurgery = s;
        }


        private int SaveSurgeryRecordingToDisc(SurgeryRecording recording, int lastSurgeryId)
        {
            string path = Path.Combine(surgeryDataPath, lastSurgeryId.ToString());

            JsonObject toSave = recording.SerializeData();
            Directory.CreateDirectory(path);
            File.WriteAllText(Path.Combine(path, "data.json"), toSave.ToString());

            return lastSurgeryId;
        }
        public void SaveSurgeryRecordingObjectsToDisc(SurgeryRecording recording)
        {
            string path = Path.Combine(surgeryDataPath, LastSurgery.Id.ToString());

            JsonObject toSave = recording.SerializeGameobjects();
            Directory.CreateDirectory(path);
            File.WriteAllText(Path.Combine(path, "gameObjects.json"), toSave.ToString());
        }

        // TODO: Delete, we save the data in the database from now on
        public SurgeryRecording LoadSurgeryRecordingFromDisc(int surgeryID)
        {
            string dataPath = Path.Combine(surgeryDataPath, surgeryID.ToString(), "data.json");
            if (!File.Exists(dataPath))
            {
                Debug.LogError($"No Surgery Data for Surgery {surgeryID}");
                return null;
            }

            JsonObject gameObjectJson = null;
            string gameObjectPath = Path.Combine(surgeryDataPath, surgeryID.ToString(), "gameObjects.json");
            if (!File.Exists(gameObjectPath))
            {
                Debug.LogWarning($"No GameObject Data for Surgery {surgeryID}");
            }
            else
            {
                string gameObjectJsonString = File.ReadAllText(gameObjectPath);
                gameObjectJson = JsonNode.Parse(gameObjectJsonString) as JsonObject;
            }


            string dataJsonString = File.ReadAllText(dataPath);
            JsonObject dataJson = JsonNode.Parse(dataJsonString) as JsonObject;


            SurgeryRecording recording;
            if (gameObjectJson != null)
            {
                recording = SurgeryRecording.Deserialize(dataJson, gameObjectJson);
            }
            else
            {
                recording = SurgeryRecording.Deserialize(dataJson);
            }

            return recording;
        }
        
        private static void SaveBackup() {
            Directory.CreateDirectory(backupPath);

            string target = Path.Combine(backupPath, @$"{DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.sqlite");

            File.Copy(dbPath, target, true);
            List<string> files = Directory.GetFiles(backupPath).ToList();
            if (files.Count > 10) { // ! change this
                files.Sort();
                File.Delete(files[0]);
            }
        }
    }
}
