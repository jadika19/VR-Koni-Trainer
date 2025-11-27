using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Components.Charts;
using VR_Koni.UI.Common.Scripts.Helper;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Common.SubViews.Common.Scripts;
using VR_Koni.UserData;
using LineChart = VR_Koni.UI.Common.Scripts.Components.Charts.LineChart;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Common.SubViews.Depth.Scripts
{
    public class MainMenuStatisticsDepthSubView : IUIView, IStatisticsLineChartSubView
    {
        public LocalizedString ViewName => new LocalizedString();

        public VisualElement RootElement { get; private set; }
        private LineChart lineChart;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            lineChart = RootElement.Q<LineChart>("DepthSubViewChart");
        }

        public void SubscribeToEvents()
        {
            
        }

        public void UnsubscribeFromEvents()
        {
            
        }

        public void ResetViewSelections()
        {
            //reset graph
            lineChart.ResetChart();
        }
        
       public void DisplaySelectedSurgeries(Surgery[] surgeries)
       { 
           ResetViewSelections();

           if (surgeries == null || surgeries.Length == 0)
           {
               lineChart.AddData(new List<Vector2>(), "", ChartColors.Magenta);
               return;
           }

           int index = 0;
           foreach (Surgery surgery in surgeries)
           {
               List<Vector2> points1 = new();
               Color color = ChartColors.GetColor(index);
               foreach (Tuple<float, float> tuple in surgery.GetDepthData())
               {
                   points1.Add(new Vector2(tuple.Item1, tuple.Item2));
               }

               if (points1.Count > 0)
                   lineChart.AddData(points1, surgery.Timestamp.ToString("dd.MM.yy HH:mm"), color);
               index++;
           }
       }
       
       public void DisplaySelectedSurgery(Surgery surgery)
       {
           ResetViewSelections();
           
           List<Vector2> points1 = new();
           Color color = ChartColors.Orange;
           foreach (Tuple<float, float> tuple in surgery.GetDepthData())
           {
               points1.Add(new Vector2(tuple.Item1, tuple.Item2));
           }

           if (points1.Count > 0)
               lineChart.AddData(points1, "", color);
       }
    }
}
