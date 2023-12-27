using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UserData;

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
            toggleAllStatistics.onValueChanged.AddListener(delegate { ShowAllStatisticsMenu(); });
            toggleCharts.onValueChanged.AddListener(delegate { ShowChartsMenu(); });
            toggleLastAttempt.onValueChanged.AddListener(delegate { ShowLastAttempt(); });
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

            //TODO: order by date to last
            List<Surgery> s = DataManager.Instance.CurrentUser.Surgeries;
            if (s.Any())
                lastAttemptMenu.SetSurgery(s.Last());
            else
                lastAttemptMenu.SetNoSurgery();

            lastAttemptMenu.ShowMenu();
        }
    }
}
