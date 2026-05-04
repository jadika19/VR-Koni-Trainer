using System;
using System.Collections.Generic;
using System.Linq;
using VR_Koni.Core;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using PatientSettingsRecord = VR_Koni.Core.Repositories.PatientSettings;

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
        private readonly IAdminSettingsRepository   adminRepo;
        private string currentUsername;

        /// <inheritdoc/>
        public event Action<IPatientData> OnPatientSelected;

        /// <inheritdoc/>
        public IPatientData SelectedPatient { get; private set; }

        /// <inheritdoc/>
        public IReadOnlyList<IPatientData> AllPatients => patientRepo.GetAll();

        public PatientSelectionService(
            IPatientRepository         patientRepo,
            IPatientSettingsRepository patientSettingsRepo,
            IAdminSettingsRepository   adminRepo)
        {
            this.patientRepo         = patientRepo;
            this.patientSettingsRepo = patientSettingsRepo;
            this.adminRepo           = adminRepo;
        }

        /// <inheritdoc/>
        public void Initialize(string username)
        {
            currentUsername = username;
            AdminOperationSettings settings = adminRepo.GetForUser(username);
            SelectedPatient = patientRepo.GetById(settings.SelectedPatientId)
                           ?? patientRepo.GetAll().FirstOrDefault();
        }

        /// <inheritdoc/>
        public void SelectPatient(int patientId)
        {
            IPatientData patient = patientRepo.GetById(patientId);
            if (patient == null) return;
            if (SelectedPatient != null && patient.ID == SelectedPatient.ID)
            {
                OnPatientSelected?.Invoke(patient);
                return;
            }

            SelectedPatient = patient;

            AdminOperationSettings settings = adminRepo.GetForUser(currentUsername);
            settings.SelectedPatientId = patientId;
            adminRepo.Save(currentUsername, settings);

            OnPatientSelected?.Invoke(patient);
        }

        /// <inheritdoc/>
        public (int Min, int Max) GetCutSettings(int patientId)
        {
            var s = patientSettingsRepo.GetForPatient(patientId);
            return (s.IdealCutDepthMin, s.IdealCutDepthMax);
        }

        /// <inheritdoc/>
        public void SaveCutSettings(int patientId, int minDepth, int maxDepth)
        {
            patientSettingsRepo.Save(patientId, new PatientSettingsRecord
            {
                PatientId        = patientId,
                IdealCutDepthMin = minDepth,
                IdealCutDepthMax = maxDepth,
            });
        }
    }
}
