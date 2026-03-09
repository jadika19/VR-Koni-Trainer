using System;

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

        public UserPreferences()
        {
            PreferredVolume = 1.0;
            PreferredLanguage = "en";
            IsLeftHanded = false;
            MirrorMovementControls = false;
        }
    }
}
