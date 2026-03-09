using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VR_Koni.Core.Repositories;
using VR_Koni.ScriptableObjects;

namespace VR_Koni.Core.Infrastructure.Repositories
{
    /// <summary>
    /// Read-only implementation of IPatientRepository backed by ScriptableObject assets.
    /// Loads from Resources/UI/Patients/ at construction time — no SQLite access.
    /// </summary>
    public class ResourcePatientRepository : IPatientRepository
    {
        private readonly IReadOnlyList<IPatientData> _patients;

        public ResourcePatientRepository()
        {
            // Matches DataManager.Instance getter: Resources.LoadAll<PatientSO>("UI/Patients")
            _patients = Resources.LoadAll<PatientSO>("UI/Patients")
                                 .Cast<IPatientData>()
                                 .ToList();
        }

        /// <inheritdoc/>
        public IReadOnlyList<IPatientData> GetAll() => _patients;

        /// <inheritdoc/>
        public IPatientData GetById(int id) =>
            _patients.FirstOrDefault(p => p.ID == id);
    }
}
