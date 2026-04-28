using VR_Koni.Domain;

namespace VR_Koni.Core.UI
{
    public interface IStatisticsLineChartSubView
    {
        public void DisplaySelectedSurgery(Surgery surgery);
        public void DisplaySelectedSurgeries(Surgery[] surgeries);
    }
}
