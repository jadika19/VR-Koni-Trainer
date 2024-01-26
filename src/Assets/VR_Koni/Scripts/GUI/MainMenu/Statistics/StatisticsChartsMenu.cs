using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using UnityEngine;
using UserData;

namespace VR_Koni
{
    public class StatisticsChartsMenu : BaseMenu
    {
        [SerializeField] private LineRenderer lletzGraph;

        public void DrawGraph()
        {
            List<int> lletzScores = DataManager.Instance.GetLastLletz(10);
            lletzScores.Reverse();
            lletzGraph.positionCount = lletzScores.Count;
            lletzGraph.SetPositions(
                lletzScores.Select(
                    (x, i) => new Vector3(i, x, 0f)
                ).ToArray()
            );
        }
    }
}
