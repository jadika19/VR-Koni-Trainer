using System.Collections.Generic;

namespace VR_Koni.Core.Repositories
{
    /// <summary>
    /// Defines read-only access to the patient catalog (ScriptableObjects at runtime).
    /// Returns IPatientData so Core has no dependency on KoniTrainer.PatientSelection.
    /// </summary>
    public interface IPatientRepository
    {
        /// <summary>Returns all available patients.</summary>
        IReadOnlyList<IPatientData> GetAll();

        /// <summary>Returns the patient with the given ID, or null if not found.</summary>
        IPatientData GetById(int id);
    }
}
