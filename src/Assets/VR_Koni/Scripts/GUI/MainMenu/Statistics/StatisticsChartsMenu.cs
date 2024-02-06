using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VR_Koni
{
    public class StatisticsChartsMenu : BaseMenu
    {
        [SerializeField] private UILineRenderer lletzGraph;

        public void DrawGraph()
        {
            List<int> lletzScores = DataManager.Instance.GetLastLletz(10);

            lletzScores = lletzScores.TakeLast(16).ToList();
            lletzGraph.Points =  lletzScores.Select((x, i) => new Vector2(i*40, x*10)).ToArray();
            lletzGraph.gameObject.SetActive(true);
        }

        public void HideMenu()
        {
            base.HideMenu();
            lletzGraph.gameObject.SetActive(false);
        }
    }
}
