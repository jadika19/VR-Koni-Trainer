using System;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class StatisticsChartsMenu: BaseMenu
    {
        [SerializeField] private Toggle buttonLastAttempt;
        [SerializeField] private Toggle buttonAllStatistics;
        

        void Start()
        {
            buttonLastAttempt.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowStatisticsLastAttemptMenu(); });
            buttonAllStatistics.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowStatisticsAllStatisticsMenu(); });
        }
    }
}
