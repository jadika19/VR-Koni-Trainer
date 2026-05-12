using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Components.Charts;

// demonstrate how to use the PieChart component in the scene playground/componenttest
// check/uncheck the component to be tested on the right hand side of the uidocument game object

namespace VR_Koni.Examples.UIToolkit
{
    [RequireComponent(typeof(UIDocument))]
    public class PieChartExample : MonoBehaviour
    {
        private PieChart pieChart;

        private void Start()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            pieChart = root.Q<PieChart>("ExamplePieChart");
            AddDataToPieChart("LEETZ Score (0-4)", 30, Color.red);
            AddDataToPieChart("LEETZ Score (4-6)", 50, Color.blue);
            AddDataToPieChart("LEETZ Score (6-8)", 15, Color.green);
            AddDataToPieChart("LEETZ Score (>8)", 5, Color.yellow);
        }

        private void AddDataToPieChart(string legend, float value, Color color)
        {
            pieChart.AddData(legend, value, color);
        }
    }
}
