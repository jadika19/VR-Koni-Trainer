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
        /// <see cref="Handedness"/> gets or sets the handedness of the user.
        /// </summary>
        public bool Handedness { get; set; }

        /// <summary>
        /// <see cref="UserPreferences"/> initializes a new instance of the <see cref="UserPreferences"/> class with default values.
        /// </summary>
        public UserPreferences()
        {
            PreferredVolume = 100.0; 
            PreferredLanguage = "en";
            Handedness = false;
            PatientHeight = 0.0f;
            PersonHeight = 0.0f;
            MagnifierZoom = 0;
        }

        /// <summary>
        /// <see cref="UserPreferences"/> initializes a new instance of the <see cref="UserPreferences"/> class with specific values.
        /// </summary>
        /// <param name="preferredVolume">The desired volume of the user.</param>
        /// <param name="preferredLanguage">The local language of the user.</param>
        /// <param name="handedness">The handedness of the user. True is Righthanded</param>
         /// <param name="personHeight">The desired height of the person.</param>
        /// <param name="patientHeight">The desired height of the patient.</param>
        /// /// <param name="magnifierZoom">The desired zoom of the magnifier</param>
        public UserPreferences(double preferredVolume, string preferredLanguage, bool handedness, float patientHeight, float personHeight, int magnifierZoom)
        {
            PreferredVolume = preferredVolume;
            PreferredLanguage = preferredLanguage;
            Handedness = handedness;
            PatientHeight = patientHeight;
            PersonHeight = personHeight;
            MagnifierZoom = magnifierZoom;
        }
    }
}
