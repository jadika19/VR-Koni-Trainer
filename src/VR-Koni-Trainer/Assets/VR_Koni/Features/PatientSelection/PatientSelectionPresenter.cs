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
        private EventCallback<ClickEvent> saveClickCallback;

        private readonly LocalizedString medHistoryLabel = L("MainMenuAdminSubViewPatientSelectionTabMedicalHistoryTitle", ProjectConstants.UiToolKitLocalizationTableName);
        private readonly LocalizedString medicationLabel = L("MainMenuAdminSubViewPatientSelectionTabMedicationTitle",     ProjectConstants.UiToolKitLocalizationTableName);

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
            foreach (PatientCard card in view.PatientList.Query<PatientCard>().ToList())
            {
                card.EnableInClassList("selected", card.PatientId == patient.ID);
            }

            (int dbMin, int dbMax) = service.GetCutSettings(patient.ID);
            int minDepth = dbMin != 0 ? dbMin : (int)patient.IdealCuttingDepth.x;
            int maxDepth = dbMax != 0 ? dbMax : (int)patient.IdealCuttingDepth.y;

            view.ShowDetails(
                patient,
                formattedAge:       $"{patient.Age}",
                formattedChildWish: patient.ChildWish ? "✓" : "✗",
                formattedDiagnosis: $"CIN {patient.CancerDiagnosis}",
                medHistoryTitle:    medHistoryLabel.GetLocalizedString(),
                medicationTitle:    medicationLabel.GetLocalizedString(),
                minDepth:           minDepth,
                maxDepth:           maxDepth
            );

            WireSaveButton(patient);
        }

        private void WireSaveButton(IPatientData patient)
        {
            if (saveClickCallback != null)
                view.SaveCutDepthButton.UnregisterCallback<ClickEvent>(saveClickCallback);
            saveClickCallback = _ => service.SaveCutSettings(
                patient.ID,
                view.MinDepthField.value,
                view.MaxDepthField.value);
            view.SaveCutDepthButton.RegisterCallback<ClickEvent>(saveClickCallback);
        }

        public void Dispose() { }
    }
}
