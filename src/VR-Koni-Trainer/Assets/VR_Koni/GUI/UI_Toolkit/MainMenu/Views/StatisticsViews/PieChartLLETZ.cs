using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.UserData;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views.StatisticsViews
{
    public class PieChartLLETZ : VisualElement
    {
        private float mRadius = 100.0f;
        private List<int> scores = new List<int>{0,0,0,0};
        public float Radius
        {
            get => mRadius;
            set
            {
                mRadius = value;
                MarkDirtyRepaint();
            }
        }

        private void GetLLETZScoreForAllSurgeries()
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

        public float Diameter => mRadius * 2.0f;

        public PieChartLLETZ()
        {
            GetLLETZScoreForAllSurgeries();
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
            
                mRadius = Mathf.Min(parentWidth, parentHeight) * 0.35f;
                MarkDirtyRepaint();
            }
        }

        private void DrawCanvas(MeshGenerationContext ctx)
        {
            Painter2D painter = ctx.painter2D;
        
            // Normalize values to percentages
            float total = scores[0] + scores[1] + scores[2] + scores[3];
            float[] percentages = new float[]
            {
                scores[0] / total,
                scores[1] / total,
                scores[2] / total,
                scores[3] / total
            };

            // Define colors for each segment
            Color32[] colors = new Color32[]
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
                painter.MoveTo(new Vector2(mRadius, mRadius));
                painter.Arc(new Vector2(mRadius, mRadius), mRadius, startAngle, startAngle + sweepAngle);
                painter.Fill();

                // Update start angle for next segment
                startAngle += sweepAngle;
            }
        }
    }
}
