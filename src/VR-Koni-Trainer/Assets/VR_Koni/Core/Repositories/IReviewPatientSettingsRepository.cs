namespace VR_Koni.Core.Repositories
{
    /// <summary>
    /// Defines read-only access to per-patient settings from the active review source.
    /// </summary>
    public interface IReviewPatientSettingsRepository
    {
        /// <summary>Returns the stored settings for the given patient in the active review source.</summary>
        PatientSettings GetForPatient(int patientId);
    }
}
