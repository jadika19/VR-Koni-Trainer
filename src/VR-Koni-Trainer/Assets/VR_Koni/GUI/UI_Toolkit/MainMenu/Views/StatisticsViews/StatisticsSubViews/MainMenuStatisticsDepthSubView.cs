using System.Collections.Generic;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.GUI.UI_Toolkit.Components.Charts;
using VR_Koni.GUI.UI_Toolkit.Helper;
using VR_Koni.UserData;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views.StatisticsViews.StatisticsSubViews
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
           
           foreach (Surgery surgery in surgeries)
           {
               List<Vector2> points1 = new();
               Color color = new Color(UnityEngine.Random.value, UnityEngine.Random.value, UnityEngine.Random.value);
               foreach (Tuple<float, float> tuple in surgery.GetDepthData())
               {
                   points1.Add(new Vector2(tuple.Item1, tuple.Item2));
               }

               if (points1.Count > 0)
               {
                   lineChart.AddData(points1, surgery.Timestamp.ToString("dd.MM.yy HH:mm"), color);
               }
           }
       }
       
       public void DisplaySelectedSurgery(Surgery surgery)
       {
           ResetViewSelections();
           
           List<Vector2> points1 = new();
           Color color = Color.blue;
           foreach (Tuple<float, float> tuple in surgery.GetDepthData())
           {
               points1.Add(new Vector2(tuple.Item1, tuple.Item2));
           }

           if (points1.Count > 0)
           {
               lineChart.AddData(points1, "", color);
           }
       }
    }
}
