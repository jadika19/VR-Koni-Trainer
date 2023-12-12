using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class ResultStatisticsMenu : BaseMenu
    {
        [SerializeField] private Button buttonSwitchToCone;
        [SerializeField] private Button buttonSwitchToChart;
        [SerializeField] private Button buttonRepeatOperation;
        [SerializeField] private Button buttonBackToMenu;

        [SerializeField] private TextMeshProUGUI labelLletzScore;
        [SerializeField] private TextMeshProUGUI labelMaxDepth;
        [SerializeField] private TextMeshProUGUI labelOperationResult;
        [SerializeField] private TextMeshProUGUI labelContactDuration;
        [SerializeField] private TextMeshProUGUI labelVolume;
        [SerializeField] private TextMeshProUGUI labelDurationSlingTurnedOn;
        [SerializeField] private TextMeshProUGUI labelDateOfOperation;


        void Start()
        {
            buttonSwitchToCone.onClick.AddListener(delegate { GUIPresenter.Instance.ShowResultConeMenu(); });
            buttonSwitchToChart.onClick.AddListener(delegate { GUIPresenter.Instance.ShowResultChartMenu(); });
            buttonRepeatOperation.onClick.AddListener(delegate { GUIPresenter.Instance.LoadGameScene(); });
            buttonBackToMenu.onClick.AddListener(delegate { GUIPresenter.Instance.ShowHomeMenu(); });
        }

        public void ShowValues(int lletzscore, float maxDepth, GameState gameState, float timeContact, float volume, float timeOperation)
        {
            labelLletzScore.text = lletzscore.ToString();
            labelMaxDepth.text = maxDepth.ToString()+"mm";
            labelOperationResult.text = gameState.ToString();
            labelContactDuration.text = timeContact.ToString()+"s";
            labelVolume.text = volume.ToString()+"mm³";
            labelDurationSlingTurnedOn.text = timeOperation.ToString()+"s";
            labelDateOfOperation.text = DateTime.Now.ToLongDateString();
        }
    }
}
