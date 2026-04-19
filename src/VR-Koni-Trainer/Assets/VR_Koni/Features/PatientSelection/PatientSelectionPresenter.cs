using System;
using UnityEngine.Localization;
using VR_Koni.Core;
using VR_Koni.Core.UI;
using VR_Koni.GUI;
using static VR_Koni.UI.Base.LocalizationHelper;

namespace VR_Koni.Features.PatientSelection
{
    public class PatientSelectionPresenter : PresenterBase<IPatientSelectionView>, IDisposable
    {
        private readonly IPatientSelectionService service;

        private readonly LocalizedString medHistoryLabel = L("MainMenuAdminSubViewPatientSelectionTabMedicalHistoryTitle", ProjectConstants.UiToolKitLocalizationTableName);
        private readonly LocalizedString medicationLabel = L("MainMenuAdminSubViewPatientSelectionTabMedicationTitle",     ProjectConstants.UiToolKitLocalizationTableName);

        public PatientSelectionPresenter(IPatientSelectionService service)
        {
            this.service = service;
        }

        protected override void OnBind()
        {
            View.OnPatientSelected += HandlePatientSelected;
            View.OnCutDepthSaveRequested += HandleCutDepthSaveRequested;
            service.OnPatientSelected += HandleServicePatientSelected;
            View.LoadPatients(service.AllPatients, service.SelectedPatient);

            if (service.SelectedPatient != null)
                ShowAndHighlight(service.SelectedPatient);
        }

        protected override void OnUnbind()
        {
            View.OnPatientSelected -= HandlePatientSelected;
            View.OnCutDepthSaveRequested -= HandleCutDepthSaveRequested;
            service.OnPatientSelected -= HandleServicePatientSelected;
        }

        private void HandlePatientSelected(int patientId)
        {
            service.SelectPatient(patientId);
        }

        private void HandleServicePatientSelected(IPatientData patient)
        {
            if (patient != null)
                ShowAndHighlight(patient);
        }

        private void HandleCutDepthSaveRequested(int patientId, int minDepth, int maxDepth)
        {
            service.SaveCutSettings(patientId, minDepth, maxDepth);
        }

        private void ShowAndHighlight(IPatientData patient)
        {
            View.SetSelectedPatientId(patient.ID);

            (int dbMin, int dbMax) = service.GetCutSettings(patient.ID);
            int minDepth = dbMin != 0 ? dbMin : (int)patient.IdealCuttingDepth.x;
            int maxDepth = dbMax != 0 ? dbMax : (int)patient.IdealCuttingDepth.y;

            View.ShowDetails(
                patient,
                formattedAge:       $"{patient.Age}",
                formattedChildWish: patient.ChildWish ? "✓" : "✗",
                formattedDiagnosis: $"CIN {patient.CancerDiagnosis}",
                medHistoryTitle:    medHistoryLabel.GetLocalizedString(),
                medicationTitle:    medicationLabel.GetLocalizedString(),
                minDepth:           minDepth,
                maxDepth:           maxDepth
            );
        }

        public void Dispose()
        {
            Unbind();
        }
    }
}
