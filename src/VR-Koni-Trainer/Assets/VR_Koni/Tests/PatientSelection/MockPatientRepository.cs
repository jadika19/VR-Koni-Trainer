#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using VR_Koni.Core;
using VR_Koni.Core.Repositories;

namespace VR_Koni.Tests.PatientSelection
{
    public class MockPatientRepository : IPatientRepository
    {
        private readonly List<IPatientData> patients = new();

        public void Seed(IPatientData patient) => patients.Add(patient);

        public IReadOnlyList<IPatientData> GetAll() => patients;

        public IPatientData GetById(int id) => patients.FirstOrDefault(p => p.ID == id);
    }
}
#endif
