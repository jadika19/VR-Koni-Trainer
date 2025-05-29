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

        [CanBeNull]
        public User CurrentUser { get; private set; }
        public Surgery LastSurgery { get; private set; }
        private const string DB_BACKUP_PATH = "_backup";
        private const string DEBUG_USER_NAME = "debug";
        private static readonly string dbPath = Path.Combine(Application.persistentDataPath, "koni.sqlite");
        private static readonly string dbDirectory = Application.persistentDataPath;
        private static readonly string backupPath = Path.Combine(dbDirectory, DB_BACKUP_PATH);
        private static readonly string surgeryDataPath = Path.Combine(Application.persistentDataPath, "surgeries");
        public event Action<Surgery> OnSurgeryEnded;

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


        /// <summary>
        /// <c>CreateUser</c> creates a new User into the DataBase.
        /// Returns <see langword="false"/> if the username is already in use.
        /// </summary>
        /// <param name="username">Username of the new User</param>
        /// <param name="password">Password (unencrypted) of the new User</param>
        /// <returns><see langword="true "/> if a new User is created, <see langword="false"/> if the new User can't be created,
        /// either due to a DataBase failure or an invalid input.</returns>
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

        /// <summary>
        /// <c>LogInUser</c> fetches an existing User from the DataBase.
        /// If the username or the password aren't correct, <c>LogInUser</c> returns false.
        /// </summary>
        /// <param name="clearname">Clearname of the User</param>
        /// <param name="password">Password (not encrypted) of the User</param>
        /// <returns>If the username and password (encrypted) match to a DataBase entry, true is returned.
        /// If the User can't be retrieved from the DataBase, false is returned</returns>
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

                    // Loads the user preferences for a existing user by username
                    if (hashedPw.CheckString(password)) {
                        IDataReader preferencesResult = ExecuteQuery(con, $@"
                            SELECT {UserPreferences.SQL_SELECT_HEADER}
                            FROM user_preferences
                            WHERE user_preferences.username = '{new SecureString(clearname)}';
                        ");

                        UserPreferences preferences = preferencesResult.Read() ? new UserPreferences(preferencesResult) : new();
                        CurrentUser = new User(clearname, privilege, preferences);

                        CurrentUser.Surgeries = FetchSurgeriesForUser(CurrentUser).OrderBy(s => s.Timestamp).ToList();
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
        


        /// <summary>
        /// Updates in-game user preferences, including language and volume settings.
        /// </summary>
        /// <param name="preferences">The user preferences containing language and volume settings.</param>
        private void UpdatePreferencesInGame(UserPreferences preferences) {
            Locale currentLocale = Locale.CreateLocale(preferences.PreferredLanguage);
            LocalizationSettings.SelectedLocale = currentLocale;
            AudioListener.volume = (float)preferences.PreferredVolume;
        }

        private List<Surgery> FetchSurgeriesForUser(User user) {
            string query = $@"
                SELECT {Surgery.SQL_SELECT_HEADER}
                FROM surgery
                WHERE surgery.username = '{user.Username}'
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


        private List<User> FetchAllUsersNoPW() { // ! remove this
            List<User> tempUsers = new List<User>();
            string query = "SELECT username FROM user ORDER BY username";
            IDbConnection con = OpenConnection();
            IDataReader result = ExecuteQuery(con, query);

            while (result.Read()) {
                User tempUser = new User(result.GetString(0), 0);
                tempUser.Username = new SecureString(result.GetString(0), true); // ! Temp fix
                tempUsers.Add(tempUser);
            }
            con.Close();
            return tempUsers;
        }

        /// <summary>
        /// gets the surgeries from the database but nests it in a List of List of Surgery for better visualization
        /// and usage during the excel export.
        /// Main difference from <see cref="GetAllSurgeries"/> is that we leverage LINQ to return a nested list and also
        /// use <see cref="Surgery.SQLDepthHeader"/> to extract the surgery data including the
        /// <see cref="Surgery.CuttingData"/>.
        /// </summary>
        /// <returns></returns>
        [CanBeNull]
        public List<List<Surgery>> GetSurgeriesGroupedByUser(List<Surgery> externalSurgeries = null)
        {
            List<List<Surgery>> result = new();
            List<User> allUsers = FetchAllUsersNoPW();

            foreach (User user in allUsers) {
                result.Add(FetchSurgeriesForUser(user));
            }
            return result;

        }

        /// <summary>
        /// <c>LogInGuest</c> enters the simulator with a guest-User.
        /// </summary>
        public void LogInGuest()
        {
            //TODO: check if username is in DataBase. If so, check that password is valid. If valid return User, if invalid return null
            // ! why is there a TODO here??? -> is this condition met?
            if (CurrentUser != null && CurrentUser.IsGuest()) return;
            CurrentUser = User.CreateGuest();
            UpdatePreferencesInGame(CurrentUser?.Preferences);
        }

        /// <summary>
        /// Creates a debug user if it doesn't exist and logs in with it.
        /// Username: debug
        /// Passsword: debug
        /// </summary>
        public void LogInDebugUser()
        {

            if (CurrentUser != null && CurrentUser.Clearname.Equals(DEBUG_USER_NAME))
            {
                return;
            }

            if (!LogInUser(DEBUG_USER_NAME, DEBUG_USER_NAME))
            {
                CreateUser(DEBUG_USER_NAME, DEBUG_USER_NAME);
            }

            LogInUser(DEBUG_USER_NAME, DEBUG_USER_NAME);
        }

        /// <summary>
        /// <c>LogOutUser</c> logs out the currentUser and writes it's (new) data into the Database.
        /// The data that needs to be written is detected using the "needsUpdate"-flag.
        /// </summary>
        public void LogOutUser() {
            WriteCurrentUser();
        }

        /// <summary>
        /// <see cref="WriteCurrentUser"/> writes new data of the User into the DataBase.
        /// This includes all Surgeries that the user did.
        /// The data that needs to be written is detected using the <see cref="Surgery.NeedsUpdate"/> flag.
        /// </summary>
        /// <returns><see langword="true"/> if update succeeded, <see langword="false"/> otherwise.</returns>
        /// <exception cref="SqliteException"></exception>
        public bool WriteCurrentUser() {
            return WriteOrUpdateUserPreferences();
        }

        /// <summary>
        /// <see cref="WriteOrUpdateUserPreferences"/> writes or updates the user preferences in the database.
        /// If the preference exists, it updates the existing preferences using UPDATE query, else
        /// it creates a new preference for this user
        /// </summary>
        /// <returns><see langword="true"/> if preferences were written or updated successfully, <see langword="false"/> otherwise.</returns>
        public bool WriteOrUpdateUserPreferences() {
            if (CurrentUser == null) return false; // ! TODO Temp fix because for some reason this is part of WriteCurrentUser() which calls this is part of the GameManager::UpdateGameState ... why grrr

            try
            {
                using IDbConnection con = OpenConnection();

                const string UPSERT_QUERY = @"
                    INSERT INTO user_preferences (
                        username, language, volume, is_left_handed,
                        mirror_movement_controls, patient_height, person_height, magnifier_zoom
                    ) VALUES (
                        @username, @language, @volume, @is_left_handed,
                        @mirror_movement_controls, @patient_height, @person_height, @magnifier_zoom
                    )
                    ON CONFLICT(username) DO UPDATE SET
                        language = excluded.language,
                        volume = excluded.volume,
                        is_left_handed = excluded.is_left_handed,
                        mirror_movement_controls = excluded.mirror_movement_controls,
                        patient_height = excluded.patient_height,
                        person_height = excluded.person_height,
                        magnifier_zoom = excluded.magnifier_zoom;
                ";

                Dictionary<string, object> parameters = new Dictionary<string, object>
                {
                    ["@username"] = CurrentUser.Username,
                    ["@language"] = CurrentUser.Preferences.PreferredLanguage,
                    ["@volume"] = CurrentUser.Preferences.PreferredVolume,
                    ["@is_left_handed"] = CurrentUser.Preferences.IsLeftHanded,
                    ["@mirror_movement_controls"] = CurrentUser.Preferences.MirrorMovementControls,
                    ["@patient_height"] = CurrentUser.Preferences.PatientHeight,
                    ["@person_height"] = CurrentUser.Preferences.PersonHeight,
                    ["@magnifier_zoom"] = CurrentUser.Preferences.MagnifierZoom
                };

                using IDbCommand cmd = con.CreateCommand();
                cmd.CommandText = UPSERT_QUERY;
                AddParams(cmd, parameters);
                cmd.ExecuteNonQuery();

                Debug.Log($"{nameof(WriteOrUpdateUserPreferences)}: Preferences for user {CurrentUser.Clearname} ({CurrentUser.Username}) upserted successfully.");
            }
            catch (Exception ex) when (ex is SqliteException)
            {
                Debug.LogError($"{nameof(WriteOrUpdateUserPreferences)}: Error upserting preferences for {CurrentUser.Username}: {ex.Message}");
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

        /// <summary>
        /// <c>GetAllSurgeries</c> get all Surgeries from the DataBase. This functionality is only available for Users with admin-privileges!
        /// </summary>
        /// <returns>Returns List of Surgeries. If none is found, the returned List is empty.
        /// Calling the function without having admin-privileges returns null</returns>
        [CanBeNull]
        public List<Surgery> GetAllSurgeries()
        {
            if (CurrentUser?.Privileges != User.UserPrivileges.Admin) return null;
            return GetSurgeriesGroupedByUser().SelectMany(x => x).ToList();
        }

        /// <summary>
        /// <c>ExportAllStats</c> exports all stats (surgeries) that are stored in the DataBase into a file. This functionality is only available for Users with admin-privileges!
        /// </summary>
        /// <param name="path">Path of the desired output-file</param>
        /// <returns>true if the export succeed, false if not</returns>
        public bool ExportAllStats(string path = "surgeries")
        {
            if (CurrentUser?.Privileges != User.UserPrivileges.Admin)
                return false;

            List<Surgery> surgeries = GetAllSurgeries();

            ExportExcel.Export(surgeries, path);
            ExportCSV.Export(surgeries, path);

            Debug.Log($"ExportAllStats({path})");

            return true;
        }

        private int WriteSurgery(Surgery s) {
            using IDbConnection con = OpenConnection();
            try { // ! should not be hardcoded here
                const string QUERY = @"
                    INSERT INTO surgery (
                        username, timestamp, max_depth, lletz, contact_time, sling_on_time,
                        volume, data, failure_reason
                    ) VALUES (
                        @username, @timestamp, @max_depth, @lletz, @contact_time,
                        @sling_on_time, @volume, @data, @failure_reason
                    );";

                using IDbCommand cmd = con.CreateCommand();
                cmd.CommandText = QUERY;

                foreach (IDbDataParameter param in s.GetSqlParameters()) {
                    cmd.Parameters.Add(param);
                }

                cmd.ExecuteNonQuery();
                cmd.CommandText = "SELECT last_insert_rowid();";
                return Convert.ToInt32(cmd.ExecuteScalar());
            } catch (SqliteException ex) {
                Debug.LogError(ex.Message);
                return -1;
            }
        }


        public void SaveNewSurgery(SurgeryRecording surgeryRecording) {
            Debug.Log("Saving Surgery ...");
            Surgery s = new (CurrentUser, surgeryRecording);

            if (CurrentUser != null) {
                if (!CurrentUser.IsGuest()) {
                    s.Id = WriteSurgery(s);
                }
                CurrentUser.AddSurgery(s);
            }

            LastSurgery = s;
            SaveSurgeryRecordingToDisc(surgeryRecording, s.Id);
            Debug.Log("Surgery Saved in DB");
            OnSurgeryEnded?.Invoke(s);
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