using System;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class StatisticsAllStatisticsMenu: BaseMenu
    {
        [SerializeField] private Toggle buttonLastAttempt;
        [SerializeField] private Toggle buttonCharts;
        [SerializeField] private Button buttonDetails1;
        [SerializeField] private Button buttonDetails2;

        void Start()
        {
            buttonLastAttempt.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowStatisticsLastAttemptMenu(); });
            buttonCharts.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowStatisticsChartsMenu(); });
            //buttonDetails1.onClick.AddListener(delegate { GUIPresenter.Instance.LoadGameSceneFromResult(); });
            //buttonDetails2.onClick.AddListener(delegate { GUIPresenter.Instance.LoadMainMenuScene(); });
        }
    }
}
