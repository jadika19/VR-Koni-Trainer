using System;
using System.Linq;
using UnityEngine.Localization;
using VR_Koni.Core;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using static VR_Koni.UI.Base.LocalizationHelper;

namespace VR_Koni.UI.MainMenu
{
    public class PatientSelectionPresenter : PresenterBase<IPatientSelectionView>, IDisposable
    {
        private readonly IPatientSelectionService service;

        private readonly LocalizedString medHistoryLabel = L("Admin.PatientSelection.MedicalHistory.Title", ProjectConstants.StringTableMainMenu);
        private readonly LocalizedString medicationLabel = L("Admin.PatientSelection.Medication.Title",     ProjectConstants.StringTableMainMenu);

        public PatientSelectionPresenter(IPatientSelectionService service)
        {
            this.service = service;
        }

        protected override void OnBind()
        {
            View.OnPatientPreviewed          += HandlePatientPreviewed;
            View.OnSetActivePatientRequested += HandleSetActivePatientRequested;
            View.OnCutDepthSaveRequested     += HandleCutDepthSaveRequested;
            service.OnPatientSelected        += HandleServicePatientSelected;

            View.LoadPatients(service.AllPatients, service.SelectedPatient);

            if (service.SelectedPatient != null)
            {
                ShowDetailsForPatient(service.SelectedPatient);
                View.SetActivePatient(service.SelectedPatient);
            }
        }

        protected override void OnUnbind()
        {
            View.OnPatientPreviewed          -= HandlePatientPreviewed;
            View.OnSetActivePatientRequested -= HandleSetActivePatientRequested;
            View.OnCutDepthSaveRequested     -= HandleCutDepthSaveRequested;
            service.OnPatientSelected        -= HandleServicePatientSelected;
        }

        private void HandlePatientPreviewed(int patientId)
        {
            IPatientData patient = service.AllPatients.FirstOrDefault(p => p.ID == patientId);
            if (patient != null) ShowDetailsForPatient(patient);
        }

        private void HandleSetActivePatientRequested(int patientId) => service.SelectPatient(patientId);

        private void HandleServicePatientSelected(IPatientData patient)
        {
            if (patient == null) return;
            ShowDetailsForPatient(patient);
            View.SetActivePatient(patient);
        }

        private void HandleCutDepthSaveRequested(int patientId, int min, int max)
            => service.SaveCutSettings(patientId, min, max);

        private void ShowDetailsForPatient(IPatientData patient)
        {
            (int dbMin, int dbMax) = service.GetCutSettings(patient.ID);
            View.ShowDetails(
                patient,
                formattedAge:       $"{patient.Age}",
                formattedChildWish: patient.ChildWish ? "✓" : "✗",
                formattedDiagnosis: $"CIN {patient.CancerDiagnosis}",
                medHistoryTitle:    medHistoryLabel.GetLocalizedString(),
                medicationTitle:    medicationLabel.GetLocalizedString(),
                minDepth:           dbMin != 0 ? dbMin : (int)patient.IdealCuttingDepth.x,
                maxDepth:           dbMax != 0 ? dbMax : (int)patient.IdealCuttingDepth.y
            );
        }

        public void Dispose()
        {
            Unbind();
        }
    }
}