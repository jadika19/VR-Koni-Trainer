using System;
using System.Collections.Generic;

namespace VR_Koni.Core.Services
{
    /// <summary>
    /// Defines access to the patient selection and the associated PatientSelected event.
    /// </summary>
    public interface IPatientSelectionService
    {
        /// <summary>Fired when the admin selects a different patient.</summary>
        event Action<IPatientData> OnPatientSelected;
    
        /// <summary>The currently selected patient. Null until Initialize() has been called.</summary>
        IPatientData SelectedPatient { get; }

        /// <summary>All available patients from the SO catalog.</summary>
        IReadOnlyList<IPatientData> AllPatients { get; }

        /// <summary>Loads the last selected patient from the admin settings of the given user.</summary>
        void Initialize(string username);

        /// <summary>Selects the patient with the given ID and fires PatientSelected when the selection changes.</summary>
        void SelectPatient(int patientId);

        /// <summary>Returns the stored cut depth overrides for a patient. Values of 0 mean "no override".</summary>
        (int Min, int Max) GetCutSettings(int patientId);

        /// <summary>Persists admin-edited cut depth values for a patient.</summary>
        void SaveCutSettings(int patientId, int minDepth, int maxDepth);
    }
}
