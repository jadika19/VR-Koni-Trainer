using VR_Koni.Domain;

namespace VR_Koni.Core.UI
{
    public interface IStatisticsLineChartSubView
    {
        void DisplaySelectedSurgery(Surgery surgery);
        void DisplaySelectedSurgeries(Surgery[] surgeries);
    }
}
