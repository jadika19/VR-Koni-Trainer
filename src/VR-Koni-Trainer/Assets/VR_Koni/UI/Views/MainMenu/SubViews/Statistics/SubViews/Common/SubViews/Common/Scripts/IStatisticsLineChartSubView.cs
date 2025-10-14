using VR_Koni.UserData;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Common.SubViews.Common.Scripts
{
    public interface IStatisticsLineChartSubView
    {
        public void DisplaySelectedSurgery(Surgery surgery);
        public void DisplaySelectedSurgeries(Surgery[] surgeries);
    }
}
