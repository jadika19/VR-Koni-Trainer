using System;
using System.Data;

namespace VR_Koni.Domain
{

    [Serializable]
    public class UserPreferences
    {
        public float PersonHeight { get; set; }
        public float PatientHeight { get; set; }
        public int MagnifierZoom { get; set; }
        public double PreferredVolume { get; set; }
        public string PreferredLanguage { get; set; }
        public bool IsLeftHanded { get; set; }
        public bool MirrorMovementControls { get; set; }
        public int IsOnboardingCompleted { get; set; }
        
        public string NextcloudUrl { get; set; }

        public const string SQL_SELECT_HEADER =
            "language, volume, is_left_handed, mirror_movement_controls, " +
            "patient_height, person_height, magnifier_zoom, onboarding_completed, nextcloud_url";

        public const string UPSERT_QUERY = @"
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
                nextcloud_url = excluded.nextcloud_url;";

        public UserPreferences()
        {
            PreferredVolume = 1.0;
            PreferredLanguage = "en";
            IsLeftHanded = false;
            MirrorMovementControls = false;
        }

        public UserPreferences(IDataReader reader)
        {
            PreferredLanguage = reader.GetString(0);
            PreferredVolume = reader.GetFloat(1);
            IsLeftHanded = reader.GetBoolean(2);
            MirrorMovementControls = reader.GetBoolean(3);
            PatientHeight = reader.GetFloat(4);
            PersonHeight = reader.GetFloat(5);
            MagnifierZoom = reader.GetInt32(6);
            IsOnboardingCompleted = reader.GetInt32(7);
            NextcloudUrl = reader.IsDBNull(8) ? "" : reader.GetString(8);
        }
    }
}
