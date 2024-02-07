using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VR_Koni
{
    public class StatisticsChartsMenu : BaseMenu
    {
        [SerializeField] private UILineRenderer lletzGraph;
        [SerializeField] private GraphAxis lletzGraphAxis;

        public void Start()
        {
            lletzGraphAxis.CreateGraphAxis(0f, 20f, 0f, 30f, "Attempts", "Lletz Score", false);
        }

        public void DrawGraph()
        {
            List<int> lletzScores = DataManager.Instance.GetLastLletz(10);

            lletzScores = lletzScores.TakeLast(16).ToList();
            lletzGraph.Points =  lletzScores.Select((x, i) => new Vector2(i*40, x*10)).ToArray();
            lletzGraph.gameObject.SetActive(true);
        }

        public void ShowGraphAxis()
        {
            lletzGraphAxis.gameObject.SetActive(true);
        }

        public void HideMenu()
        {
            base.HideMenu();
            lletzGraph.gameObject.SetActive(false);
            lletzGraphAxis.gameObject.SetActive(false);
        }
    }
}
