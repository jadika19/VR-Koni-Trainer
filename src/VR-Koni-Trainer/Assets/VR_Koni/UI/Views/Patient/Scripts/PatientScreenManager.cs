using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VContainer;
using VR_Koni.Core;
using VR_Koni.Features.Operation;
using VR_Koni.UI.Base;

namespace VR_Koni.UI.Views.Patient.Scripts
{
    public class PatientScreenManager : UIManager
    {
        protected override bool RequiresExplicitInitialize => true;

        private Label patientName;
        private Label patientAge;
        private Label patientChildWish;
        private Label patientDiagnosis;
        private Label parameterTitle;
        private Label minDepth;
        private Label maxDepth;
        private Label patientDescriptionTitle;
        private Label patientDescriptionText;
        private Label medicationDescriptionTitle;
        private Label medicationDescriptionText;

        private LocalizedString ageLocalized;
        private LocalizedString childWishLocalized;
        private LocalizedString yesLocalized;
        private LocalizedString noLocalized;
        private LocalizedString medicalHistoryLocalized;
        private LocalizedString medicationLocalized;
        private LocalizedString minCutLocalized;
        private LocalizedString maxCutLocalized;
        private LocalizedString diagnosisLocalized;
        private PatientScreenPresenter patientPresenter;

        [Inject]
        public void Construct(PatientScreenPresenter patientPresenter)
        {
            this.patientPresenter = patientPresenter;
        }

        public override void SetupVisualElements(VisualElement rootElement)
        {
            InitializeLocalization();

            patientName = rootElement.Q<Label>("PatientName");
            patientAge = rootElement.Q<Label>("PatientAge");
            patientChildWish = rootElement.Q<Label>("PatientChildWish");
            patientDiagnosis = rootElement.Q<Label>("PatientDiagnosis");
            parameterTitle = rootElement.Q<Label>("parameter-title");
            minDepth = rootElement.Q<Label>("MinDepth");
            maxDepth = rootElement.Q<Label>("MaxDepth");
            patientDescriptionTitle = rootElement.Q<Label>("patient-description-title");
            patientDescriptionText = rootElement.Q<Label>("patient-description-text");
            medicationDescriptionTitle = rootElement.Q<Label>("medication-description-title");
            medicationDescriptionText = rootElement.Q<Label>("medication-description-text");
        }

        private void InitializeLocalization()
        {
            string table = "UIToolkitStringTableCollection";

            ageLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "MainMenuAdminSubViewPatientSelectionTabAgeLabel"
            };
            childWishLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "MainMenuAdminSubViewPatientSelectionTabChildWishLabel"
            };
            yesLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "MainMenuAdminSubViewPatientSelectionTabYesValue"
            };
            noLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "MainMenuAdminSubViewPatientSelectionTabNoValue"
            };
            medicalHistoryLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "MainMenuAdminSubViewPatientSelectionTabMedicalHistoryTitle"
            };
            medicationLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "MainMenuAdminSubViewPatientSelectionTabMedicationTitle"
            };
            minCutLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "MainMenuAdminSubViewPatientSelectionTabMinCutLabel"
            };
            maxCutLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "MainMenuAdminSubViewPatientSelectionTabMaxCutLabel"
            };
            diagnosisLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "MainMenuAdminSubViewPatientSelectionTabDiagnosisLabel"
            };
        }

        public override void SubscribeToEvents()
        {
            patientPresenter.Bind(this);
        }

        public override void UnsubscribeFromEvents()
        {
            patientPresenter.Unbind();
        }

        public override void ResetViewSelections() {}

        public void ShowPatient(IPatientData patient)
        {
            if (patient == null)
                return;

            patientName.text = patient.Name;
            patientAge.text = $"{ageLocalized.GetLocalizedString()}: {patient.Age}";
            patientChildWish.text = $"{childWishLocalized.GetLocalizedString()}: " +
                                    $"{(patient.ChildWish ? yesLocalized.GetLocalizedString() : noLocalized.GetLocalizedString())}";
            patientDiagnosis.text = $"{diagnosisLocalized.GetLocalizedString()}: CIN {patient.CancerDiagnosis}";

            //TODO localize String "Cut parameters"
            parameterTitle.text = "Cut parameters";

            minDepth.text = $"{minCutLocalized.GetLocalizedString()}: {patient.IdealCuttingDepth.x} mm";
            maxDepth.text = $"{maxCutLocalized.GetLocalizedString()}: {patient.IdealCuttingDepth.y} mm";

            patientDescriptionTitle.text = $"{medicalHistoryLocalized.GetLocalizedString()}";
            patientDescriptionText.text = $"{patient.MedicalHistory}";
            medicationDescriptionTitle.text = $"{medicationLocalized.GetLocalizedString()}";
            medicationDescriptionText.text = $"{patient.CurrentMedication}";
        }
    }
}
