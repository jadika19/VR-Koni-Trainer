using System;
using System.Collections.Generic;

namespace VR_Koni.Core.UI
{
    public interface IPatientSelectionView
    {
        event Action<int> OnPatientPreviewed;
        event Action<int> OnSetActivePatientRequested;
        event Action<int, int, int> OnCutDepthSaveRequested;

        void LoadPatients(IReadOnlyList<IPatientData> patients, IPatientData activePatient);
        void ShowDetails(
            IPatientData patient,
            string formattedAge,
            string formattedChildWish,
            string formattedDiagnosis,
            string medHistoryTitle,
            string medicationTitle,
            int minDepth,
            int maxDepth);
        void SetActivePatient(IPatientData patient);
    }
}