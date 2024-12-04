using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.Graph;
using VR_Koni.UserData;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views.StatisticsViews
{
    public class MainMenuStatisticsGraphsSubView : IMainMenuView
    {
        public string ViewName => string.Empty;
        private VisualElement scrollViewElement;
        
        public VisualElement RootElement { get; private set; }
        
        
        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            scrollViewElement = rootElement.Query<ScrollView>("graphScrollView");
            //TODO: add graph
            
            VisualElement depthGraphContainer = scrollViewElement.Q<VisualElement>("depthGraphContainer");
            VisualElement velocityGraphContainer = scrollViewElement.Q<VisualElement>("velocityGraphContainer");
            VisualElement winLossGraphContainer = scrollViewElement.Q<VisualElement>("WinLossPieChartContainer");
            VisualElement pointsGraphContainer = scrollViewElement.Q<VisualElement>("PointsPieChartContainer");
            
            Label label1 = winLossGraphContainer.Q<Label>("label1WinLoss");
            Label label2 = winLossGraphContainer.Q<Label>("label2WinLoss");
            label1.text = "Wins";
            label1.style.color = new StyleColor(new Color(182f / 255f, 235f / 255f, 122f / 255f, 255f / 255f));
            label1.style.left = new StyleLength(new Length(10, LengthUnit.Percent));
            label1.style.top = new StyleLength(new Length(30, LengthUnit.Percent));
            
            label2.text = "Losses";
            label2.style.color = new StyleColor(new Color(251f / 255f, 120f / 255f, 19f / 255f, 255f / 255f));
            label2.style.left = new StyleLength(new Length(10, LengthUnit.Percent));
            label2.style.top = new StyleLength(new Length(40, LengthUnit.Percent));
            
            MyUILibrary.Graph depthGraph = SetupDepthChart();
            // Add the graph to the root visual element
            depthGraphContainer.Add(depthGraph);
            
            /*
            MyUILibrary.Graph velocityGraph = SetupVelocityChart();
            // Add the graph to the root visual element
            velocityGraphContainer.Add(velocityGraph);
            */
            
            PieChart pieChart = new()
            {
                style = {
                    left = new StyleLength(new Length(30, LengthUnit.Percent)), // Setze Breite auf 30%,
                    top = new StyleLength(new Length(-85, LengthUnit.Percent)), // Setze Breite auf -85%,
                }
            };
            winLossGraphContainer.Add(pieChart);

            
            PieChartLLETZ pieChartLLETZ = new()
            {
                style = {
                    left = new StyleLength(new Length(30, LengthUnit.Percent)), // Setze Breite auf 30%,
                    top = new StyleLength(new Length(-85, LengthUnit.Percent)), // Setze Breite auf -85%,
                }
            };
            pointsGraphContainer.Add(pieChartLLETZ);
            
         }
        
        private MyUILibrary.Graph SetupDepthChart()
        {
        
            MyUILibrary.Graph depthGraph;
            DataPoints<Tuple<float, float>> dp = new();
            //Ggf. die Werte von s.CuttingData auslesen und dann einen Trennwert mit dp.AddDataPoint(new Tuple<float,float>>(9999f,9999f)); erstellen
            //Dann in Graph.cs Klasse gucken ob der Schwellwert erreicht wurde und dann die Farbe wechseln und neue Linie zeichnen
            dp.AddDataPoint(new Tuple<float, float>(0f, 0f));
            dp.AddDataPoint(new Tuple<float, float>(1f, 1f));
            dp.AddDataPoint(new Tuple<float, float>(2f, 2f));
            dp.AddDataPoint(new Tuple<float, float>(3f, 3f));
            
            
            List<Surgery> surgeries2 = new();
            //Very important to check whether the CurrentUser is null.
            //If we simply access the Surgeries of a User that is null, the program will get a NullPointerException
            //Since this method will be called a second time after logging in, there aren't any problems with accessing the Surgeries a second time.
            if (DataManager.Instance.CurrentUser != null)
            {
               surgeries2 = DataManager.Instance.CurrentUser.Surgeries;
            }
            if(surgeries2.Count == 0)
            {
                Debug.LogWarning("Surgeries could not be loaded and therefore are currently empty (not null but empty)");
            }
        
            depthGraph = new MyUILibrary.Graph()
            {
                
                style = {
                    position = Position.Absolute,
                    left = new StyleLength(new Length(15, LengthUnit.Percent)), // Setze Breite auf 50%,
                    top = new StyleLength(new Length(10, LengthUnit.Percent)), // Setze Breite auf 50%,
                    width = new StyleLength(new Length(70, LengthUnit.Percent)), // Setze Breite auf 50%
                    height = new StyleLength(new Length(70, LengthUnit.Percent)) // Setze Höhe auf 50%
                }
                
            };
            Debug.LogWarning(surgeries2.Count);
            foreach (var s in surgeries2)
            {
                //dp = new DataPoints<Tuple<float, float>>(s.CuttingData);
                Debug.LogWarning(s.CuttingData.Count);
        
            }
        
            IReadOnlyCollection<Tuple<float, float>> readOnlyDataPoints = null;
            if (dp.GetDataPointsAsReadOnly().Count >= 1)
            {
                readOnlyDataPoints = dp.GetDataPointsAsReadOnly();
            }
            else
            {
                Debug.LogWarning("DataPoints could not be parsed into readOnly version");
            }
            foreach (Tuple<float, float> point in readOnlyDataPoints)
                    {
                        depthGraph.AddDataPoint(point.Item1, point.Item2);
                        Debug.LogWarning(point.Item1 + " " + point.Item2 + "\n");
                    }
        
                    depthGraph.xMax = dp.GetMinMaxX().Item2;
                    depthGraph.yMax = dp.GetMinMaxY().Item2;
        
            return depthGraph;
        }
        
        private MyUILibrary.Graph SetupVelocityChart()
{

    MyUILibrary.Graph velocityGraph;
    DataPoints<Tuple<float, float>> dp = new();
    dp.AddDataPoint(new Tuple<float, float>(0f, 3f));
    dp.AddDataPoint(new Tuple<float, float>(1f, 3f));
    dp.AddDataPoint(new Tuple<float, float>(2f, 3f));
    dp.AddDataPoint(new Tuple<float, float>(3f, 3f));
    
    
    List<Surgery> surgeries2 = new();
    //Very important to check whether the CurrentUser is null.
    //If we simply access the Surgeries of a User that is null, the program will get a NullPointerException
    //Since this method will be called a second time after logging in, there aren't any problems with accessing the Surgeries a second time.
    if (DataManager.Instance.CurrentUser != null)
    {
       surgeries2 = DataManager.Instance.CurrentUser.Surgeries;
    }
    if(surgeries2.Count == 0)
    {
        Debug.LogWarning("Surgeries could not be loaded and therefore are currently empty (not null but empty)");
    }

    velocityGraph = new MyUILibrary.Graph()
    {
        
        style = {
            position = Position.Absolute,
            left = new StyleLength(new Length(15, LengthUnit.Percent)), // Setze Breite auf 50%,
            top = new StyleLength(new Length(10, LengthUnit.Percent)), // Setze Breite auf 50%,
            width = new StyleLength(new Length(70, LengthUnit.Percent)), // Setze Breite auf 50%
            height = new StyleLength(new Length(70, LengthUnit.Percent)) // Setze Höhe auf 50%
        }
        
    };
    Debug.LogWarning(surgeries2.Count);
    foreach (var s in surgeries2)
    {
        //dp = new DataPoints<Tuple<float, float>>(s.CuttingData);
        Debug.LogWarning(s.CuttingData.Count);

    }

    IReadOnlyCollection<Tuple<float, float>> readOnlyDataPoints = null;
    if (dp.GetDataPointsAsReadOnly().Count >= 1)
    {
        readOnlyDataPoints = dp.GetDataPointsAsReadOnly();
    }
    else
    {
        Debug.LogWarning("DataPoints could not be parsed into readOnly version");
    }
    foreach (Tuple<float, float> point in readOnlyDataPoints)
            {
                velocityGraph.AddDataPoint(point.Item1, point.Item2);
                Debug.LogWarning(point.Item1 + " " + point.Item2 + "\n");
            }

            velocityGraph.xMax = dp.GetMinMaxX().Item2;
            velocityGraph.yMax = dp.GetMinMaxY().Item2;

    return velocityGraph;
}

        public void SubscribeToEvents() {}
        public void UnsubscribeFromEvents() {}
        public void ResetViewSelections() {}
    }
}
