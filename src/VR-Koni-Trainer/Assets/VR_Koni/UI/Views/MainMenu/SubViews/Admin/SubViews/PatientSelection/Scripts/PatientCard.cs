using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.ScriptableObjects;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.PatientSelection.Scripts
{
    public class PatientCard : VisualElement
    {
        private readonly Label nameLabel;
        private readonly Label diagnosisLabel;
        private readonly VisualElement difficultyDot;

        public PatientSO Patient { get; private set; }

        public PatientCard()
        {
            VisualTreeAsset visualTree = Resources.Load<VisualTreeAsset>("UI/Patients/PatientCard");
            visualTree.CloneTree(this);

            nameLabel = this.Q<Label>("PatientName");
            diagnosisLabel = this.Q<Label>("PatientDiagnosis");
            difficultyDot = this.Q<VisualElement>("DifficultyDot");

            AddToClassList("patient-card");
        }

        public void Bind(PatientSO patient)
        {
            Patient = patient;

            nameLabel.text = patient.Name;

            diagnosisLabel.text = $"CIN {patient.CancerDiagnosis}";

            difficultyDot.RemoveFromClassList("difficulty-easy");
            difficultyDot.RemoveFromClassList("difficulty-medium");
            difficultyDot.RemoveFromClassList("difficulty-high");

            switch (patient.Difficulty)
            {
                case PatientDifficulty.Easy:
                    difficultyDot.AddToClassList("difficulty-easy");
                    break;

                case PatientDifficulty.Medium:
                    difficultyDot.AddToClassList("difficulty-medium");
                    break;

                case PatientDifficulty.Difficult:
                    difficultyDot.AddToClassList("difficulty-high");
                    break;
            }
        }
    }
}
