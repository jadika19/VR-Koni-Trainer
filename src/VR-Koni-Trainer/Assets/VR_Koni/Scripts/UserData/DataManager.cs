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
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;
using VR_Koni.Localization;
using VR_Koni.ScriptableObjects;

namespace VR_Koni.UserData
{
    public class DataManager
    {
        private static DataManager instance;

        public static DataManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new DataManager();

                    DBPath = Path.Combine(Application.persistentDataPath, "koni.sqlite");
                    SurgeryDataPath = Path.Combine(Application.persistentDataPath, "surgeries");

                    instance.Patients = Resources.LoadAll<PatientSO>("UI/Patients").ToList();
                    instance.InitializeDatabase();
                    instance.SetSelectedPatient(instance.FetchSelectedPatientID());
                }

                return instance;
            }
        }


        public const int TARGET_DB_VERSION = 3;

        public User CurrentUser { get; private set; }

        [SerializeField] public List<PatientSO> Patients;
        public PatientSO SelectedPatient { get; private set; }
        public const string DEBUG_USER_NAME = "debug";
        public static string DBPath { get; private set; }
        public static string SurgeryDataPath { get; private set; }
        public AdminOperationSettings AdminSettings { get; private set; }

        public Texture2D CancerText;

        private IUserRepository userRepo;
        private ISurgeryRepository surgeryRepo;
        private IPatientRepository patientRepo;
        private IPatientSettingsRepository patientSettingsRepo;
        private IPreferencesRepository prefsRepo;
        private IAdminSettingsRepository adminRepo;

        // Called once from RootLifetimeScope.RegisterBuildCallback after container build.
        public void InjectRepositories(
            IUserRepository paraneterUserRepo,
            ISurgeryRepository paraneterSurgeryRepo,
            IPatientRepository paraneterPatientRepo,
            IPatientSettingsRepository paraneterPatientSettingsRepo,
            IPreferencesRepository paraneterPrefsRepo,
            IAdminSettingsRepository paraneterAdminSettingsRepo)
        {
            userRepo = paraneterUserRepo;
            surgeryRepo = paraneterSurgeryRepo;
            patientRepo = paraneterPatientRepo;
            patientSettingsRepo = paraneterPatientSettingsRepo;
            prefsRepo = paraneterPrefsRepo;
            adminRepo = paraneterAdminSettingsRepo;

            // Reload Patients from repository so DataManager.Patients stays in sync.
            Patients = patientRepo.GetAll().OfType<PatientSO>().ToList();
        }

        /// <summary>
        /// Called after ISessionService has already authenticated the user.
        /// Loads preferences + surgeries, applies in-game settings, and syncs SelectedPatient.
        /// Does not re-verify credentials.
        /// </summary>
        public void AcceptLogin(User user)
        {
            UserPreferences preferences = prefsRepo.GetForUser(user.Username);
            CurrentUser = new User(user.Username, user.Privileges, preferences);

            IReadOnlyList<Surgery> surgeries = surgeryRepo.GetByUsername(user.Username);
            foreach (Surgery s in surgeries)
                CurrentUser.AddSurgery(s);

            UpdatePreferencesInGame(preferences);
            SetSelectedPatient(FetchSelectedPatientID());
        }

        // ReSharper disable Unity.PerformanceAnalysis
        public void SetSelectedPatient(int id, bool updateDB = false)
        {
            SelectedPatient = Patients.FirstOrDefault(p => p.ID == id) ?? SelectedPatient;
            CancerText      = SelectedPatient?.CervixCancerTexture;
            // DB persistence is now handled by PatientSelectionService → IAdminSettingsRepository
        }


        public void SetKoniTexture(int id)
        {
            CancerText = Patients.First(p => p.ID == id).CervixCancerTexture;
        }

        private int FetchSelectedPatientID()
        {
            string query = $@"
                SELECT selected_patient_so
                FROM admin_operation_settings;
            ";
            using IDbConnection con = OpenConnection();
            IDataReader result = ExecuteQuery(con, query);

            int selectedPatientID = 0;

            while (result.Read())
            {
                selectedPatientID = result.GetInt16(0);
            }

            return selectedPatientID;
        }

        // ReSharper disable Unity.PerformanceAnalysis
        private void InitializeDatabase()
        {
            bool dbExists = File.Exists(DBPath);

            using (IDbConnection con = OpenConnection())
            {
                if (dbExists)
                    RunMigrations(con);
                else
                {
                    string crebas = Resources.Load<TextAsset>("crebas.sql").text;
                    ExecuteNonQueryScript(con, crebas);
                    SetUserVersion(con, TARGET_DB_VERSION);
                }
            }

            if (!Directory.Exists(SurgeryDataPath))
            {
                Debug.LogWarning($"Folder {SurgeryDataPath} did not exist. Previous Surgeries might be partially unavailable");
                Directory.CreateDirectory(SurgeryDataPath);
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


        private IDbConnection OpenConnection(string customDbPath = "")
        {
            string dbUri = string.IsNullOrEmpty(customDbPath) ? $"URI=file:{DBPath}" : $"URI=file:{customDbPath}";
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

        private static IDataReader ExecuteQuery(IDbConnection con, string query)
        {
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
            AdminSettings = adminRepo?.GetForUser(CurrentUser?.Username)
                            ?? LoadAdminOperationSettingsDirect(); // fallback before repo is injected
        }

        private AdminOperationSettings LoadAdminOperationSettingsDirect()
        {
            using IDbConnection con = OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = "SELECT id, tool_too_deep, tool_handle_contact_with_donut, " +
                              "tool_turned_on_inside, tool_turned_off_inside, tool_dropped_inside, " +
                              "tool_contact_with_cylinder_while_active, tool_dropped_while_active, " +
                              "wire_hit_wrong_object, surgery_took_too_long, " +
                              "tool_contact_with_speculum_while_active " +
                              "FROM admin_operation_settings WHERE id = @id;";
            IDbDataParameter p = cmd.CreateParameter();
            p.ParameterName = "@id";
            p.Value = AdminOperationSettings.SINGLETON_ID;
            cmd.Parameters.Add(p);
            using IDataReader reader = cmd.ExecuteReader();
            if (!reader.Read()) return new AdminOperationSettings();
            return new AdminOperationSettings
            {
                ToolTooDeep = ToBool(reader.GetValue(1)),
                ToolHandleContactWithDonut = ToBool(reader.GetValue(2)),
                ToolTurnedOnInside = ToBool(reader.GetValue(3)),
                ToolTurnedOffInside = ToBool(reader.GetValue(4)),
                ToolDroppedInside = ToBool(reader.GetValue(5)),
                ToolContactWithCylinderWhileActive = ToBool(reader.GetValue(6)),
                ToolDroppedWhileActive = ToBool(reader.GetValue(7)),
                WireHitWrongObject = ToBool(reader.GetValue(8)),
                SurgeryTookTooLong = ToBool(reader.GetValue(9)),
                ToolContactWithSpeculumWhileActive = ToBool(reader.GetValue(10)),
            };
        }


        public void SaveAdminOperationSettings()
        {
            if (AdminSettings == null) return;
            adminRepo.Save(CurrentUser?.Username, AdminSettings);
        }

        public bool CreateUser(string username, string password)
        {
            try
            {
                User user = new User(username, User.UserPrivileges.Participant);
                userRepo.Insert(user, new SecureString(password).Hashed);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to create user {username}: {ex.Message}");
                return false;
            }
        }

        public bool LogInUser(string clearname, string password)
        {
            try
            {
                (string storedUsername, string hashedPassword, User.UserPrivileges privilege)? creds = userRepo.FindCredentials(clearname);
                if (creds == null) return false;

                (string storedUsername, string hashedPw, User.UserPrivileges privilege) = creds.Value;
                if (!new SecureString(hashedPw, true).CheckString(password)) return false;

                UserPreferences preferences = prefsRepo.GetForUser(storedUsername);
                CurrentUser = new User(clearname, privilege, preferences);

                IReadOnlyList<Surgery> surgeries = surgeryRepo.GetByUsername(storedUsername);
                foreach (Surgery s in surgeries)
                {
                    CurrentUser.AddSurgery(s);
                }

                UpdatePreferencesInGame(preferences);

                bool isHashed = storedUsername == new SecureString(clearname).Hashed;
                if (isHashed) userRepo.MigrateHashedUsername(storedUsername, clearname);

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error during login: {ex.Message}");
                return false;
            }
        }

        private void UpdatePreferencesInGame(UserPreferences preferences)
        {
            if (string.IsNullOrWhiteSpace(preferences.PreferredLanguage))
                preferences.PreferredLanguage = LocalizationUtility.GetSystemLocaleCode();

            Locale currentLocale = LocalizationSettings.AvailableLocales?.GetLocale(preferences.PreferredLanguage)
                                   ?? Locale.CreateLocale(preferences.PreferredLanguage);
            LocalizationUtility.ApplyLocale(currentLocale);
            AudioListener.volume = (float)preferences.PreferredVolume;
        }

        public void LogOutCurrentUser()
        {
            CurrentUser = null;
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
        // ReSharper disable Unity.PerformanceAnalysis
        public bool WriteCurrentUserPreferences()
        {
            if (CurrentUser == null) return false;
            try
            {
                prefsRepo.SaveAsync(CurrentUser.Username, CurrentUser.Preferences).GetAwaiter().GetResult();
                return true;
            }
            catch (Exception ex) when (ex is SqliteException)
            {
                return false;
            }
        }


        private static bool ToBool(object value) => value switch
        {
            bool b => b,
            long l => l != 0,
            int i => i != 0,
            _ => value != null && value.ToString() != "0"
        };

        private void AddParams(IDbCommand cmd, Dictionary<string, object> parameters)
        {
            foreach (KeyValuePair<string, object> kvp in parameters)
            {
                IDbDataParameter param = cmd.CreateParameter();
                param.ParameterName = kvp.Key;
                param.Value = kvp.Value ?? DBNull.Value;
                cmd.Parameters.Add(param);
            }
        }


        public List<Surgery> GetAllSurgeriesExceptAdmin() => surgeryRepo.GetAllExcludingAdmin().ToList();

        public void WriteSurgery(Surgery s)
        {
            surgeryRepo.Insert(s); // sets s.Id from last_insert_rowid()
            CurrentUser?.AddSurgery(s);
        }
    }
}
