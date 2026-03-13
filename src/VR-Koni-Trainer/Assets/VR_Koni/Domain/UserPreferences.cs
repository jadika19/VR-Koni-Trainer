using System;

namespace VR_Koni.Domain
{

    [Serializable]
    public class UserPreferences
    {
        public float PersonHeight { get; set; }
        public float PatientHeight { get; set; }
        public int MagnifierZoom { get; set; }
        public double PreferredVolume { get; set; } = 1.0;
        public string PreferredLanguage { get; set; } = "en";
        public bool IsLeftHanded { get; set; } = false;
        public bool MirrorMovementControls { get; set; } = false;
        public int IsOnboardingCompleted { get; set; }
        
        public string NextcloudUrl { get; set; }
    }
}
