using System;
using System.Collections.Generic;
using System.Linq;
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

            setUpLabelsDepthContainer(depthGraphContainer);
            setUpLabelsWinLossContainer(winLossGraphContainer);
            setUpLabelsPointsContainer(pointsGraphContainer);
            
            
            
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
                    left = new StyleLength(new Length(40, LengthUnit.Percent)), // Setze Breite auf 30%,
                    top = new StyleLength(new Length(-85, LengthUnit.Percent)), // Setze Breite auf -85%,
                }
            };
            winLossGraphContainer.Add(pieChart);

            
            PieChartLLETZ pieChartLLETZ = new()
            {
                style = {
                    left = new StyleLength(new Length(40, LengthUnit.Percent)), // Setze Breite auf 30%,
                    top = new StyleLength(new Length(-85, LengthUnit.Percent)), // Setze Breite auf -85%,
                }
            };
            pointsGraphContainer.Add(pieChartLLETZ);
            
         }

        public void setUpLabelsDepthContainer(VisualElement container)
        {
            Label label1 = container.Q<Label>("label1Depth");
            if (DataManager.Instance.CurrentUser != null && DataManager.Instance.CurrentUser.Surgeries.Count() != 0)
            {
                label1.text = "Letzter Versuch";
            }
            else
            {
                label1.text = "Testwerte";
            }
            label1.style.color = new StyleColor(new Color(0f / 255f, 255f / 255f, 0f / 255f, 255f / 255f));
            label1.style.fontSize = 18;
            label1.style.left = new StyleLength(new Length(2, LengthUnit.Percent));
            label1.style.top = new StyleLength(new Length(73, LengthUnit.Percent));
            
            Label label2 = container.Q<Label>("label2Depth");
            label2.text = "Idealer Graph";
            label2.style.color = new StyleColor(new Color(255f / 255f, 0f / 255f, 0f / 255f, 255f / 255f));
            label2.style.fontSize = 18;
            label2.style.left = new StyleLength(new Length(2, LengthUnit.Percent));
            label2.style.top = new StyleLength(new Length(73, LengthUnit.Percent));
        }

        public void setUpLabelsWinLossContainer(VisualElement container)
        {
            Label label1 = container.Q<Label>("label1WinLoss");
            if (DataManager.Instance.CurrentUser != null)
            {
                //label1.text = "Wins";
                //Has to be adjusted as soon as we actually get to access the win/loss values
                label1.text = "Testwerte";
            }
            else
            {
                label1.text = "Testwerte";
            }
            label1.style.color = new StyleColor(new Color(182f / 255f, 235f / 255f, 122f / 255f, 255f / 255f));
            label1.style.left = new StyleLength(new Length(10, LengthUnit.Percent));
            label1.style.top = new StyleLength(new Length(30, LengthUnit.Percent));
            
            Label label2 = container.Q<Label>("label2WinLoss");
            if (DataManager.Instance.CurrentUser != null)
            {
                //label2.text = "Losses";
                //Has to be adjusted as soon as we actually get to access the win/loss values
                label2.text = "Testwerte";
            }
            else
            {
                label2.text = "Testwerte";
            }
            
            label2.style.color = new StyleColor(new Color(251f / 255f, 120f / 255f, 19f / 255f, 255f / 255f));
            label2.style.left = new StyleLength(new Length(10, LengthUnit.Percent));
            label2.style.top = new StyleLength(new Length(40, LengthUnit.Percent));
        }

        public void setUpLabelsPointsContainer(VisualElement container)
        {
            Label label1 = container.Q<Label>("label1Points");
            if (DataManager.Instance.CurrentUser != null && DataManager.Instance.CurrentUser.Surgeries.Count() != 0)
            {
                label1.text = "Weniger als 4 Punkte";
            }
            else
            {
                label1.text = "Testwerte";
            }
            label1.style.color = new StyleColor(new Color(182f / 255f, 235f / 255f, 122f / 255f, 255f / 255f));
            label1.style.left = new StyleLength(new Length(5, LengthUnit.Percent));
            label1.style.top = new StyleLength(new Length(25, LengthUnit.Percent));
            
            Label label2 = container.Q<Label>("label2Points");
            if (DataManager.Instance.CurrentUser != null && DataManager.Instance.CurrentUser.Surgeries.Count() != 0)
            {
                label2.text = "Zwischen 4 bis 6 Punkten";
            }
            else
            {
                label2.text = "Testwerte";
            }
            label2.style.color = new StyleColor(new Color(251f / 255f, 120f / 255f, 19f / 255f, 255f / 255f));
            label2.style.left = new StyleLength(new Length(5, LengthUnit.Percent));
            label2.style.top = new StyleLength(new Length(25, LengthUnit.Percent));
            
            Label label3 = container.Q<Label>("label3Points");
            if (DataManager.Instance.CurrentUser != null && DataManager.Instance.CurrentUser.Surgeries.Count() != 0)
            {
                label3.text = "Zwischen 6 bis 8 Punkten";
            }
            else
            {
                label3.text = "Testwerte";
            }
            label3.style.color = new StyleColor(new Color(100f / 255f, 120f / 255f, 255f / 255f, 255f / 255f));
            label3.style.left = new StyleLength(new Length(5, LengthUnit.Percent));
            label3.style.top = new StyleLength(new Length(25, LengthUnit.Percent));
            
            Label label4 = container.Q<Label>("label4Points");
            if (DataManager.Instance.CurrentUser != null && DataManager.Instance.CurrentUser.Surgeries.Count() != 0)
            {
                label4.text = "Über 8 Punkten";
            }
            else
            {
                label4.text = "Testwerte";
            }
            label4.style.color = new StyleColor(new Color(250f / 255f, 120f / 255f, 200f / 255f, 255f / 255f));
            label4.style.left = new StyleLength(new Length(5, LengthUnit.Percent));
            label4.style.top = new StyleLength(new Length(25, LengthUnit.Percent));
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
            dp.AddDataPoint(new Tuple<float, float>(3f, 4f));
            dp.AddDataPoint(new Tuple<float, float>(4f, 4f));
            dp.AddDataPoint(new Tuple<float, float>(5f, 5f));
            dp.AddDataPoint(new Tuple<float, float>(6f, 4f));
            dp.AddDataPoint(new Tuple<float, float>(7f, 4f));
            dp.AddDataPoint(new Tuple<float, float>(8f, 2f));
            dp.AddDataPoint(new Tuple<float, float>(9f, 1f));
            dp.AddDataPoint(new Tuple<float, float>(10f, 0f));
            
            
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
                    left = new StyleLength(new Length(25, LengthUnit.Percent)), // Setze Breite auf 50%,
                    top = new StyleLength(new Length(11, LengthUnit.Percent)), // Setze Breite auf 50%,
                    width = new StyleLength(new Length(65, LengthUnit.Percent)), // Setze Breite auf 50%
                    height = new StyleLength(new Length(65, LengthUnit.Percent)) // Setze Höhe auf 50%
                }
                
            };
            Debug.LogWarning(surgeries2.Count);
            
            
            
            if (surgeries2.Any())
            {
                Surgery s = surgeries2.Last();
                dp = new DataPoints<Tuple<float, float>>(s.FetchCuttingDataFromDB());
                Debug.LogWarning("Anzahl an Cutting Data in Surgery ist: " + dp.GetDataPointsAsReadOnly().Count());
            }
            else
            {
                Debug.LogWarning("The list 'surgeries2' is empty. No Surgery can be accessed.");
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
    dp.AddDataPoint(new Tuple<float, float>(6f, 3f));
    dp.AddDataPoint(new Tuple<float, float>(3f, 3f));
    dp.AddDataPoint(new Tuple<float, float>(3f, 3f));
    dp.AddDataPoint(new Tuple<float, float>(3f, 3f));
    dp.AddDataPoint(new Tuple<float, float>(3f, 3f));
    dp.AddDataPoint(new Tuple<float, float>(3f, 3f));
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
        dp = new DataPoints<Tuple<float, float>>(s.CuttingData);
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
