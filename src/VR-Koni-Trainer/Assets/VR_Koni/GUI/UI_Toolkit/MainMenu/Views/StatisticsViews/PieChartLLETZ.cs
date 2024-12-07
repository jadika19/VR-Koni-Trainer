using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.UserData;

public class PieChartLLETZ : VisualElement
{
    
    float m_Radius = 100.0f;
    private List<int> scores = new List<int>{0,0,0,0};
    public float radius
    {
        get => m_Radius;
        set
        {
            m_Radius = value;
            MarkDirtyRepaint();
        }
    }
    
    public void GetLLETZScoreForAllSurgeries()
    {
        if (DataManager.Instance.CurrentUser != null)
        {
            List<Surgery> surgeriesTemp = DataManager.Instance.CurrentUser.Surgeries;
            
            foreach(Surgery s in surgeriesTemp)
            {
                switch (s.LLETZ)
                {
                    case >= 8:
                        scores[3] += 1;
                        break;
                    case >= 6:
                        scores[2] += + 1;
                        break;
                    case >= 4:
                        scores[1] += 1;
                        break;
                    default:
                        scores[0] += 1;
                        break;
                }
            }
        }
        else
        {
            scores = new List<int>
            {
                5,
                1,
                3,
                2
            };
        }
    }

    public float diameter => m_Radius * 2.0f;

    public PieChartLLETZ()
    {
        GetLLETZScoreForAllSurgeries();
        RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        generateVisualContent += DrawCanvas;
    }

    private void OnGeometryChanged(GeometryChangedEvent evt)
    {
        // Adjust radius based on parent size
        var parent = hierarchy.parent;
        if (parent != null)
        {
            float parentWidth = parent.resolvedStyle.width;
            float parentHeight = parent.resolvedStyle.height;

            // Set radius to 40% of the smaller dimension
            m_Radius = Mathf.Min(parentWidth, parentHeight) * 0.35f;
            MarkDirtyRepaint();
        }
    }

    void DrawCanvas(MeshGenerationContext ctx)
    {
        var painter = ctx.painter2D;
        
        // Normalize values to percentages
        float total = scores[0] + scores[1] + scores[2] + scores[3];
        var percentages = new float[]
        {
            scores[0] / total,
            scores[1] / total,
            scores[2] / total,
            scores[3] / total
        };

        // Define colors for each segment
        var colors = new Color32[]
        {
            new Color32(182, 235, 122, 255),
            new Color32(251, 120, 19, 255),
            new Color32(100, 120, 255, 255),
            new Color32(250, 120, 200, 255)
        };

        float startAngle = -90.0f;
        for (int i = 0; i < percentages.Length; i++)
        {
            float sweepAngle = percentages[i] * 360.0f;

            // Draw the segment
            painter.fillColor = colors[i];
            painter.BeginPath();
            painter.MoveTo(new Vector2(m_Radius, m_Radius)); // Center of the circle
            painter.Arc(new Vector2(m_Radius, m_Radius), m_Radius, startAngle, startAngle + sweepAngle);
            painter.Fill();

            // Update start angle for next segment
            startAngle += sweepAngle;
        }
    }
}
