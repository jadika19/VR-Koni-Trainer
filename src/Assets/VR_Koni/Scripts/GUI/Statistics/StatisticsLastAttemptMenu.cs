using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace VR_Koni
{
    public class StatisticsLastAttemptMenu: BaseMenu
    {
        [SerializeField] private Toggle buttonAllStatistics;
        [SerializeField] private Toggle buttonCharts;
        [SerializeField] private Button buttonEnlargeExcisedCone;
        [SerializeField] private Button buttonEnlargeDepthChart;
        
        [SerializeField] private TextMeshProUGUI labelLletzScore;
        [SerializeField] private TextMeshProUGUI labelMaxDepth;
        [SerializeField] private TextMeshProUGUI labelOperationResult;
        [SerializeField] private TextMeshProUGUI labelContactDuration;
        [SerializeField] private TextMeshProUGUI labelVolume;
        [SerializeField] private TextMeshProUGUI labelDurationSlingTurnedOn;
        [SerializeField] private TextMeshProUGUI labelDateOfOperation;

        void Start()
        {
            buttonAllStatistics.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowStatisticsAllStatisticsMenu(); });
            buttonCharts.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowStatisticsChartsMenu(); });
            //buttonEnlargeExcisedCone.onClick.AddListener(delegate { GUIPresenter.Instance.LoadGameSceneFromResult(); });
            //buttonEnlargeDepthChart.onClick.AddListener(delegate { GUIPresenter.Instance.LoadMainMenuScene(); });
        }
    }
}
