using System;
using System.Data;
using System.Threading.Tasks;
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;
using VR_Koni.Infrastructure.Database.Connection;

namespace VR_Koni.Infrastructure.Database.Repositories
{
    /// <summary>
    /// SQLite implementation of IPreferencesRepository. Extracts user_preferences read/write from DataManager.
    /// </summary>
    public class SqlitePreferencesRepository : IPreferencesRepository
    {
        private readonly LiveDatabaseConnection db;

        public SqlitePreferencesRepository(LiveDatabaseConnection db)
        {
            this.db = db;
        }

        // Column order must match MapPreferences's reader.GetXxx(index) calls.
        private const string SELECT_COLUMNS =
            "language, volume, is_left_handed, mirror_movement_controls, " +
            "patient_height, person_height, magnifier_zoom, onboarding_completed, nextcloud_url";

        private const string UPSERT_SQL = @"
            INSERT INTO user_preferences (
                username, language, volume, is_left_handed,
                mirror_movement_controls, patient_height, person_height,
                magnifier_zoom, onboarding_completed, nextcloud_url
            ) VALUES (
                @username, @language, @volume, @is_left_handed,
                @mirror_movement_controls, @patient_height, @person_height,
                @magnifier_zoom, @onboarding_completed, @nextcloud_url
            )
            ON CONFLICT(username) DO UPDATE SET
                language                 = excluded.language,
                volume                   = excluded.volume,
                is_left_handed           = excluded.is_left_handed,
                mirror_movement_controls = excluded.mirror_movement_controls,
                patient_height           = excluded.patient_height,
                person_height            = excluded.person_height,
                magnifier_zoom           = excluded.magnifier_zoom,
                onboarding_completed     = excluded.onboarding_completed,
                nextcloud_url            = excluded.nextcloud_url;";

        /// <inheritdoc/>
        public UserPreferences GetForUser(string username)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = $"SELECT {SELECT_COLUMNS} FROM user_preferences WHERE username = @u;";
            AddParam(cmd, "@u", username);
            using IDataReader reader = cmd.ExecuteReader();
            return reader.Read() ? MapPreferences(reader) : new UserPreferences();
        }

        /// <inheritdoc/>
        public Task SaveAsync(string username, UserPreferences prefs)
        {
            return Task.Run(() =>
            {
                using IDbConnection con = db.OpenConnection();
                using IDbCommand cmd = con.CreateCommand();
                cmd.CommandText = UPSERT_SQL;
                AddParam(cmd, "@username",                username);
                AddParam(cmd, "@language",                prefs.PreferredLanguage);
                AddParam(cmd, "@volume",                  prefs.PreferredVolume);
                AddParam(cmd, "@is_left_handed",          prefs.IsLeftHanded);
                AddParam(cmd, "@mirror_movement_controls", prefs.MirrorMovementControls);
                AddParam(cmd, "@patient_height",          prefs.PatientHeight);
                AddParam(cmd, "@person_height",           prefs.PersonHeight);
                AddParam(cmd, "@magnifier_zoom",          prefs.MagnifierZoom);
                AddParam(cmd, "@onboarding_completed",    prefs.IsOnboardingCompleted);
                AddParam(cmd, "@nextcloud_url",           prefs.NextcloudUrl);
                cmd.ExecuteNonQuery();
            });
        }

        private static UserPreferences MapPreferences(IDataReader r) => new UserPreferences
        {
            // Column index order matches SelectColumns exactly.
            PreferredLanguage      = r.GetString(0),
            PreferredVolume        = r.GetFloat(1),
            IsLeftHanded           = r.GetBoolean(2),
            MirrorMovementControls = r.GetBoolean(3),
            PatientHeight          = r.GetFloat(4),
            PersonHeight           = r.GetFloat(5),
            MagnifierZoom          = r.GetInt32(6),
            IsOnboardingCompleted  = r.GetInt32(7),
            NextcloudUrl           = r.IsDBNull(8) ? "" : r.GetString(8),
        };

        private static void AddParam(IDbCommand cmd, string name, object value)
        {
            IDbDataParameter p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(p);
        }
    }
}
