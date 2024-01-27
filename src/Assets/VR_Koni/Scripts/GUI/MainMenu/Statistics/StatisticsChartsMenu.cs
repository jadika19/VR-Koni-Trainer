using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VR_Koni
{
    public class StatisticsChartsMenu : BaseMenu
    {
        [SerializeField] private LineRenderer lletzGraph;

        public void DrawGraph()
        {
            List<int> lletzScores = DataManager.Instance.GetLastLletz(10);
            lletzGraph.positionCount = lletzScores.Count;
            lletzGraph.SetPositions(
                lletzScores.Select(
                    (x, i) => new Vector3(i, x, 0f)
                ).ToArray()
            );
            lletzGraph.gameObject.SetActive(true);
        }

        public void HideMenu()
        {
            base.HideMenu();
            lletzGraph.gameObject.SetActive(false);
        }
    }
}
