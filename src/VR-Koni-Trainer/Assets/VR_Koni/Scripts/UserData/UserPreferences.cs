using System;
using UnityEngine;

namespace VR_Koni.UserData
{
    /// <summary>
    /// Class <c>UserPreferences</c> models the preferences of a user.
    /// </summary>
    [Serializable]
    public class UserPreferences
    {
        /// <summary>
        /// <see cref="PersonHeight"/> gets or sets the users height.
        /// </summary>
        public float PersonHeight { get; set; }
        
        /// <summary>
        /// <see cref="PatientHeight"/> gets or sets the patient height.
        /// </summary>
        public float PatientHeight { get; set; }
        
        /// <summary>
        /// <see cref="MagnifierZoom"/> gets or sets the magnifier zoom level.
        /// </summary>
        public int MagnifierZoom { get; set; }
        
        /// <summary>
        /// <see cref="PreferredVolume"/> gets or sets the desired volume of the user.
        /// </summary>
        public double PreferredVolume { get; set; }

        /// <summary>
        /// <see cref="PreferredLanguage"/> gets or sets the local language of the user.
        /// </summary>
        public string PreferredLanguage { get; set; }
        
        /// <summary>
        /// <see cref="IsLeftHanded"/> gets or sets the handedness of the user.
        /// </summary>
        public bool IsLeftHanded { get; set; }
        
        /// <summary>
        /// <see cref="MirrorMovementControls"/> gets or sets the preference to mirror the movement controls.
        /// </summary>
        public bool MirrorMovementControls { get; set; }

        /// <summary>
        /// <see cref="UserPreferences"/> initializes a new instance of the <see cref="UserPreferences"/> class with default values.
        /// </summary>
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

        /// <summary>
        /// <see cref="UserPreferences"/> initializes a new instance of the <see cref="UserPreferences"/> class with specific values.
        /// </summary>
        /// <param name="preferredVolume">The desired volume of the user.</param>
        /// <param name="preferredLanguage">The local language of the user.</param>
        /// <param name="isLeftHanded">The isLeftHanded of the user. True is right-handed</param>
        /// <param name="mirrorMovementControls">option to mirror the Controller Layout if left-handed</param>
         /// <param name="personHeight">The desired height of the person.</param>
        /// <param name="patientHeight">The desired height of the patient.</param>
        /// /// <param name="magnifierZoom">The desired zoom of the magnifier</param>
        public UserPreferences(double preferredVolume, string preferredLanguage, bool isLeftHanded, bool mirrorMovementControls, float patientHeight, float personHeight, int magnifierZoom)
        {
            PreferredVolume = preferredVolume;
            PreferredLanguage = preferredLanguage;
            IsLeftHanded = isLeftHanded;
            MirrorMovementControls = mirrorMovementControls;
            PatientHeight = patientHeight;
            PersonHeight = personHeight;
            MagnifierZoom = magnifierZoom;
        }
    }
}
