using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using MathNet.Numerics.LinearRegression;
using MathNet.Numerics;

namespace VR_Koni.OperationRoom
{
    public class SurgeryFrameData
    {
        public bool Inside = false;
        public List<Vector3> CutPoints = new List<Vector3>();
        public List<bool> CutPointInside = new List<bool>();
        public List<Vector3> SurfacePoints = new List<Vector3>();
        public Vector3 HandlePoint = Vector3.zero;
        public long Timestamp = 0;

        //LowerBound and UpperBound are the points on the surface between ToolPoits which are inside and outside
        public Vector3 LowerEntryPoint = Vector3.zero;
        public Vector3 UpperEntryPoint = Vector3.zero;
        public Vector3 TipPoint = Vector3.zero;

        public RaycastHit LowerHit = new();
        public RaycastHit UpperHit = new();

        //Calculatet Later
        public Vector3 DeepestPoint = Vector3.positiveInfinity;
        public float WireDepth = 0;

        public Vector3 Offset = Vector3.zero;
        public Quaternion XRotation = Quaternion.identity;
        public Quaternion YRotation = Quaternion.identity;

        public void CalculateDeepestPoint()
        {
            Debug.LogWarning("This Function does not Work");
            return;
            if (!Inside) return;
            if (LowerEntryPoint == Vector3.positiveInfinity || UpperEntryPoint == Vector3.positiveInfinity) return;

            Offset = LowerEntryPoint;

            Vector3 xAxis = UpperEntryPoint - LowerEntryPoint;
            Vector3 yAxis = TipPoint - HandlePoint;

            XRotation = Quaternion.FromToRotation(xAxis, Vector3.right);
            yAxis = XRotation * yAxis;
            YRotation = Quaternion.FromToRotation(yAxis, Vector3.up);

            Vector3 localLowerBound = LowerEntryPoint - Offset;
            localLowerBound = XRotation * localLowerBound;
            localLowerBound = YRotation * localLowerBound;

            Vector3 localUpperBound = UpperEntryPoint - Offset;
            localUpperBound = XRotation * localUpperBound;
            localUpperBound = YRotation * localUpperBound;

            List<Vector3> localCutPoints = new();
            List<Vector3> localSurfacePoints = new();
            localSurfacePoints.Add(localLowerBound);
            for (int i = 0; i < CutPoints.Count; i++)
            {
                Vector3 cutPoint = CutPoints[i];
                Vector3 localCutPoint = cutPoint - Offset;
                localCutPoint = XRotation * localCutPoint;
                localCutPoint = YRotation * localCutPoint;
                localCutPoints.Add(localCutPoint);

                Vector3 surfacePoint = SurfacePoints[i];
                Vector3 localSurfacePoint = surfacePoint - Offset;
                localSurfacePoint = XRotation * localSurfacePoint;
                localSurfacePoint = YRotation * localSurfacePoint;
                localSurfacePoints.Add(localSurfacePoint);
            }
            localSurfacePoints.Add(localUpperBound);

            double[] xCut = localCutPoints.Select(x => (double)x.x).ToArray();
            double[] yCut = localCutPoints.Select(x => (double)x.y).ToArray();
            double[] cutPolynomial = Fit.Polynomial(xCut, yCut, xCut.Length - 1);

            double[] xSurface = localSurfacePoints.Select(x => (double)x.x).ToArray();
            double[] ySurface = localSurfacePoints.Select(x => (double)x.y).ToArray();
            double[] surfacePolynomial = Fit.Polynomial(xSurface, ySurface, xSurface.Length - 1);

            double[] delta = new double[Math.Max(surfacePolynomial.Length, cutPolynomial.Length)];
            for (int i = 0; i < delta.Length; i++)
            {
                if (i >= surfacePolynomial.Length)
                {
                    if (i >= cutPolynomial.Length)
                    {
                        delta[i] = 0.0;
                    }
                    else
                    {
                        delta[i] = cutPolynomial[i];
                    }
                }
                else if (i >= cutPolynomial.Length)
                {
                    delta[i] = -surfacePolynomial[i];
                }
                else
                {
                    delta[i] = cutPolynomial[i] - surfacePolynomial[i];
                }
            }

        }
        public string ToCSVEntry()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(Timestamp.ToString());
            sb.Append(',');

            return sb.ToString();
        }
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(Timestamp.ToString());
            sb.Append("Cut Points: ");
            for (int i = 0; i<CutPoints.Count;i++)
            {
                sb.Append(i);
                sb.Append(": ");
                sb.Append(CutPoints[i].ToString());
            }
            sb.AppendLine();

            sb.Append("Cut Point Inside: ");
            for (int i = 0; i < CutPointInside.Count; i++)
            {
                sb.Append(i);
                sb.Append(": ");
                sb.Append(CutPointInside[i].ToString());
            }
            sb.AppendLine();

            sb.Append("Surface Point: ");
            for (int i = 0; i < SurfacePoints.Count; i++)
            {
                sb.Append(i);
                sb.Append(": ");
                sb.Append(SurfacePoints[i].ToString());
            }
            sb.AppendLine();
            return sb.ToString();
        }
    }
}
