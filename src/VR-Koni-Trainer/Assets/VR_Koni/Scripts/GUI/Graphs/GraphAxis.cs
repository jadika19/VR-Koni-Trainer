using System;
using TMPro;
using UnityEngine;

namespace VR_Koni.GUI.Graphs
{
    public class GraphAxis : MonoBehaviour
    {
        [SerializeField] private GameObject xAxisLabelPrefab;
        [SerializeField] private GameObject yAxisLabelPrefab;
        [SerializeField] private RectTransform xTransform;
        [SerializeField] private RectTransform yTransform;
        [SerializeField] private TMP_Text xDescription;
        [SerializeField] private TMP_Text yDescription;

        private int xMax;
        private int xMin;
        private int yMax;
        private int yMin;
        private bool graphIsOverKoni;

        public void CreateGraphAxis(float xMinf, float xMaxf, float yMinf, float yMaxf, string xDescriptionf,
                                    string yDescriptionf, bool graphIsOverKonif)
        {
            AbortChildren();
            RoundMinMax(xMinf, xMaxf, yMinf, yMaxf);
            CreateXAxisLabels();
            CreateYAxisLabels();
            ChangeDescriptions(xDescriptionf, yDescriptionf);
        }
        private void CreateXAxisLabels()
        {
            float tempWidthX = xTransform.GetComponent<RectTransform>().rect.width;
            float numberOfLabels = Math.Abs(xMax - xMin);
            float xDistanceBetweenLabels = tempWidthX / numberOfLabels;
            int tempXMax = xMax;

            for (int i = (int)numberOfLabels; i>0; i--)
            {
                GameObject axisLabelX = Instantiate(xAxisLabelPrefab, xTransform, false);
                AxisLabel tempLabelX = axisLabelX.GetComponent<AxisLabel>();
                axisLabelX.transform.SetParent(xTransform);

                axisLabelX.transform.localScale = Vector3.one;

                axisLabelX.transform.localPosition = new Vector3(xDistanceBetweenLabels*i, -6, 0);
                tempLabelX.SetValues(Convert.ToBoolean(i % 2) ? tempXMax.ToString() : "");

                if (xMax - xMin< 0)
                    tempXMax++;
                else
                    tempXMax--;
            }
        }
        private void CreateYAxisLabels()
        {
            float tempWidthY = yTransform.GetComponent<RectTransform>().rect.height;
            float numberOfLabels = Math.Abs(yMax - yMin);
            float yDistanceBetweenLabels = tempWidthY / numberOfLabels;
            int tempYMax = yMax;

            for (int i = (int)numberOfLabels; i>0; i--)
            {
                GameObject axisLabelY = Instantiate(yAxisLabelPrefab, yTransform, false);
                AxisLabel tempLabelY = axisLabelY.GetComponent<AxisLabel>();
                axisLabelY.transform.SetParent(yTransform);

                axisLabelY.transform.localScale = Vector3.one;

                axisLabelY.transform.localPosition = new Vector3(-5, yDistanceBetweenLabels*i, 0);
                tempLabelY.SetValues(Convert.ToBoolean(i % 2) ? tempYMax.ToString() : "");

                if (yMax - yMin< 0)
                    tempYMax++;
                else
                    tempYMax--;
            }
        }
        private void RoundMinMax(float xMinToRound, float xMaxToRound, float yMinToRound, float yMaxToRound)
        {
            xMax = (int)Math.Ceiling(xMaxToRound);
            xMin = (int)Math.Floor(xMinToRound);
            yMax = (int)Math.Ceiling(yMaxToRound);
            yMin = (int)Math.Floor(yMinToRound);
        }
        private void ChangeDescriptions(string xDesc, string yDesc)
        {
            xDescription.text = xDesc;
            yDescription.text = yDesc;
        }

        private void AbortChildren()
        {
            foreach (Transform child in xTransform)
            {
                Destroy(child.gameObject);
            }
            foreach (Transform child in yTransform)
            {
                Destroy(child.gameObject);
            }
        }
    }
}
