using VR_Koni.UserData;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views.StatisticsViews.StatisticsSubViews
{
    public interface IStatisticsLineChartSubView
    {
        public void DisplaySelectedSurgery(Surgery surgery);
        public void DisplaySelectedSurgeries(Surgery[] surgeries);
    }
}
