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
        public const string SQL_SELECT_HEADER = "language, volume, is_left_handed, mirror_movement_controls, patient_height, person_height, magnifier_zoom";

        public UserPreferences()
        {
            PreferredVolume = 100.0;
            PreferredLanguage = "en";
            IsLeftHanded = false;
            MirrorMovementControls = false;
            PatientHeight = 0.0f;
            PersonHeight = 0.0f;
            MagnifierZoom = 0;
        }
        
        public UserPreferences(IDataReader preferencesResult) {
            PreferredLanguage = preferencesResult.GetString(0);
            PreferredVolume = preferencesResult.GetFloat(1);
            IsLeftHanded = preferencesResult.GetBoolean(2);
            MirrorMovementControls = preferencesResult.GetBoolean(3);
            PatientHeight = preferencesResult.GetFloat(4);
            PersonHeight = preferencesResult.GetFloat(5);
            MagnifierZoom = preferencesResult.GetInt32(6);
        }
    }
}
