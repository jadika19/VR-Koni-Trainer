using System;
using System.Collections.Generic;
using System.Linq;
using VR_Koni.Core;
using VR_Koni.Core.Repositories;

namespace VR_Koni.Infrastructure.Services
{
    /// <summary>
    /// Manages the active patient selection and fires OnPatientSelected on changes.
    /// Falls back to the first available patient when no stored selection exists.
    /// </summary>
    public class PatientSelectionService : IPatientSelectionService
    {
        private readonly IPatientRepository         patientRepo;
        private readonly IPatientSettingsRepository patientSettingsRepo;

        /// <inheritdoc/>
        public event Action<IPatientData> OnPatientSelected;

        /// <inheritdoc/>
        public IPatientData SelectedPatient { get; private set; }

        /// <inheritdoc/>
        public IReadOnlyList<IPatientData> AllPatients => patientRepo.GetAll();

        public PatientSelectionService(
            IPatientRepository         patientRepo,
            IPatientSettingsRepository patientSettingsRepo)
        {
            this.patientRepo         = patientRepo;
            this.patientSettingsRepo = patientSettingsRepo;
        }

        /// <inheritdoc/>
        public void Initialize(string username)
        {
            // SelectedPatientId persistence is not yet in AdminOperationSettings —
            // fall back to the first patient until that field is added (future step).
            SelectedPatient = patientRepo.GetAll().FirstOrDefault();
        }

        /// <inheritdoc/>
        public void SelectPatient(int patientId)
        {
            IPatientData patient = patientRepo.GetById(patientId);
            if (patient == null || patient == SelectedPatient) return;
            SelectedPatient = patient;
            OnPatientSelected?.Invoke(patient);
        }
    }
}
