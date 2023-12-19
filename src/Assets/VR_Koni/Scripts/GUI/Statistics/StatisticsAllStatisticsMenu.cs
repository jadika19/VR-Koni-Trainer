using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UserData;

namespace VR_Koni
{
    public class StatisticsAllStatisticsMenu : BaseMenu
    {
        [SerializeField] private Toggle buttonLastAttempt;
        [SerializeField] private Toggle buttonCharts;
        [SerializeField] private Button buttonDetails1;
        [SerializeField] private Button buttonDetails2;

        [SerializeField] private Transform contentParent;
        [SerializeField] private GameObject statisticsPrefab;

        void Start()
        {
            buttonLastAttempt.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowStatisticsLastAttemptMenu(); });
            buttonCharts.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowStatisticsChartsMenu(); });
            //buttonDetails1.onClick.AddListener(delegate { GUIPresenter.Instance.LoadGameSceneFromResult(); });
            //buttonDetails2.onClick.AddListener(delegate { GUIPresenter.Instance.LoadMainMenuScene(); });
        }

        public void loadSurgeries()
        {
            foreach (Transform child in contentParent)
                child.GetComponent<StatisticsItem>().DestroyItem();

            foreach (Surgery s in DataManager.Instance.CurrentUser.Surgeries.OrderByDescending(s => s.Date).ToList())
            {
                GameObject statitem = Instantiate(statisticsPrefab);
                StatisticsItem stuff = statitem.GetComponent<StatisticsItem>();
                stuff.SetValues(s);

                // Debug.Log("Surgery added!!!");

                statitem.transform.SetParent(contentParent);

                statitem.transform.localScale = Vector3.one;
                statitem.transform.position = Vector3.zero;
            }
        }
    }
}
