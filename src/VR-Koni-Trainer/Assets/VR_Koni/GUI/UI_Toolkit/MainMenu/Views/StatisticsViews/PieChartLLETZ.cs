using UnityEngine;
using UnityEngine.UIElements;

public class PieChartLLETZ : VisualElement
{
    float m_Radius = 100.0f;
    private static int one = 2;
    private static int two = 3;
    private static int three = 6;
    private static int four = 2;

    public float radius
    {
        get => m_Radius;
        set
        {
            m_Radius = value;
            MarkDirtyRepaint();
        }
    }

    public float diameter => m_Radius * 2.0f;

    public PieChartLLETZ()
    {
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
            m_Radius = Mathf.Min(parentWidth, parentHeight) * 0.4f;
            MarkDirtyRepaint();
        }
    }

    void DrawCanvas(MeshGenerationContext ctx)
    {
        var painter = ctx.painter2D;

        // Normalize values to percentages
        float total = one + two + three + four;
        var percentages = new float[]
        {
            one / total,
            two / total,
            three / total,
            four / total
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
