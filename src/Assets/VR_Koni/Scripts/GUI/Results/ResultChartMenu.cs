using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class ResultChartMenu : BaseMenu
    {
        [SerializeField] private Button buttonSwitchToStats;
        [SerializeField] private Button buttonSwitchToCone;
        [SerializeField] private Button buttonRepeatOperation;
        [SerializeField] private Button buttonBackToMenu;

        void Start()
        {
            buttonSwitchToStats.onClick.AddListener(delegate { GUIPresenter.Instance.ShowResultStatisticsMenu(); });
            buttonSwitchToCone.onClick.AddListener(delegate { GUIPresenter.Instance.ShowResultConeMenu(); });
            buttonRepeatOperation.onClick.AddListener(delegate { GUIPresenter.Instance.RestartGameScene(); });
            buttonBackToMenu.onClick.AddListener(delegate { GUIPresenter.Instance.LoadMainMenuScene(); });
        }
    }
}
