using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Core.UI;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.PatientSelection.Scripts
{
    public class PatientSelectionSubView : IPatientSelectionView
    {
        public event Action<int> OnPatientPreviewed;
        public event Action<int> OnSetActivePatientRequested;
        public event Action<int, int, int> OnCutDepthSaveRequested;

        public ScrollView   PatientDescriptionScroll { get; private set; }
        public Label        PatientNameLabel         { get; private set; }
        public Label        PatientAgeLabel          { get; private set; }
        public Label        PatientChildWishLabel    { get; private set; }
        public Label        PatientDiagnosisLabel    { get; private set; }
        public Image        PatientImage             { get; private set; }
        public IntegerField MinDepthField            { get; private set; }
        public IntegerField MaxDepthField            { get; private set; }
        public Button       SaveCutDepthButton       { get; private set; }

        private DropdownField      patientDropdown;
        private Button             setActiveButton;
        private VisualElement      activePatientChip;
        private Label              saveConfirmLabel;
        private List<IPatientData> patients = new List<IPatientData>();
        private int                activePatientId;
        private int                previewedPatientId;

        public void SetupVisualElements(VisualElement root)
        {
            PatientDescriptionScroll = root.Q<ScrollView>("PatientDescriptionScroll");
            PatientNameLabel         = root.Q<Label>("PatientName");
            PatientAgeLabel          = root.Q<Label>("PatientAge");
            PatientChildWishLabel    = root.Q<Label>("PatientChildWish");
            PatientDiagnosisLabel    = root.Q<Label>("PatientDiagnosis");
            PatientImage             = root.Q<Image>("PatientImage");
            MinDepthField            = root.Q<IntegerField>("MinDepthField");
            MaxDepthField            = root.Q<IntegerField>("MaxDepthField");
            SaveCutDepthButton       = root.Q<Button>("SaveCutDepthButton");
            patientDropdown   = root.Q<DropdownField>("PatientDropdown");
            setActiveButton   = root.Q<Button>("SetActivePatientButton");
            activePatientChip = root.Q<VisualElement>("ActivePatientChip");
            saveConfirmLabel  = root.Q<Label>("SaveConfirmationLabel");

            activePatientChip.pickingMode    = PickingMode.Ignore;
            activePatientChip.style.display  = DisplayStyle.None;
            saveConfirmLabel.style.display   = DisplayStyle.None;

            SaveCutDepthButton.clicked += OnSaveCutDepthClicked;
            setActiveButton.clicked    += OnSetActiveClicked;

            patientDropdown.RegisterValueChangedCallback(_ =>
            {
                int idx = patientDropdown.index;
                if (idx < 0 || idx >= patients.Count) return;
                previewedPatientId = patients[idx].ID;
                RefreshButtonState();
                OnPatientPreviewed?.Invoke(previewedPatientId);
            });
        }

        public void LoadPatients(IReadOnlyList<IPatientData> allPatients, IPatientData activePatient)
        {
            patients = new List<IPatientData>(allPatients ?? Array.Empty<IPatientData>());
            patientDropdown.choices = patients.Select(p => $"{p.Name}  {FormatDiagnosis(p)}").ToList();

            if (activePatient != null)
            {
                int idx = patients.FindIndex(p => p.ID == activePatient.ID);
                patientDropdown.SetValueWithoutNotify(patientDropdown.choices.ElementAtOrDefault(idx) ?? "");
                previewedPatientId = activePatient.ID;
            }
            RefreshButtonState();
        }

        public void SetActivePatient(IPatientData patient)
        {
            activePatientId = patient.ID;
            RefreshButtonState();
        }

        public void ShowDetails(
            IPatientData patient,
            string formattedAge,
            string formattedChildWish,
            string formattedDiagnosis,
            string anamneseTitle,
            string befundTitle,
            int minDepth,
            int maxDepth)
        {
            PatientNameLabel.text      = patient.Name;
            PatientAgeLabel.text       = formattedAge;
            PatientChildWishLabel.text = formattedChildWish;
            PatientDiagnosisLabel.text = formattedDiagnosis;

            PatientChildWishLabel.EnableInClassList("positive", patient.ChildWish);
            PatientChildWishLabel.EnableInClassList("negative", !patient.ChildWish);

            PatientDescriptionScroll.Clear();
            AddDescriptionBlock(anamneseTitle, patient.MedicalHistory);
            AddDescriptionBlock(befundTitle, patient.CurrentMedication);

            Texture2D tex = patient.CervixUIScreenshot ?? Resources.Load<Texture2D>("UI/Patients/testCancer");
            if (tex != null) PatientImage.image = tex;

            MinDepthField.value = minDepth;
            MaxDepthField.value = maxDepth;
        }

        public void ResetViewSelections() { }

        private void RefreshButtonState()
        {
            bool isActive = activePatientId > 0 && previewedPatientId == activePatientId;
            setActiveButton.style.display   = isActive ? DisplayStyle.None : DisplayStyle.Flex;
            activePatientChip.style.display = isActive ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void OnSaveCutDepthClicked()
        {
            if (previewedPatientId <= 0) return;
            OnCutDepthSaveRequested?.Invoke(previewedPatientId, MinDepthField.value, MaxDepthField.value);
            ShowSaveConfirmation();
        }

        private void ShowSaveConfirmation()
        {
            saveConfirmLabel.style.display = DisplayStyle.Flex;
            saveConfirmLabel.schedule.Execute(() => saveConfirmLabel.style.display = DisplayStyle.None)
                            .StartingIn(2000);
        }

        private void OnSetActiveClicked()
        {
            if (previewedPatientId <= 0) return;
            OnSetActivePatientRequested?.Invoke(previewedPatientId);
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
            PatientDescriptionScroll.Add(block);
        }

        private static string FormatDiagnosis(IPatientData p) => $"CIN {p.CancerDiagnosis}";
    }
}