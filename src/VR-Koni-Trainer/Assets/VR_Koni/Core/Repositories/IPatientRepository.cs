using System.Collections.Generic;

namespace VR_Koni.Core.Repositories
{
    /// <summary>
    /// Definiert den Lesezugriff auf den Patienten-Katalog aus ScriptableObjects. Schreiboperationen sind zur Laufzeit nicht vorgesehen.
    /// </summary>
    public interface IPatientRepository
    {
        /// <summary>Gibt alle verfügbaren Patienten-ScriptableObjects zurück.</summary>
        IReadOnlyList<PatientSO> GetAll();

        /// <summary>Gibt den Patienten mit der angegebenen ID zurück, oder null wenn nicht gefunden.</summary>
        PatientSO GetById(int id);
    }
}
