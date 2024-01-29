using System;
using DocumentFormat.OpenXml.Drawing;
using UnityEngine;
using TMPro;

namespace VR_Koni
{ 
    public class Graphs : MonoBehaviour
    {
        [SerializeField] private GameObject xaxisLabelPrefab;
        [SerializeField] private GameObject yaxisLabelPrefab;
        [SerializeField] private RectTransform xTransform; 
        [SerializeField] private RectTransform yTransform;
        [SerializeField] private TMP_Text xDescription;
        [SerializeField] private TMP_Text yDescription;

        private int xMax;
        private int xMin;
        private int yMax;
        private int yMin;
        
        // Start is called before the first frame update
        void Start()
        {
            //for testing, use "CreateGraphAxis" method for actual use
            RoundMinMax(0.3f, 16.8f, 0f, 30f);
            CreateXAxisLabels();
            CreateYAxisLabels();
            ChangeDescriptions("x axis described here", "y axis described here");
        }

        public void CreateGraphAxis(float xMin, float xMax, float yMin, float yMax, string xDescription,
                                    string yDescription)
        {
            RoundMinMax(xMin, xMax, yMin, yMax);
            CreateXAxisLabels();
            CreateYAxisLabels();
            ChangeDescriptions(xDescription, yDescription);
        }
        private void CreateXAxisLabels()
        {
            float tempwidthX = xTransform.GetComponent<RectTransform>().rect.width;
            float numberOfLabels = (xMax - xMin);
            float xDistanceBetweenLabels = tempwidthX / numberOfLabels;
            
            for (int i = (int)numberOfLabels; i>0; i--)
            {
                GameObject axisLabelX = UnityEngine.Object.Instantiate(xaxisLabelPrefab, xTransform, true);
                AxisLabel tempLabelX = axisLabelX.GetComponent<AxisLabel>();
                axisLabelX.transform.SetParent(xTransform);

                axisLabelX.transform.localScale = Vector3.one;
            
                axisLabelX.transform.localPosition = new Vector3(xDistanceBetweenLabels*i, -6, 0);
                if((Convert.ToBoolean(i%2)))
                {
                    tempLabelX.SetValues((i-Math.Abs(xMin)).ToString());
                }
                else
                {
                    tempLabelX.SetValues("");
                }
            }
        }
        private void CreateYAxisLabels()
        {
            float tempwidthY = yTransform.GetComponent<RectTransform>().rect.height;
            float numberOfLabels = (yMax - yMin);
            float yDistanceBetweenLabels = tempwidthY / numberOfLabels;
            
            for (int i = (int)numberOfLabels; i>0; i--)
            {
                GameObject axisLabelY = UnityEngine.Object.Instantiate(yaxisLabelPrefab, yTransform, true);
                AxisLabel tempLabelY = axisLabelY.GetComponent<AxisLabel>();
                axisLabelY.transform.SetParent(yTransform);

                axisLabelY.transform.localScale = Vector3.one;
            
                axisLabelY.transform.localPosition = new Vector3(-5, yDistanceBetweenLabels*i, 0);
                if((Convert.ToBoolean(i%2)))
                {
                    tempLabelY.SetValues((i-Math.Abs(yMin)).ToString());
                }
                else
                {
                    tempLabelY.SetValues("");
                }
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
    }
}
