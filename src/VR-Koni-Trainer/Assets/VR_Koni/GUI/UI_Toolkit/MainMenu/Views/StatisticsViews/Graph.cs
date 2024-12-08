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
        public readonly float XMin = 0;
        public float XMax = 50;
        public readonly float YMin = 0;
        public float YMax = 20; 
        private const string X_AXIS_LABEL = "Time";
        private const string Y_AXIS_LABEL = "Depth";
        private const int FONT_SIZE = 18;
        
        public Graph()
        {
            
            AddToClassList(ussClassName);
            generateVisualContent += GenerateVisualContent;

            Label xLabel = new Label(X_AXIS_LABEL);
            Label yLabel = new Label(Y_AXIS_LABEL);
            
            xLabel.style.left = new StyleLength(new Length(0, LengthUnit.Percent));
            xLabel.style.top = new StyleLength(new Length(115, LengthUnit.Percent));
            xLabel.style.fontSize = FONT_SIZE;
            
            yLabel.style.left = new StyleLength(new Length(-31, LengthUnit.Percent));
            yLabel.style.top = new StyleLength(new Length(80, LengthUnit.Percent));
            yLabel.style.fontSize = FONT_SIZE;
            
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
            
            float parentWidth = resolvedStyle.width;
            float parentHeight = resolvedStyle.height;

            if (parentWidth <= 0 || parentHeight <= 0)
                return;
            
            painter.strokeColor = Color.green;
            painter.lineWidth = 2.0f;

            // Define parabola points as percentages
            float startX = parentWidth * 0.05f;
            float startY = parentHeight;
            float endX = parentWidth * 0.95f;
            float endY = parentHeight;

            // Adjust control point for a sharper curve
            float controlX = (startX + endX) / 2;
            float controlY = parentHeight * 0;
            
            const int SEGMENTS = 50;
            painter.BeginPath();
            
            painter.MoveTo(new Vector2(startX, startY));

            for (int i = 1; i <= SEGMENTS; i++)
            {
                float t = i / (float)SEGMENTS;

                // Calculate the position on the quadratic Bezier curve
                float x = Mathf.Lerp(Mathf.Lerp(startX, controlX, t), Mathf.Lerp(controlX, endX, t), t);
                float y = Mathf.Lerp(Mathf.Lerp(startY, controlY, t), Mathf.Lerp(controlY, endY, t), t);
                
                painter.LineTo(new Vector2(x, y));
            }
            
            painter.Stroke();
            
            painter.strokeColor = Color.white;
            painter.lineWidth = 2.0f;
            painter.BeginPath();
            
            painter.MoveTo(new Vector2(rect.xMin, rect.yMax));
            painter.LineTo(new Vector2(rect.xMax, rect.yMax));
            painter.LineTo(new Vector2(rect.xMax, rect.yMin));
            painter.LineTo(new Vector2(rect.xMin, rect.yMin));
            painter.LineTo(new Vector2(rect.xMin, rect.yMax));
            
            float xStepSize = XMax / 10.0f;

            
            for (int i = 0; i <= 10; i++)
            {
                float xValue = i * xStepSize;
                float normalizedX = xValue / XMax;
                float xPosition = Mathf.Lerp(rect.xMin, rect.xMax, normalizedX);

                
                painter.MoveTo(new Vector2(xPosition, rect.yMax));
                painter.LineTo(new Vector2(xPosition, rect.yMax + (rect.height * 0.05f)));
                

               
                Vector2 labelPosition = new Vector2(xPosition -(rect.width * 0.03f), rect.yMax + (rect.height * 0.08f));
                context.DrawText(xValue.ToString("0.00"), labelPosition, 14f, Color.white, null);
            }
            
            float yStepSize = YMax / 10.0f; 
            
            for (int i = 0; i <= 10; i++)
            {
                float yValue = i * yStepSize;
                float normalizedY = yValue / YMax;
                float yPosition = Mathf.Lerp(rect.yMax, rect.yMin, normalizedY);

               
                painter.MoveTo(new Vector2(rect.xMin, yPosition));
                painter.LineTo(new Vector2(rect.xMin - (rect.width * 0.05f), yPosition));
                

                
                Vector2 labelPosition = new Vector2(rect.xMin - (rect.width * 0.16f), yPosition - (rect.height * 0.03f));
                context.DrawText(yValue.ToString("0.000"), labelPosition, 14f, Color.white, null);
            }
            
            painter.Stroke();

            // Draw the data points as a line graph
            if (dataPoints.Count > 1)
            {
                painter.strokeColor = Color.red;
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
