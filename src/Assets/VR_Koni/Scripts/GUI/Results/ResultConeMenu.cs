using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class ResultConeMenu : BaseMenu
    {
        [SerializeField] private Button buttonSwitchToChart;
        [SerializeField] private Button buttonSwitchToStats;
        [SerializeField] private Button buttonRepeatOperation;
        [SerializeField] private Button buttonBackToMenu;

        void Start()
        {
            buttonSwitchToChart.onClick.AddListener(delegate { GUIPresenter.Instance.ShowResultChartMenu(); });
            buttonSwitchToStats.onClick.AddListener(delegate { GUIPresenter.Instance.ShowResultStatisticsMenu(); });
            buttonRepeatOperation.onClick.AddListener(delegate { GUIPresenter.Instance.RestartGameScene(); });
            buttonBackToMenu.onClick.AddListener(delegate { GUIPresenter.Instance.LoadMainMenuScene(); });
        }
    }
}
