using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class StatisticsMenu : BaseMenu
    {
        [SerializeField] private StatisticsAllStatisticsMenu allStatisticsMenu;
        [SerializeField] private StatisticsChartsMenu chartsMenu;
        [SerializeField] private StatisticsLastAttemptMenu lastAttemptMenu;

        [SerializeField] private Toggle toggleAllStatistics;
        [SerializeField] private Toggle toggleCharts;
        [SerializeField] private Toggle toggleLastAttempt;

        private void Start()
        {
            toggleAllStatistics.onValueChanged.AddListener(_ => ShowAllStatisticsMenu());
            toggleCharts.onValueChanged.AddListener(_ => ShowChartsMenu());
            toggleLastAttempt.onValueChanged.AddListener(_ => ShowLastAttempt());
        }

        private void HideAllSubMenus()
        {
            ShowMenu();
            allStatisticsMenu.HideMenu();
            chartsMenu.HideMenu();
            lastAttemptMenu.HideMenu();
        }

        public void ShowAllStatisticsMenu()
        {
            HideAllSubMenus();
            allStatisticsMenu.LoadSurgeries();
            allStatisticsMenu.ShowMenu();
        }

        public void ShowChartsMenu()
        {
            HideAllSubMenus();
            chartsMenu.ShowMenu();
        }

        public void ShowLastAttempt()
        {
            HideAllSubMenus();

            if (DataManager.Instance &&
                DataManager.Instance.CurrentUser?.Surgeries?.Any() != null &&
                DataManager.Instance.CurrentUser.Surgeries.Any())
            {
                //TODO: order by date to last
                lastAttemptMenu.SetSurgery(DataManager.Instance.CurrentUser.Surgeries.Last());
            }
            else
                lastAttemptMenu.SetNoSurgery();

            lastAttemptMenu.ShowMenu();
        }
    }
}
