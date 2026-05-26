using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VContainer;
using VR_Koni.Core;
using VR_Koni.UI.Base;
using VR_Koni.UI.Operation;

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
        private Label depthRange;
        private Label preexistingCondition;

        private LocalizedString ageLocalized;
        private LocalizedString childWishLocalized;
        private LocalizedString yesLocalized;
        private LocalizedString noLocalized;
        private LocalizedString parameterTitleLocalized;
        private LocalizedString diagnosisLocalized;
        private LocalizedString preexistingConditionLocalized;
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
            depthRange = rootElement.Q<Label>("DepthRange");
            preexistingCondition = rootElement.Q<Label>("PreExistingCondition");//UXMl
        }

        private void InitializeLocalization()
        {
            var table = ProjectConstants.StringTableMainMenu;

            ageLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "Admin.PatientSelection.Age.Label"
            };
            childWishLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "Admin.PatientSelection.ChildWish.Label"
            };
            yesLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "Admin.PatientSelection.Yes.Value"
            };
            noLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "Admin.PatientSelection.No.Value"
            };
            diagnosisLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "Admin.PatientSelection.Diagnosis.Label"
            };
            parameterTitleLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "Admin.PatientSelection.CutParameters.Title"
            };
            preexistingConditionLocalized = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "Admin.PatientSelection.PreexistingCondition.Label"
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

        public void ShowPatient(IPatientData patient, int minCutDepth, int maxCutDepth)
        {
            if (patient == null)
                return;

            patientName.text = patient.Name;
            patientAge.text = $"{ageLocalized.GetLocalizedString()}: {patient.Age}";
            patientChildWish.text = $"{childWishLocalized.GetLocalizedString()}: " +
                                    $"{(patient.ChildWish ? yesLocalized.GetLocalizedString() : noLocalized.GetLocalizedString())}";
            patientDiagnosis.text = $"{diagnosisLocalized.GetLocalizedString()}: CIN {patient.CancerDiagnosis}";
            preexistingCondition.text = $"{preexistingConditionLocalized.GetLocalizedString()}: {patient.PreexistingCondition}";
            parameterTitle.text = parameterTitleLocalized.GetLocalizedString();
            depthRange.text = $"{minCutDepth} - {maxCutDepth} mm";
            

        }
    }
}
