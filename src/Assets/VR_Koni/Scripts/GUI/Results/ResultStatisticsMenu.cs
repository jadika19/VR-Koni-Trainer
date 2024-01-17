using System;
using System.Linq;
using DocumentFormat.OpenXml.Drawing.Charts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UserData;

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
            buttonRepeatOperation.onClick.AddListener(delegate { GUIPresenter.Instance.RestartGameScene(); });
            buttonBackToMenu.onClick.AddListener(delegate { GUIPresenter.Instance.LoadMainMenuScene(); });
        }

        // public void ShowValues(int lletzscore, float maxDepth, GameState gameState, float timeContact, float volume, float timeOperation)
        public void ShowValues(Surgery s)
        {
            labelLletzScore.text = s.LLETZ.ToString();
            labelMaxDepth.text = s.MaxDepth.ToString("F3") + " mm";
            // labelOperationResult.text = gameState.ToString();
            labelOperationResult.text = "win";
            labelContactDuration.text = s.ContactTime.ToString("F3") + " s";
            labelVolume.text = s.Volume.ToString("F3") + " mm³";
            labelDurationSlingTurnedOn.text = s.OperationTime.ToString("F3") + " s";
            labelDateOfOperation.text = s.Date.ToString();
        }
    }
}
