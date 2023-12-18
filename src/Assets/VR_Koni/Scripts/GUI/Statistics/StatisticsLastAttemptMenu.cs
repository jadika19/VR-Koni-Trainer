using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UserData;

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

        public void SetSurgery(Surgery s)
        {
            labelDateOfOperation.text = s.Date.ToString();
            labelLletzScore.text = s.LLETZ.ToString() + " turbo lletz";
            labelMaxDepth.text = s.MaxDepth.ToString("F3") + " mm";
            labelOperationResult.text = "R2D2"; //TODO: implement correctly
            labelContactDuration.text = s.ContactTime.ToString("F3") + " s";
            labelVolume.text = s.Volume.ToString("F3") + " mm³";
            labelDurationSlingTurnedOn.text = s.OperationTime.ToString("F3") + " s"; //TODO: not correct time
        }

        public void SetNoSurgery()
        {
            //TODO: how should no Surgery be displayed?
            Debug.Log("no Surgery found");
            labelDateOfOperation.text = "--.--.----";
            labelLletzScore.text = "- turbo lletz";
            labelMaxDepth.text = "- mm";
            labelOperationResult.text = "--"; //TODO: implement correctly
            labelContactDuration.text = "--:-- s";
            labelVolume.text = "-- mm³";
            labelDurationSlingTurnedOn.text = "--:-- s";
        }
    }
}
