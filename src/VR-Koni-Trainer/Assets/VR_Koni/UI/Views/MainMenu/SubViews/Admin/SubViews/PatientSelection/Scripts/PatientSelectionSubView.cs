using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Core.UI;
using VR_Koni.UI.Common.Scripts.Components.InfoHover;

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
        public TextField    MinDepthField            { get; private set; }
        public TextField    MaxDepthField            { get; private set; }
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
            MinDepthField            = root.Q<TextField>("MinDepthField");
            MaxDepthField            = root.Q<TextField>("MaxDepthField");
            SaveCutDepthButton       = root.Q<Button>("SaveCutDepthButton");
            MinDepthField.RegisterValueChangedCallback(OnDepthFieldChanged);
            MaxDepthField.RegisterValueChangedCallback(OnDepthFieldChanged);
            patientDropdown   = root.Q<DropdownField>("PatientDropdown");
            setActiveButton   = root.Q<Button>("SetActivePatientButton");
            activePatientChip = root.Q<VisualElement>("ActivePatientChip");
            saveConfirmLabel  = root.Q<Label>("SaveConfirmationLabel");

            activePatientChip.pickingMode      = PickingMode.Ignore;
            activePatientChip.style.display    = DisplayStyle.None;
            saveConfirmLabel.style.visibility  = Visibility.Hidden;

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
            patients       = new List<IPatientData>(allPatients ?? Array.Empty<IPatientData>());
            activePatientId = activePatient?.ID ?? 0;

            patientDropdown.choices = BuildChoices();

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
            activePatientId  = patient.ID;
            int currentIdx   = patientDropdown.index;
            patientDropdown.choices = BuildChoices();
            if (currentIdx >= 0 && currentIdx < patientDropdown.choices.Count)
                patientDropdown.SetValueWithoutNotify(patientDropdown.choices[currentIdx]);
            RefreshButtonState();
        }

        public void ShowDetails(
            IPatientData patient,
            string formattedAge,
            string formattedChildWish,
            string formattedDiagnosis,
            string anamneseTitle,
            string findingsTitle,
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
            AddDescriptionBlock(anamneseTitle, patient.Anamnese);
            AddDescriptionBlock(findingsTitle, patient.Findings);

            Texture2D tex = patient.CervixUIScreenshot ?? Resources.Load<Texture2D>("UI/Patients/testCancer");
            if (tex != null) PatientImage.image = tex;

            MinDepthField.value = minDepth.ToString();
            MaxDepthField.value = maxDepth.ToString();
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
            int minDepth = ParseDepth(MinDepthField.value);
            int maxDepth = ParseDepth(MaxDepthField.value);
            OnCutDepthSaveRequested?.Invoke(previewedPatientId, minDepth, maxDepth);
            ShowSaveConfirmation();
        }

        private void ShowSaveConfirmation()
        {
            SaveCutDepthButton.style.display  = DisplayStyle.None;
            saveConfirmLabel.style.visibility = Visibility.Visible;
            saveConfirmLabel.schedule.Execute(() =>
            {
                saveConfirmLabel.style.visibility = Visibility.Hidden;
                SaveCutDepthButton.style.display  = DisplayStyle.Flex;
            }).StartingIn(2000);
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

        private void AddLastDescriptionBlock(string title, string content)
        {
            VisualElement block = new VisualElement();
            block.AddToClassList("description-block");

            Label titleLabel = new Label(title);
            titleLabel.AddToClassList("description-title");

            Label contentLabel = new Label(content);
            contentLabel.AddToClassList("description-text");

            var lletzLabel = new Label("LLETZ-Score");
            lletzLabel.AddToClassList("lletz-score-label");

            var infoHover = new InfoHover { Table = "Statistics", TableEntry = "Graph.LLETZScore.Explanation" };
            infoHover.AddToClassList("patient-lletz-info");

            VisualElement lletzRow = new VisualElement();
            lletzRow.AddToClassList("lletz-score-row");
            lletzRow.Add(lletzLabel);
            lletzRow.Add(infoHover);

            VisualElement contentRow = new VisualElement();
            contentRow.AddToClassList("description-content-row");
            contentRow.Add(contentLabel);
            contentRow.Add(lletzRow);

            // Nach dem Anhängen HierarchyDepth setzen damit infoBox über der ScrollView liegt
            infoHover.schedule.Execute(() => infoHover.HierarchyDepth = 6).ExecuteLater(0);

            block.Add(titleLabel);
            block.Add(contentRow);
            PatientDescriptionScroll.Add(block);
        }
        private static void OnDepthFieldChanged(ChangeEvent<string> evt)
        {
            if (evt.target is not TextField field) return;

            string digitsOnly = new string(evt.newValue.Where(char.IsDigit).ToArray());
            if (digitsOnly != evt.newValue)
                field.SetValueWithoutNotify(digitsOnly);
        }

        private static int ParseDepth(string text) =>
            int.TryParse(text, out int value) ? value : 0;

        private List<string> BuildChoices() =>
            patients.Select(p => p.ID == activePatientId
                ? $"● {p.Name}  {FormatDiagnosis(p)}"
                : $"{p.Name}  {FormatDiagnosis(p)}")
            .ToList();

        private static string FormatDiagnosis(IPatientData p) => $"CIN {p.CancerDiagnosis}";
    }
}