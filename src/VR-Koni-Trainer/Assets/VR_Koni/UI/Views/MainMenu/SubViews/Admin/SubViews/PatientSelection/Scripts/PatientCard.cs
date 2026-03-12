using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.Core;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.PatientSelection.Scripts
{
    public class PatientCard : VisualElement
    {
        private readonly Label nameLabel;
        private readonly Label diagnosisLabel;
        private readonly VisualElement difficultyDot;

        public int PatientId { get; private set; }

        public PatientCard()
        {
            VisualTreeAsset visualTree = Resources.Load<VisualTreeAsset>("UI/Patients/PatientCard");
            visualTree.CloneTree(this);

            nameLabel      = this.Q<Label>("PatientName");
            diagnosisLabel = this.Q<Label>("PatientDiagnosis");
            difficultyDot  = this.Q<VisualElement>("DifficultyDot");

            AddToClassList("patient-card");
        }

        public void Bind(IPatientData patient)
        {
            PatientId          = patient.ID;
            nameLabel.text      = patient.Name;
            diagnosisLabel.text = $"CIN {patient.CancerDiagnosis}";

            difficultyDot.RemoveFromClassList("difficulty-easy");
            difficultyDot.RemoveFromClassList("difficulty-medium");
            difficultyDot.RemoveFromClassList("difficulty-high");
            difficultyDot.AddToClassList(patient.Difficulty switch
            {
                PatientDifficulty.Easy      => "difficulty-easy",
                PatientDifficulty.Medium    => "difficulty-medium",
                PatientDifficulty.Difficult => "difficulty-high",
                _                           => "difficulty-easy"
            });
        }
    }
}
