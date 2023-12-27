using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class ResultChartMenu : BaseMenu
    {
        [SerializeField] private Button buttonSwitchToStats;
        [SerializeField] private Button buttonSwitchToCone;

        private void Start()
        {
            buttonSwitchToStats.onClick.AddListener(delegate { GUIManager.Results.ShowStatisticsMenu(); });
            buttonSwitchToCone.onClick.AddListener(delegate { GUIManager.Results.ShowConeMenu(); });
        }
    }
}
