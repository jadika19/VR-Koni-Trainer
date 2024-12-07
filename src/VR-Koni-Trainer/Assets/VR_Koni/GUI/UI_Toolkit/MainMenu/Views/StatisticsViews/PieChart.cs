using UnityEngine;
using UnityEngine.UIElements;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views.StatisticsViews
{
    public class PieChart : VisualElement
    {
        private float mRadius = 100.0f;
        private static int wins = 10;
        private static int failures = 17;

        private float amountSuccesses = 100/(wins+(float)failures)*wins;

        public float Radius
        {
            get => mRadius;
            set => mRadius = value;
        }

        public float Diameter => mRadius * 2.0f;

        public float Value {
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
            VisualElement hierarchyParent = hierarchy.parent;
            if (hierarchyParent != null)
            {
                float parentWidth = hierarchyParent.resolvedStyle.width;
                float parentHeight = hierarchyParent.resolvedStyle.height;
                
                mRadius = Mathf.Min(parentWidth, parentHeight) * 0.6f * 0.6f;
                MarkDirtyRepaint(); // Trigger a redraw
            }
        }

        private void DrawCanvas(MeshGenerationContext ctx)
        {
            Painter2D painter = ctx.painter2D;
            painter.strokeColor = Color.white;
            painter.fillColor = Color.white;

            float percentage = amountSuccesses;

            float[] percentages = new float[] {
                percentage, 100 - percentage
            };
            Color32[] colors = new Color32[] {
                new Color32(182,235,122,255),
                new Color32(251,120,19,255)
            };
            float angle = -90.0f;
            float anglePct = -90.0f;
            int k = 0;
            foreach (float pct in percentages)
            {
                anglePct += 360.0f * (pct / 100);

                painter.fillColor = colors[k++];
                painter.BeginPath();
                painter.MoveTo(new Vector2(mRadius, mRadius));
                painter.Arc(new Vector2(mRadius, mRadius), mRadius, angle, anglePct);
                painter.Fill();

                angle = anglePct;
            }
        }
    }
}
