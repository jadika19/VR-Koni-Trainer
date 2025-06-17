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
    public class MainMenuStatisticsDeviationSubView : IUIView, IStatisticsLineChartSubView
    {
        public LocalizedString ViewName => new LocalizedString();

        public VisualElement RootElement { get; private set; }
        
        private LineChart lineChart;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            lineChart = rootElement.Q<LineChart>("DeviationSubViewChart");
        }

        public void SubscribeToEvents()
        {
            
        }

        public void UnsubscribeFromEvents()
        {
            
        }

        public void ResetViewSelections()
        {
            lineChart.ResetChart();
        }
        
        public void DisplaySelectedSurgeries(Surgery[] surgeries)
        { 
            ResetViewSelections();
            List<Vector2> points1 = new();
            for (int x = 0; x <= 4; x++)
            {
                points1.Add(new Vector2(x, x));
            }
            
            lineChart.AddData(points1, "y=x", Color.red);
            List<Vector2> points2 = new();
            for (int x = 0; x <= 10; x++)
            {
                points2.Add(new Vector2(x, x + 1));
            }
            
            lineChart.AddData(points2, "y=(x-2)*(x+3)", Color.red);
        }
       
       public void DisplaySelectedSurgery(Surgery surgery)
       {
           ResetViewSelections();
           List<Vector2> points1 = new();
           for (int x = 0; x <= 4; x++)
           {
               points1.Add(new Vector2(x, x));
           }
       
           lineChart.AddData(points1, "y=x", Color.blue);
           List<Vector2> points2 = new();
           for (int x = 0; x <= 10; x++)
           {
               points2.Add(new Vector2(x, x + 1));
           }
       
           lineChart.AddData(points2, "y=(x-2)*(x+3)", Color.blue);
       }
    }
}
