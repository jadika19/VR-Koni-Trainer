using System.Collections.Generic;
using VR_Koni.Domain;

namespace VR_Koni.Core.UI
{
    public interface IStatisticsView
    {
        void LoadData(List<Surgery> surgeries);
        void SetReviewSourceInfo(string displayName, bool isReadOnly);
    }
}
