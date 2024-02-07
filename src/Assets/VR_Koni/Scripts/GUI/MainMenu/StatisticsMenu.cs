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

        [SerializeField] private Button toggleAllStatistics;
        [SerializeField] private Button toggleCharts;
        [SerializeField] private Button toggleLastAttempt;

        private void Start()
        {
            toggleAllStatistics.onClick.AddListener(ShowAllStatisticsMenu);
            toggleCharts.onClick.AddListener(ShowChartsMenu);
            toggleLastAttempt.onClick.AddListener(ShowLastAttempt);
        }

        public void HideAllSubMenus()
        {
            ShowMenu();
            allStatisticsMenu.HideMenu();
            chartsMenu.HideMenu();
            lastAttemptMenu.HideMenu();
        }

        public void ShowAllStatisticsMenu()
        {
            HideAllSubMenus();
            allStatisticsMenu.ShowMenu();
            allStatisticsMenu.LoadSurgeries();
        }

        public void ShowChartsMenu()
        {
            HideAllSubMenus();
            chartsMenu.ShowMenu();
            chartsMenu.DrawGraph();
            chartsMenu.ShowGraphAxis();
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
