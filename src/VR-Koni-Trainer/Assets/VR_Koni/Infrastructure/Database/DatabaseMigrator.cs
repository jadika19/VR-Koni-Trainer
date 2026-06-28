using System.Data;
using System.IO;
using UnityEngine;

namespace VR_Koni.Infrastructure.Database
{

    /// <summary>
    /// Owns all SQLite schema versioning. Called once at application startup via
    /// RootLifetimeScope.RegisterBuildCallback, before any repository is used.
    /// </summary>
    public class DatabaseMigrator
    {
        /// <summary>
        /// Increment this constant whenever a new migration case is added.
        /// Current migrations:
        ///   1 → admin_operation_settings, user_operation_settings, selected_patient_so, onboarding_completed
        ///   2 → surgery.koni_transform column
        ///   3 → user_preferences.nextcloud_url column
        ///   4 → patient_settings table
        ///   5 → remove tutorial_progress from user table
        ///   6 → surgery.patient_id column migrated from finding_id
        ///   7 → unknown
        ///   8 → added for surgery table reference_depth_min reference_depth_max column
        /// </summary>
        public const int TargetDbVersion = 8;

        private readonly DatabaseConnection db;

        public DatabaseMigrator(DatabaseConnection db)
        {
            this.db = db;
        }

        /// <summary>
        /// Runs on startup. Creates the schema from crebas.sql for a fresh database,
        /// or runs missing migrations for an existing one.
        /// </summary>
        public void MigrateIfNeeded()
        {
            bool exists = File.Exists(db.DbPath); 
            using IDbConnection con = db.OpenConnection();

            if (exists)
                RunMigrations(con);
            else
            {
                string crebas = UnityEngine.Resources.Load<TextAsset>("crebas.sql").text;
                ExecuteNonQueryScript(con, crebas);
                SetUserVersion(con, TargetDbVersion);
            }
        }

        private void RunMigrations(IDbConnection con)
        {
            int userVersion = GetUserVersion(con);
            while (userVersion < TargetDbVersion)
            {
                int nextVersion = userVersion + 1;
                MigrateDB(con, nextVersion);
                SetUserVersion(con, nextVersion);
                userVersion = nextVersion;
            }
        }

        private static int GetUserVersion(IDbConnection con)
        {
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = "PRAGMA user_version;";
            return System.Convert.ToInt32(cmd.ExecuteScalar());
        }

        private static void SetUserVersion(IDbConnection con, int version)
        {
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = $"PRAGMA user_version = {version};";
            cmd.ExecuteNonQuery();
        }

        private static void MigrateDB(IDbConnection con, int versionNumber)
        {
            switch (versionNumber)
            {
                case 1:
                    // V1 → V2: admin_operation_settings, user_operation_settings,
                    //           selected_patient_so, onboarding_completed column.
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
                            );";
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
                            INSERT OR IGNORE INTO admin_operation_settings (id) VALUES (1);";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
                            ALTER TABLE admin_operation_settings
                            ADD COLUMN selected_patient_so INTEGER NOT NULL DEFAULT 1;";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
                            ALTER TABLE user_operation_settings
                            ADD COLUMN selected_patient_so INTEGER NOT NULL DEFAULT 1;";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
                            ALTER TABLE user_preferences
                            ADD COLUMN onboarding_completed INTEGER DEFAULT 0;";
                        cmd.ExecuteNonQuery();
                    }
                    break;

                case 2:
                    // V2 → V3: surgery.koni_transform column.
                    using (IDbCommand cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
                            ALTER TABLE surgery
                            ADD COLUMN koni_transform BLOB DEFAULT '(0.7816359,0.79655,0.0);(0.3535534,-0.6123724,0.3535534,0.6123724);(5.0,5.0,5.0)';";
                        cmd.ExecuteNonQuery();
                    }
                    break;

                case 3:
                    // V3 → V4: user_preferences.nextcloud_url column.
                    using (IDbCommand cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
                            ALTER TABLE user_preferences
                            ADD COLUMN nextcloud_url TEXT DEFAULT '';";
                        cmd.ExecuteNonQuery();
                    }
                    break;

                case 4:
                    // V4 → V5: patient_settings table for admin-editable per-patient parameters.
                    // 0 = no override set; PatientSO default applies at operation start.
                    using (IDbCommand cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
                            CREATE TABLE IF NOT EXISTS patient_settings (
                                patient_id            INTEGER PRIMARY KEY,
                                ideal_cut_depth_min   INTEGER NOT NULL DEFAULT 0,
                                ideal_cut_depth_max   INTEGER NOT NULL DEFAULT 0
                            );";
                        cmd.ExecuteNonQuery();
                    }
                    break;

                case 5:
                    // V4 → V5: remove tutorial_progress from user table.
                    using (IDbCommand cmd = con.CreateCommand())
                    {
                        cmd.CommandText = "PRAGMA foreign_keys = OFF;";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
                            CREATE TABLE user_new (
                                username            VARCHAR(256)    PRIMARY KEY,
                                password            VARCHAR(256)    NOT NULL,
                                privilege           INTEGER         DEFAULT 0
                            );";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
                            INSERT INTO user_new (username, password, privilege)
                                SELECT username, password, privilege FROM user;";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = "DROP TABLE user;";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = "ALTER TABLE user_new RENAME TO user;";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = "PRAGMA foreign_keys = ON;";
                        cmd.ExecuteNonQuery();
                    }
                    break;

                case 6:
                    // V5 → V6: surgery.patient_id column migrated from finding_id.
                    using (IDbCommand cmd = con.CreateCommand())
                    {
                        // Defensive check: only add if missing
                        bool hasPatientId = false;
                        cmd.CommandText = "PRAGMA table_info(surgery);";
                        using (IDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                if (reader.GetString(1) == "patient_id") { hasPatientId = true; break; }
                            }
                        }

                        if (!hasPatientId)
                        {
                            cmd.CommandText = "ALTER TABLE surgery ADD COLUMN patient_id INTEGER DEFAULT 1;";
                            cmd.ExecuteNonQuery();

                            cmd.CommandText = "UPDATE surgery SET patient_id = finding_id;";
                            cmd.ExecuteNonQuery();
                        }
                    }
                    break;
                case 7:
                    using (IDbCommand cmd=con.CreateCommand())
                    {
                        cmd.CommandText=@"
                        CREATE TABLE IF NOT EXISTS sling(
                            id INTEGER PRIMARY KEY,
                            name VARCHAR(100) NOT NULL
                        );
                        ";
                        cmd.ExecuteNonQuery();
                        cmd.CommandText=@"
                        INSERT OR IGNORE INTO sling (id, name) VALUES (1, 'Default');
                        INSERT OR IGNORE INTO sling (id, name) VALUES (2, 'Snare_10w10h');
                        INSERT OR IGNORE INTO sling (id, name) VALUES (3, 'Snare_15w12h');
                        INSERT OR IGNORE INTO sling (id, name) VALUES (4, 'Snare_15w15h');
                        INSERT OR IGNORE INTO sling (id, name) VALUES (5, 'Snare_20w15h');
                        INSERT OR IGNORE INTO sling (id, name) VALUES (6, 'Snare_25w8h');";
                        cmd.ExecuteNonQuery();
                        bool hasSlingId=false;
                        cmd.CommandText=" PRAGMA table_info(surgery);";
                        using(IDataReader reader = cmd.ExecuteReader())
                        {
                            while(reader.Read())
                             if(reader.GetString(1)=="sling_id"){hasSlingId=true;break;}
                        }
                        if (!hasSlingId)
                        {
                            cmd.CommandText="ALTER TABLE surgery ADD COLUMN sling_id INTEGER DEFAULT 1;";
                            cmd.ExecuteNonQuery();
                        }
                        
                        

                    }
                    break;
                case 8:
                    using (IDbCommand cmd = con.CreateCommand())
                    {
                        bool hasReferenceDepthMin = false;
                        bool hasReferenceDepthMax = false;
                        cmd.CommandText = "PRAGMA table_info(surgery);";
                        using (IDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string columnName = reader.GetString(1);
                                if (columnName == "reference_depth_min") hasReferenceDepthMin = true;
                                if (columnName == "reference_depth_max") hasReferenceDepthMax = true;
                            }
                        }

                        if (!hasReferenceDepthMin)
                        {
                            cmd.CommandText = "ALTER TABLE surgery ADD COLUMN reference_depth_min INTEGER NOT NULL DEFAULT 0;";
                            cmd.ExecuteNonQuery();
                        }

                        if (!hasReferenceDepthMax)
                        {
                            cmd.CommandText = "ALTER TABLE surgery ADD COLUMN reference_depth_max INTEGER NOT NULL DEFAULT 0;";
                            cmd.ExecuteNonQuery();
                        }
                    }
                    break;

                default:
                    Debug.LogWarning($"[DatabaseMigrator] No migration defined for version {versionNumber}");
                    break;
            }
        }

        private static void ExecuteNonQueryScript(IDbConnection con, string script)
        {
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = script;
            cmd.ExecuteNonQuery();
        }
    }
}
