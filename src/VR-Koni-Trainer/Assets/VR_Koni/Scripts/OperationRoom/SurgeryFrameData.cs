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
        public bool Inside { get; set; } = false;
        public List<Vector3> CutPoints { get; set; } = new List<Vector3>();
        public List<bool> CutPointInside { get; set; } = new List<bool>();
        public List<Vector3> SurfacePoints { get; set; } = new List<Vector3>();
        public Vector3 HandlePoint { get; set; } = Vector3.zero;
        public long Timestamp { get; set; } = 0;
        public List<RaycastHit> LowerEntryPoints { get; set; } = new List<RaycastHit>();
        public List<RaycastHit> UpperEntryPoints { get; set; } = new List<RaycastHit>();
        public List<Vector2> LowerEntryPointUVs { get; set; } = new List<Vector2>();
        public List<Vector2> UpperEntryPointUVs { get; set; } = new List<Vector2>();
        public Vector3 TipPoint { get; set; } = Vector3.zero;
        public float CutDepth { get; set; } = 0;

        public Vector3 Offset { get; set; } = Vector3.zero;
        public Quaternion XRotation { get; set; } = Quaternion.identity;
        public Quaternion YRotation { get; set; } = Quaternion.identity;
        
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
