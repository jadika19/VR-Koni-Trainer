using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Localization;
using VR_Koni.ScriptableObjects;
using VR_Koni.Domain;
using System.Data;
using System.Collections.Generic;
using System.Linq;
using VR_Koni.UserData;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.PatientSelection.Scripts
{
    public class PatientSelectionSubView
    {
        private VisualElement root;
        private ScrollView patientList;
        private ScrollView patientDescriptionScroll;

        private Label patientNameLabel;
        private Label patientAgeLabel;
        private Label patientChildWishLabel;
        private Label patientDiagnosisLabel;

        private Image patientImage;
        private Label minDepthLabel;
        private Label maxDepthLabel;
        private Label difficultyLabel;

        private LocalizedString ageLocalized;
        private LocalizedString childWishLocalized;
        private LocalizedString yesLocalized;
        private LocalizedString noLocalized;
        private LocalizedString difficultyEasy;
        private LocalizedString difficultyMedium;
        private LocalizedString difficultyDifficult;
        private LocalizedString medicalHistoryLocalized;
        private LocalizedString medicationLocalized;
        private LocalizedString minCutLocalized;
        private LocalizedString maxCutLocalized;
        private LocalizedString diagnosisLocalized;
        
        public void SetupVisualElements(VisualElement rootElement)
        {
            root = rootElement;

            InitializeLocalization();

            patientList = root.Q<ScrollView>("PatientList");
            patientDescriptionScroll = root.Q<ScrollView>("PatientDescriptionScroll");

            patientNameLabel = root.Q<Label>("PatientName");
            patientAgeLabel = root.Q<Label>("PatientAge");
            patientChildWishLabel = root.Q<Label>("PatientChildWish");
            patientDiagnosisLabel = root.Q<Label>("PatientDiagnosis");

            patientImage = root.Q<Image>("PatientImage");
            minDepthLabel = root.Q<Label>("MinDepth");
            maxDepthLabel = root.Q<Label>("MaxDepth");
            difficultyLabel = root.Q<Label>("Difficulty");

            LoadPatients();
        }

        private void InitializeLocalization() {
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
            difficultyEasy = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "MainMenuAdminSubViewPatientSelectionTabDifficultyEasy"
            };
            difficultyMedium = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "MainMenuAdminSubViewPatientSelectionTabDifficultyMedium"
            };
            difficultyDifficult = new LocalizedString
            {
                TableReference = table,
                TableEntryReference = "MainMenuAdminSubViewPatientSelectionTabDifficultyHigh"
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
        
        private void LoadPatients()
        {
            patientList.Clear();
            patientList.style.flexDirection = FlexDirection.Column;

            List<PatientSO> patients = DataManager.Instance.Patients;

            if (patients.Count == 0)
            {
                Debug.LogError("No Patients found in Resources/UI/Patients!");
                return;
            }

            PatientCard selectedCard = patientList.Q<PatientCard>();

            foreach (PatientSO patient in patients)
            {
                PatientCard card = new();
                card.Bind(patient);

                card.RegisterCallback<ClickEvent>(evt =>
                {
                    evt.StopPropagation();
                    SelectPatient(patient, card);
                });

                patientList.Add(card);

                if (patient.ID == DataManager.Instance.SelectedPatient.ID)
                {
                    selectedCard = card;
                }
            }

            
            if (patients.Count > 0)
                SelectPatient(DataManager.Instance.SelectedPatient, selectedCard);
            
        }
        
        private void SelectPatient(PatientSO patient, PatientCard card)
        {
            foreach (VisualElement child in patientList.Children())
            {
                child.RemoveFromClassList("selected");
            }

            card.AddToClassList("selected");
            UpdateDetails(patient);
            DataManager.Instance.SetSelectedPatient(patient.ID, true);
        }

        private void UpdateDetails(PatientSO patient) {

            
            patientNameLabel.text = patient.Name;
            patientAgeLabel.text = $"{ageLocalized.GetLocalizedString()}: {patient.Age}";
            patientChildWishLabel.text = $"{childWishLocalized.GetLocalizedString()}: " +
                                     $"{(patient.ChildWish ? yesLocalized.GetLocalizedString() : noLocalized.GetLocalizedString())}";
            patientDiagnosisLabel.text = $"{diagnosisLocalized.GetLocalizedString()}: CIN {patient.CancerDiagnosis}";

            patientDescriptionScroll.Clear();
            AddDescriptionBlock(medicalHistoryLocalized.GetLocalizedString(), patient.MedicalHistory);
            AddDescriptionBlock(medicationLocalized.GetLocalizedString(), patient.CurrentMedication);

            Texture2D tex = patient.CervixUIScreenshot ? patient.CervixUIScreenshot : Resources.Load<Texture2D>("UI/Patients/testCancer");
            if (tex != null)
                patientImage.image = tex;

            minDepthLabel.text = $"{minCutLocalized.GetLocalizedString()}: {patient.IdealCuttingDepth.x} mm";
            maxDepthLabel.text = $"{maxCutLocalized.GetLocalizedString()}: {patient.IdealCuttingDepth.y} mm";

            difficultyLabel.ClearClassList();
            difficultyLabel.AddToClassList("difficulty-label");

            switch (patient.Difficulty)
            {
                case PatientDifficulty.Easy:
                    difficultyLabel.text = difficultyEasy.GetLocalizedString();
                    difficultyLabel.AddToClassList("difficulty-easy");
                    break;

                case PatientDifficulty.Medium:
                    difficultyLabel.text = difficultyMedium.GetLocalizedString();
                    difficultyLabel.AddToClassList("difficulty-medium");
                    break;

                case PatientDifficulty.Difficult:
                    difficultyLabel.text = difficultyDifficult.GetLocalizedString();
                    difficultyLabel.AddToClassList("difficulty-high");
                    break;
            }
        }
        
        private void AddDescriptionBlock(string title, string content)
        {
            VisualElement block = new VisualElement();
            block.AddToClassList("description-block");

            Label titleLabel = new Label(title);
            titleLabel.AddToClassList("description-title");

            Label contentLabel = new Label(content);
            contentLabel.AddToClassList("description-text");

            block.Add(titleLabel);
            block.Add(contentLabel);

            patientDescriptionScroll.Add(block);
        }
    }
}
