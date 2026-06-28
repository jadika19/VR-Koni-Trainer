using System.Collections.Generic;
using VR_Koni.Domain;

namespace VR_Koni.Core.UI
{
    public interface IStatisticsView
    {
        void LoadData(List<Surgery> surgeries, bool isSourceEmpty);
        void SetReviewSourceInfo(ReviewDataSource source, bool isReadOnly);
        void SetReviewSourceVisible(bool visible);
        void SetSelectedUserInfo(string userInfo);
        void SetSelectedUserVisible(bool visible);
        void SetSelectedPatientInfo(string patientInfo);
        void SetSelectedPatientVisible(bool visible);
        void SelectOverview();
        void ClearSelection();
        StatisticsFilterState FilterState { get; set; }
        void SetLoading(bool loading);
    }
}
