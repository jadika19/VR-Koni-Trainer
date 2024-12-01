using UnityEngine;
using UnityEngine.UIElements;

public class PieChart : VisualElement
{
    float m_Radius = 100.0f;
    private static int wins = 10;
    private static int failures = 17;
    
    float amountSuccesses = 100/((float)wins+(float)failures)*(float)wins;

    public float radius
    {
        get => m_Radius;
        set
        {
            m_Radius = value;
        }
    }

    public float diameter => m_Radius * 2.0f;

    public float value {
        get { return amountSuccesses; }
        set { amountSuccesses = value; MarkDirtyRepaint(); }
    }

    public PieChart()
    {
        RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        generateVisualContent += DrawCanvas;
    }
    
    private void OnGeometryChanged(GeometryChangedEvent evt)
    {
        // Calculate m_Radius as a percentage of the smaller dimension of the root element
        var parent = hierarchy.parent;
        if (parent != null)
        {
            float parentWidth = parent.resolvedStyle.width;
            float parentHeight = parent.resolvedStyle.height;

            // Set radius to 50% of the smaller dimension
            m_Radius = Mathf.Min(parentWidth, parentHeight) * 0.6f * 0.6f; // Adjust the multiplier as needed
            MarkDirtyRepaint(); // Trigger a redraw
        }
    }

    void DrawCanvas(MeshGenerationContext ctx)
    {
        var painter = ctx.painter2D;
        painter.strokeColor = Color.white;
        painter.fillColor = Color.white;

        var percentage = amountSuccesses;

        var percentages = new float[] {
            percentage, 100 - percentage
        };
        var colors = new Color32[] {
            new Color32(182,235,122,255),
            new Color32(251,120,19,255)
        };
        float angle = -90.0f;
        float anglePct = -90.0f;
        int k = 0;
        foreach (var pct in percentages)
        {
            anglePct += 360.0f * (pct / 100);

            painter.fillColor = colors[k++];
            painter.BeginPath();
            painter.MoveTo(new Vector2(m_Radius, m_Radius));
            painter.Arc(new Vector2(m_Radius, m_Radius), m_Radius, angle, anglePct);
            painter.Fill();

            angle = anglePct;
        }
    }
}
