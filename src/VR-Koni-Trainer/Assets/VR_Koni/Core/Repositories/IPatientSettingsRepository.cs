using VR_Koni.Domain;

namespace VR_Koni.Core.Repositories
{
    public class IPatientSettingsRepository
    {
        /// <summary>Gibt die gespeicherten Einstellungen für den angegebenen Patienten zurück.</summary>
        PatientSettings GetForPatient(int patientId);

        /// <summary>Speichert oder überschreibt die Einstellungen für den angegebenen Patienten.</summary>
        void Save(int patientId, PatientSettings settings);
    }
}
