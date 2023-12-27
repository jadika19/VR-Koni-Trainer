using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class ResultConeMenu : BaseMenu
    {
        [SerializeField] private Button buttonSwitchToChart;
        [SerializeField] private Button buttonSwitchToStats;

        private void Start()
        {
            buttonSwitchToChart.onClick.AddListener(delegate { GUIManager.Results.ShowChartMenu(); });
            buttonSwitchToStats.onClick.AddListener(delegate { GUIManager.Results.ShowStatisticsMenu(); });
        }
    }
}
