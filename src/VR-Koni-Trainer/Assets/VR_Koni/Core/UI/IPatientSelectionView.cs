using System;
using System.Collections.Generic;
using VR_Koni.Core;

namespace VR_Koni.Core.UI
{
    public interface IPatientSelectionView
    {
        event Action<int> OnPatientSelected;
        event Action<int, int, int> OnCutDepthSaveRequested;

        void LoadPatients(IReadOnlyList<IPatientData> patients, IPatientData currentSelection);
        void ShowDetails(
            IPatientData patient,
            string formattedAge,
            string formattedChildWish,
            string formattedDiagnosis,
            string medHistoryTitle,
            string medicationTitle,
            int minDepth,
            int maxDepth);
        void SetSelectedPatientId(int patientId);
    }
}
