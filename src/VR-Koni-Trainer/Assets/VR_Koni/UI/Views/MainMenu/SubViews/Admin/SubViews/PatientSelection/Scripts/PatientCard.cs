using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.Core;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.PatientSelection.Scripts
{
    public class PatientCard : VisualElement
    {
        private readonly Label nameLabel;
        private readonly Label diagnosisLabel;

        public int PatientId { get; private set; }

        public PatientCard()
        {
            VisualTreeAsset visualTree = Resources.Load<VisualTreeAsset>("UI/Patients/PatientCard");
            visualTree.CloneTree(this);

            nameLabel      = this.Q<Label>("PatientName");
            diagnosisLabel = this.Q<Label>("PatientDiagnosis");

            AddToClassList("patient-card");
        }

        public void Bind(IPatientData patient)
        {
            PatientId           = patient.ID;
            nameLabel.text      = patient.Name;
            diagnosisLabel.text = $"CIN {patient.CancerDiagnosis}";
        }
    }
}
