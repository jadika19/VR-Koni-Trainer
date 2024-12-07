using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views.StatisticsViews
{
    public class Graph : VisualElement
    {
        private static readonly string ussClassName = "graph";

        private List<Vector2> dataPoints = new List<Vector2>();
        // Adjusted min/max for your data
        public float XMin = 0;
        public float XMax = 50;
        public float YMin = 0;
        public float YMax = 20; 
        private string xAxisLabel = "Time";
        private string yAxisLabel = "Depth";
        
        
        public Graph()
        {
            
            AddToClassList(ussClassName);
            generateVisualContent += GenerateVisualContent;

            // Create Labels for Axes
            Label xLabel = new Label(xAxisLabel);
            Label yLabel = new Label(yAxisLabel);
            
            xLabel.style.left = new StyleLength(new Length(0, LengthUnit.Percent));
            xLabel.style.top = new StyleLength(new Length(115, LengthUnit.Percent));
            xLabel.style.fontSize = 18;
            
            yLabel.style.left = new StyleLength(new Length(-31, LengthUnit.Percent));
            yLabel.style.top = new StyleLength(new Length(80, LengthUnit.Percent));
            yLabel.style.fontSize = 18;
            
            

            // Set styles for labels
            //xLabel.AddToClassList("x-axis-label");
            //yLabel.AddToClassList("y-axis-label");
            // Add Labels to Graph
            Add(xLabel);
            Add(yLabel);
        }
        
        public void AddDataPoint(float x, float y)
        {
            dataPoints.Add(new Vector2(x, y));
            MarkDirtyRepaint();
        }

        private void GenerateVisualContent(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            Rect rect = contentRect;
            //float xSteps = rect.width / xMax;
            //float ySteps = rect.height / yMax;
            
            
            float parentWidth = resolvedStyle.width;
            float parentHeight = resolvedStyle.height;

            if (parentWidth <= 0 || parentHeight <= 0)
                return; // Avoid drawing when the element has no valid size

            // Set colors and line width
            painter.strokeColor = Color.red;
            painter.lineWidth = 2.0f;

            // Define parabola points as percentages
            float startX = parentWidth * 0.05f;  // 5% from the left
            float startY = parentHeight;
            float endX = parentWidth * 0.95f;   // 95% from the left
            float endY = parentHeight;

            // Adjust control point for a sharper curve
            float controlX = (startX + endX) / 2; // Middle of the x-range
            float controlY = parentHeight * 0; // 5% from the top (sharper curve)
            
            // Approximate the parabola using small line segments
            int segments = 50; // More segments = smoother curve
            painter.BeginPath();

            // Move to the start point
            painter.MoveTo(new Vector2(startX, startY));

            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;

                // Calculate the position on the quadratic Bezier curve
                float x = Mathf.Lerp(Mathf.Lerp(startX, controlX, t), Mathf.Lerp(controlX, endX, t), t);
                float y = Mathf.Lerp(Mathf.Lerp(startY, controlY, t), Mathf.Lerp(controlY, endY, t), t);

                // Draw line to the calculated point
                painter.LineTo(new Vector2(x, y));
            }
            
            // Stroke the path
            painter.Stroke();

            // Draw the Y-axis (vertical line on the left)
            painter.strokeColor = Color.white;
            painter.lineWidth = 2.0f;
            painter.BeginPath();
            
            painter.MoveTo(new Vector2(rect.xMin, rect.yMax)); // Bottom of the Y-axis
            painter.LineTo(new Vector2(rect.xMax, rect.yMax)); // Top of the Y-axis
            painter.LineTo(new Vector2(rect.xMax, rect.yMin));
            painter.LineTo(new Vector2(rect.xMin, rect.yMin));
            painter.LineTo(new Vector2(rect.xMin, rect.yMax));
            
            // Berechne die Schrittweite dynamisch
            float xStepSize = XMax / 10.0f; // 10 Markierungen

            // Erstelle X-Achsen-Markierungen
            for (int i = 0; i <= 10; i++) // 11 Schritte: 0 bis 10
            {
                float xValue = i * xStepSize; // Der tatsächliche Wert für die Markierung
                float normalizedX = xValue / XMax; // Normalisiere den Wert zwischen 0 und 1
                float xPosition = Mathf.Lerp(rect.xMin, rect.xMax, normalizedX); // Skaliere für die UI-Breite

                // Zeichne die Markierung
                painter.MoveTo(new Vector2(xPosition, rect.yMax));
                painter.LineTo(new Vector2(xPosition, rect.yMax + (rect.height * 0.05f))); // Kleine Linie unterhalb der Achse
                //painter.Stroke();

                // Zeichne die Beschriftung
                Vector2 labelPosition = new Vector2(xPosition -(rect.width * 0.03f), rect.yMax + (rect.height * 0.08f)); // Leicht unterhalb der Markierung
                context.DrawText(xValue.ToString("0.00"), labelPosition, 14f, Color.white, null); // Zeige die Werte mit zwei Dezimalstellen
            }

            
            // Berechne die Schrittweite dynamisch
            float yStepSize = YMax / 10.0f; // 10 Markierungen

            // Erstelle Y-Achsen-Markierungen
            for (int i = 0; i <= 10; i++) // 11 Schritte: 0 bis 10
            {
                float yValue = i * yStepSize; // Der tatsächliche Wert für die Markierung
                float normalizedY = yValue / YMax; // Normalisiere den Wert zwischen 0 und 1
                float yPosition = Mathf.Lerp(rect.yMax, rect.yMin, normalizedY); // Skaliere für die UI-Höhe

                // Zeichne die Markierung
                painter.MoveTo(new Vector2(rect.xMin, yPosition));
                painter.LineTo(new Vector2(rect.xMin - (rect.width * 0.05f), yPosition)); // Kleine Linie links von der Achse
                //painter.Stroke();

                // Zeichne die Beschriftung
                Vector2 labelPosition = new Vector2(rect.xMin - (rect.width * 0.16f), yPosition - (rect.height * 0.03f)); // Leicht links von der Markierung
                context.DrawText(yValue.ToString("0.000"), labelPosition, 14f, Color.white, null); // Zeige die Werte mit drei Dezimalstellen
            }
            
            painter.Stroke();
            
            // Set a default font size and color
            //float fontSize = 14f;          // Customize as needed
            //Color fontColor = Color.white;  // Customize as needed
/*
            for (float p = 0; p <= 1; p += 0.1f)
            {
                float xPosition = Mathf.Lerp(rect.xMin, rect.xMax, p);
                Vector2 position = new Vector2(xPosition, rect.yMax + (rect.height * 0.08f)); // Slightly below ticks
                context.DrawText((p * xMax).ToString("0.0"), position, 14f, Color.white, null);
            }

            for (float p = 0; p <= 1; p += 0.1f)
            {
                float yPosition = Mathf.Lerp(rect.yMax, rect.yMin, p);
                Vector2 position = new Vector2(rect.xMin - (rect.width * 0.10f), yPosition); // Slightly left of ticks
                context.DrawText((p * yMax).ToString("0.0"), position, 14f, Color.white, null);
            }
            
     */       

            // Draw the data points as a line graph
            if (dataPoints.Count > 1)
            {
                painter.strokeColor = Color.green;
                painter.lineWidth = 2.0f;
                painter.BeginPath();

                for (int i = 0; i < dataPoints.Count; i++)
                {
                    // Normalize the x and y coordinates for the graph
                    float normalizedX = rect.xMax + -Mathf.InverseLerp(XMin, XMax, dataPoints[i].x) * rect.width + rect.xMin;
                    float normalizedY = Mathf.InverseLerp(YMin, YMax, dataPoints[i].y) * rect.height + rect.yMin;

                    // Flip Y for UI coordinates (origin is at the bottom left)
                    Vector2 point = new Vector2(normalizedX, rect.yMin + (rect.height - normalizedY)); 

                    if (i == 0)
                        painter.MoveTo(point);
                    else
                        painter.LineTo(point);
                }
                painter.Stroke();
            }
        }

        [Obsolete("Obsolete")]
        public new class UxmlFactory : UxmlFactory<Graph, UxmlTraits> { }
    }
}
