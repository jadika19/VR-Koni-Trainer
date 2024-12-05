using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;

namespace MyUILibrary
{
    public class Graph : VisualElement
    {
        public static readonly string ussClassName = "graph";

        private List<Vector2> dataPoints = new List<Vector2>();
        // Adjusted min/max for your data
        public float xMin = 0, xMax = 12, yMin = 0, yMax = 20; 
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
            
            yLabel.style.left = new StyleLength(new Length(-30, LengthUnit.Percent));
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
            var painter = context.painter2D;
            var rect = contentRect;
            var xSteps = rect.width / xMax;
            var ySteps = rect.height / yMax;
            
            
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
            
            
            for(var j = 0; j < xMax + 1; j++)
            {
                painter.MoveTo(new Vector2(rect.xMin  + (xSteps * j), rect.yMax));
                painter.LineTo(new Vector2(rect.xMin  + (xSteps * j), rect.yMax + (float)(rect.yMax * 0.05)));
            }
            
            for(var k = 0; k < yMax + 1; k++)
            {
                painter.MoveTo(new Vector2(rect.xMin, rect.yMax  - (ySteps * k)));
                painter.LineTo(new Vector2(rect.xMin - (float)(rect.xMax * 0.05), rect.yMax  - (ySteps * k)));
            }
            
            painter.Stroke();
            
            // Set a default font size and color
            float fontSize = 14f;          // Customize as needed
            Color fontColor = Color.white;  // Customize as needed

            for (var p = 0; p <= xMax; p++)
            {
                Vector2 position = new Vector2(rect.xMin + p * xSteps - (float)(rect.xMax * 0.01), rect.yMax + (float)(rect.yMax * 0.08));
                context.DrawText(p.ToString(), position, fontSize, fontColor, null);
            }

            for (var p = 0; p <= yMax; p++)
            {
                Vector2 position = new Vector2(rect.xMin - (float)(rect.xMax * 0.10), rect.yMax - p * ySteps - (float)(rect.yMax * 0.02));
                context.DrawText(p.ToString(), position, fontSize, fontColor, null);
            }
            
            

            // Draw the data points as a line graph
            if (dataPoints.Count > 1)
            {
                painter.strokeColor = Color.green;
                painter.lineWidth = 2.0f;
                painter.BeginPath();

                for (int i = 0; i < dataPoints.Count; i++)
                {
                    // Normalize the x and y coordinates for the graph
                    float normalizedX = rect.xMax + -Mathf.InverseLerp(xMin, xMax, dataPoints[i].x) * rect.width + rect.xMin;
                    float normalizedY = Mathf.InverseLerp(yMin, yMax, dataPoints[i].y) * rect.height + rect.yMin;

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

        public new class UxmlFactory : UxmlFactory<Graph, UxmlTraits> { }
    }
}
