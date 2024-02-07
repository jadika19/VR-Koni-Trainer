using System;
using System.Xml.Schema;
using DocumentFormat.OpenXml.Drawing;
using UnityEngine;
using TMPro;

namespace VR_Koni
{ 
    public class GraphAxis : MonoBehaviour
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
        private bool graphIsOverKoni;
        
        // Start is called before the first frame update
        void Start()
        {
            //for testing, use "CreateGraphAxis" method for actual use
            //RoundMinMax(0.3f, 16.8f, 0f, 30f);
            //CreateXAxisLabels();
            //CreateYAxisLabels();
            //ChangeDescriptions("x axis described here", "y axis described here");
        }

        public void CreateGraphAxis(float xMinf, float xMaxf, float yMinf, float yMaxf, string xDescriptionf,
                                    string yDescriptionf, bool graphIsOverKonif)
        {
            AbortChildren();
            Debug.Log("xMinf:" + xMinf + " xMaxf:" + xMaxf + " yMinf:" +yMinf + " yMaxf:" +yMaxf + xDescriptionf + yDescriptionf);
            RoundMinMax(xMinf, xMaxf, yMinf, yMaxf);
            Debug.Log("xMin:" + xMin + " xMax:" + xMax + " yMin:" +yMin + " yMax:" +yMax);
            CreateXAxisLabels();
            CreateYAxisLabels();
            ChangeDescriptions(xDescriptionf, yDescriptionf);
        }
        private void CreateXAxisLabels()
        {
            float tempwidthX = xTransform.GetComponent<RectTransform>().rect.width;
            float numberOfLabels = Math.Abs(xMax - xMin);
            float xDistanceBetweenLabels = tempwidthX / numberOfLabels;
            int tempXMax = xMax;
            
            for (int i = (int)numberOfLabels; i>0; i--)
            {
                GameObject axisLabelX = UnityEngine.Object.Instantiate(xaxisLabelPrefab, xTransform, false);
                AxisLabel tempLabelX = axisLabelX.GetComponent<AxisLabel>();
                axisLabelX.transform.SetParent(xTransform);

                axisLabelX.transform.localScale = Vector3.one;
                
                axisLabelX.transform.localPosition = new Vector3(xDistanceBetweenLabels*i, -6, 0);
                if((Convert.ToBoolean(i%2)))
                {
                    tempLabelX.SetValues((tempXMax.ToString()));
                }
                else
                {
                    tempLabelX.SetValues("");
                }
                if ((xMax - xMin)< 0)
                {
                    tempXMax++;
                }
                else
                {
                    tempXMax--;
                }
            }
        }
        private void CreateYAxisLabels()
        {
            float tempwidthY = yTransform.GetComponent<RectTransform>().rect.height;
            float numberOfLabels = Math.Abs(yMax - yMin);
            float yDistanceBetweenLabels = tempwidthY / numberOfLabels;
            int tempYMax = yMax;
            
            for (int i = (int)numberOfLabels; i>0; i--)
            {
                GameObject axisLabelY = UnityEngine.Object.Instantiate(yaxisLabelPrefab, yTransform, false);
                AxisLabel tempLabelY = axisLabelY.GetComponent<AxisLabel>();
                axisLabelY.transform.SetParent(yTransform);

                axisLabelY.transform.localScale = Vector3.one;
            
                axisLabelY.transform.localPosition = new Vector3(-5, yDistanceBetweenLabels*i, 0);
                if((Convert.ToBoolean(i%2)))
                {
                    tempLabelY.SetValues((tempYMax.ToString()));
                }
                else
                {
                    tempLabelY.SetValues("");
                }

                if ((yMax - yMin)< 0)
                {
                    tempYMax++;
                }
                else
                {
                    tempYMax--;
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
