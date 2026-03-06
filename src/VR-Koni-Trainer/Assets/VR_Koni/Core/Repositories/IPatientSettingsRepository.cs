using VR_Koni.Domain;

namespace VR_Koni.Core.Repositories
{
    /// <summary>
    /// Defines access to editable admin overrides for per-patient parameters in SQLite.
    /// </summary>
    public interface IPatientSettingsRepository
    {
        /// <summary>Returns the stored settings for the given patient.</summary>
        PatientSettings GetForPatient(int patientId);

        /// <summary>Saves or overwrites the settings for the given patient.</summary>
        void Save(int patientId, PatientSettings settings);
    }

    // PatientSO.IdealCuttingDepth is a ScriptableObject field — read-only at runtime.
    // PatientSettings mirrors the editable admin overrides in SQLite.
    // At operation start, OperationEntryPoint merges both sources:
    //   SO value serves as default, SQLite override takes precedence when != 0.
    /// <summary>
    /// Contains admin-editable cutting depth parameters for a single patient. Value 0 means "no override".
    /// </summary>
    public class PatientSettings
    {
        /// <summary>Database key of the associated patient.</summary>
        public int PatientId { get; set; }

        /// <summary>Minimum cutting depth in millimeters. Override for PatientSO.IdealCuttingDepth.x</summary>
        public int IdealCutDepthMin { get; set; }   // Override for PatientSO.IdealCuttingDepth.x

        /// <summary>Maximum cutting depth in millimeters. Override for PatientSO.IdealCuttingDepth.y</summary>
        public int IdealCutDepthMax { get; set; }   // Override for PatientSO.IdealCuttingDepth.y
    }
}
