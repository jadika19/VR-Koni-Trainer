using System;
using System.Data;

namespace VR_Koni.UserData {
    [Serializable]
    public class UserPreferences {
        public float PersonHeight;
        public float PatientHeight;
        public int MagnifierZoom;
        public double PreferredVolume;
        public string PreferredLanguage;
        public bool IsLeftHanded;
        public bool MirrorMovementControls;
        public int IsOnboardingCompleted;
        public string NextcloudUrl;
        public const string SQL_SELECT_HEADER = "language, volume, is_left_handed, mirror_movement_controls, patient_height, person_height, magnifier_zoom, onboarding_completed, nextcloud_url";
        public const string UPSERT_QUERY = @"
                    INSERT INTO user_preferences (
                        username, language, volume, is_left_handed,
                        mirror_movement_controls, patient_height, person_height, magnifier_zoom, onboarding_completed, 
                        nextcloud_url
                    ) VALUES (
                        @username, @language, @volume, @is_left_handed,
                        @mirror_movement_controls, @patient_height, @person_height, @magnifier_zoom, 
                        @onboarding_completed, @nextcloud_url
                    )
                    ON CONFLICT(username) DO UPDATE SET
                        language = excluded.language,
                        volume = excluded.volume,
                        is_left_handed = excluded.is_left_handed,
                        mirror_movement_controls = excluded.mirror_movement_controls,
                        patient_height = excluded.patient_height,
                        person_height = excluded.person_height,
                        magnifier_zoom = excluded.magnifier_zoom,
                        onboarding_completed = excluded.onboarding_completed,
                        nextcloud_url = excluded.nextcloud_url;
                ";
        
        public UserPreferences()
        {
            PreferredVolume = 1.0;
            PreferredLanguage = "en";
            IsLeftHanded = false;
            MirrorMovementControls = false;
            PatientHeight = 0.0f;
            PersonHeight = 0.0f;
            MagnifierZoom = 0;
            IsOnboardingCompleted = 0;
            NextcloudUrl = "";
        }
        
        public UserPreferences(IDataReader preferencesResult) {
            PreferredLanguage = preferencesResult.GetString(0);
            PreferredVolume = preferencesResult.GetFloat(1);
            IsLeftHanded = preferencesResult.GetBoolean(2);
            MirrorMovementControls = preferencesResult.GetBoolean(3);
            PatientHeight = preferencesResult.GetFloat(4);
            PersonHeight = preferencesResult.GetFloat(5);
            MagnifierZoom = preferencesResult.GetInt32(6);
            IsOnboardingCompleted = preferencesResult.GetInt32(7);
            NextcloudUrl = preferencesResult.IsDBNull(8) ? "" : preferencesResult.GetString(8);
        }
    }
}
