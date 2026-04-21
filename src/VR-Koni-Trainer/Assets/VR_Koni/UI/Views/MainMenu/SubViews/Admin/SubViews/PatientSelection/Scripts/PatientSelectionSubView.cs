using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Core.UI;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.PatientSelection.Scripts
{
    public class PatientSelectionSubView : IPatientSelectionView
    {
        private VisualElement root;
        private int selectedPatientId;

        public event Action<int> OnPatientSelected;
        public event Action<int, int, int> OnCutDepthSaveRequested;

        public ScrollView    PatientList              { get; private set; }
        public ScrollView    PatientDescriptionScroll { get; private set; }
        public Label         PatientNameLabel         { get; private set; }
        public Label         PatientAgeLabel          { get; private set; }
        public Label         PatientChildWishLabel    { get; private set; }
        public Label         PatientDiagnosisLabel    { get; private set; }
        public Image         PatientImage             { get; private set; }
        public IntegerField  MinDepthField            { get; private set; }
        public IntegerField  MaxDepthField            { get; private set; }
        public Button        SaveCutDepthButton       { get; private set; }
        public Label         DifficultyLabel          { get; private set; }

        public void SetupVisualElements(VisualElement rootElement)
        {
            root = rootElement;

            PatientList              = root.Q<ScrollView>("PatientList");
            PatientDescriptionScroll = root.Q<ScrollView>("PatientDescriptionScroll");
            PatientNameLabel         = root.Q<Label>("PatientName");
            PatientAgeLabel          = root.Q<Label>("PatientAge");
            PatientChildWishLabel    = root.Q<Label>("PatientChildWish");
            PatientDiagnosisLabel    = root.Q<Label>("PatientDiagnosis");
            PatientImage             = root.Q<Image>("PatientImage");
            MinDepthField            = root.Q<IntegerField>("MinDepthField");
            MaxDepthField            = root.Q<IntegerField>("MaxDepthField");
            SaveCutDepthButton       = root.Q<Button>("SaveCutDepthButton");
            DifficultyLabel          = root.Q<Label>("Difficulty");

            if (PatientList != null)
                PatientList.style.flexDirection = FlexDirection.Column;

            if (SaveCutDepthButton != null)
                SaveCutDepthButton.clicked += OnSaveCutDepthClicked;
        }

        public void LoadPatients(IReadOnlyList<IPatientData> patients, IPatientData currentSelection)
        {
            PatientList.Clear();

            foreach (IPatientData patient in patients ?? Array.Empty<IPatientData>())
            {
                PatientCard card = new();
                card.Bind(patient);
                card.RegisterCallback<ClickEvent>(_ => OnPatientSelected?.Invoke(patient.ID));
                PatientList.Add(card);
            }

            if (currentSelection != null)
                SetSelectedPatientId(currentSelection.ID);
        }

        public void ShowDetails(
            IPatientData patient,
            string formattedAge,
            string formattedChildWish,
            string formattedDiagnosis,
            string medHistoryTitle,
            string medicationTitle,
            int minDepth,
            int maxDepth)
        {
            PatientNameLabel.text      = patient.Name;
            PatientAgeLabel.text       = formattedAge;
            PatientChildWishLabel.text = formattedChildWish;
            PatientDiagnosisLabel.text = formattedDiagnosis;

            PatientDescriptionScroll.Clear();
            AddDescriptionBlock(medHistoryTitle, patient.MedicalHistory);
            AddDescriptionBlock(medicationTitle, patient.CurrentMedication);

            Texture2D tex = patient.CervixUIScreenshot
                         ?? Resources.Load<Texture2D>("UI/Patients/testCancer");
            if (tex != null) PatientImage.image = tex;

            MinDepthField.value = minDepth;
            MaxDepthField.value = maxDepth;

            DifficultyLabel.ClearClassList();
            DifficultyLabel.AddToClassList("difficulty-label");
            DifficultyLabel.AddToClassList(patient.Difficulty switch
            {
                PatientDifficulty.Easy      => "difficulty-easy",
                PatientDifficulty.Medium    => "difficulty-medium",
                PatientDifficulty.Difficult => "difficulty-high",
                _                           => "difficulty-easy"
            });
        }

        public void SetSelectedPatientId(int patientId)
        {
            selectedPatientId = patientId;

            foreach (PatientCard card in PatientList.Query<PatientCard>().ToList())
            {
                card.EnableInClassList("selected", card.PatientId == patientId);
            }
        }

        public void ResetViewSelections() { }

        private void OnSaveCutDepthClicked()
        {
            if (selectedPatientId <= 0) return;
            OnCutDepthSaveRequested?.Invoke(selectedPatientId, MinDepthField.value, MaxDepthField.value);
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
    }
}
