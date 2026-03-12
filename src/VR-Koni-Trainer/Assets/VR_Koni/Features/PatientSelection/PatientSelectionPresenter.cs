using System;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.GUI;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.PatientSelection.Scripts;
using VR_Koni.UserData;
using static VR_Koni.UI.Base.LocalizationHelper;

namespace VR_Koni.Features.PatientSelection
{
    public class PatientSelectionPresenter : IDisposable
    {
        private readonly IPatientSelectionService service;
        private PatientSelectionSubView view;

        private readonly LocalizedString ageLabel        = L("MainMenuAdminSubViewPatientSelectionTabAgeLabel",          ProjectConstants.UiToolKitLocalizationTableName);
        private readonly LocalizedString yesLabel        = L("MainMenuAdminSubViewPatientSelectionTabYesValue",           ProjectConstants.UiToolKitLocalizationTableName);
        private readonly LocalizedString noLabel         = L("MainMenuAdminSubViewPatientSelectionTabNoValue",            ProjectConstants.UiToolKitLocalizationTableName);
        private readonly LocalizedString diagnosisLabel  = L("MainMenuAdminSubViewPatientSelectionTabDiagnosisLabel",     ProjectConstants.UiToolKitLocalizationTableName);
        private readonly LocalizedString medHistoryLabel = L("MainMenuAdminSubViewPatientSelectionTabMedicalHistoryTitle",ProjectConstants.UiToolKitLocalizationTableName);
        private readonly LocalizedString medicationLabel = L("MainMenuAdminSubViewPatientSelectionTabMedicationTitle",    ProjectConstants.UiToolKitLocalizationTableName);
        private readonly LocalizedString minCutLabel     = L("MainMenuAdminSubViewPatientSelectionTabMinCutLabel",        ProjectConstants.UiToolKitLocalizationTableName);
        private readonly LocalizedString maxCutLabel     = L("MainMenuAdminSubViewPatientSelectionTabMaxCutLabel",        ProjectConstants.UiToolKitLocalizationTableName);

        public PatientSelectionPresenter(IPatientSelectionService service)
        {
            this.service = service;
        }

        public void Bind(PatientSelectionSubView view)
        {
            this.view = view;
            BuildPatientList();
            if (service.SelectedPatient != null)
                ShowAndHighlight(service.SelectedPatient);
        }

        private void BuildPatientList()
        {
            view.PatientList.Clear();
            foreach (IPatientData patient in service.AllPatients)
            {
                PatientCard card = new();
                card.Bind(patient);
                card.RegisterCallback<ClickEvent>(_ => OnCardClicked(patient));
                view.PatientList.Add(card);
            }
        }

        private void OnCardClicked(IPatientData patient)
        {
            service.SelectPatient(patient.ID);
            DataManager.Instance.SetSelectedPatient(patient.ID, false); // legacy CancerText sync
            ShowAndHighlight(patient);
        }

        private void ShowAndHighlight(IPatientData patient)
        {
            foreach (VisualElement child in view.PatientList.Children())
            {
                child.EnableInClassList("selected",
                    child is PatientCard card && card.PatientId == patient.ID);
            }

            bool childWish = patient.ChildWish;
            view.ShowDetails(
                patient,
                formattedAge:       $"{ageLabel.GetLocalizedString()}: {patient.Age}",
                formattedChildWish: childWish ? yesLabel.GetLocalizedString() : noLabel.GetLocalizedString(),
                formattedDiagnosis: $"{diagnosisLabel.GetLocalizedString()}: CIN {patient.CancerDiagnosis}",
                medHistoryTitle:    medHistoryLabel.GetLocalizedString(),
                medicationTitle:    medicationLabel.GetLocalizedString(),
                minCutLabel:        $"{minCutLabel.GetLocalizedString()}: {patient.IdealCuttingDepth.x} mm",
                maxCutLabel:        $"{maxCutLabel.GetLocalizedString()}: {patient.IdealCuttingDepth.y} mm"
            );
        }

        public void Dispose() { }
    }
}
