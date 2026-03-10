using System.Collections.Generic;
using System.Linq;
using VR_Koni.Core;
using VR_Koni.Core.Repositories;

namespace VR_Koni.Infrastructure.Resources
{
    /// <summary>
    /// Read-only implementation of IPatientRepository backed by ScriptableObject assets.
    /// Loads from Resources/UI/Patients/ at construction time — no SQLite access.
    /// </summary>
    public class ResourcePatientRepository : IPatientRepository
    {
        private readonly IReadOnlyList<IPatientData> patients = UnityEngine.Resources.LoadAll<UnityEngine.ScriptableObject>("UI/Patients")
                                                                           .OfType<IPatientData>()
                                                                           .ToList();

        // Matches DataManager.Instance getter: Resources.LoadAll<PatientSO>("UI/Patients")

        /// <inheritdoc/>
        public IReadOnlyList<IPatientData> GetAll() => patients;

        /// <inheritdoc/>
        public IPatientData GetById(int id) =>
            patients.FirstOrDefault(p => p.ID == id);
    }
}
