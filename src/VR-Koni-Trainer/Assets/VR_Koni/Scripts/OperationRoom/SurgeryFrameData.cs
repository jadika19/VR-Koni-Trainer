using System.Collections.Generic;
using System.Text;
using DocumentFormat.OpenXml.Drawing.Charts;
using UnityEngine;

namespace VR_Koni.OperationRoom
{
    public class SurgeryFrameData
    {
        // Properties
        public bool Inside { get; set; } = false;
        public List<Vector3> CutPoints { get; set; } = new();
        public List<bool> CutPointInside { get; set; } = new();
        public List<Vector3> SurfacePoints { get; set; } = new();
        public Vector3 HandlePoint { get; set; } = Vector3.zero;
        public long Timestamp { get; set; } = 0;
        public List<RaycastHit> LowerEntryPoints { get; set; } = new();
        public List<RaycastHit> UpperEntryPoints { get; set; } = new();
        public List<Vector2> LowerEntryPointUVs { get; set; } = new();
        public List<Vector2> UpperEntryPointUVs { get; set; } = new();
        public Vector3 TipPoint { get; set; } = Vector3.zero;
        public float CutVelocity { get; set; } = 0;
        public Vector3 MainDirectionVector { get; set; }
        public float CutDepth { get; set; } = 0;
        public Vector3 Offset { get; set; } = Vector3.zero;
        public Quaternion XRotation { get; set; } = Quaternion.identity;
        public Quaternion YRotation { get; set; } = Quaternion.identity;

        public string ToCSVEntry()
        {
            StringBuilder sb = new();
            sb.Append(Timestamp);
            sb.Append(',');
            
            return sb.ToString();
        }
        
        public override string ToString()
        {
            StringBuilder sb = new();
            
            sb.AppendLine(Timestamp.ToString());
            
            sb.Append("Cut Points: ");
            for (int i = 0; i < CutPoints.Count;i++)
            {
                sb.Append(i).Append(": ").Append(CutPoints[i].ToString());
            }
            sb.AppendLine();

            sb.Append("Cut Point Inside: ");
            for (int i = 0; i < CutPointInside.Count; i++)
            {
                sb.Append(i).Append(": ").Append(CutPointInside[i].ToString());
            }
            sb.AppendLine();

            sb.Append("Surface Point: ");
            for (int i = 0; i < SurfacePoints.Count; i++)
            {
                sb.Append(i).Append(": ").Append(SurfacePoints[i].ToString());
            }
            sb.AppendLine();
            
            if (MainDirectionVector != Vector3.zero)
            {
                sb.Append("Main Direction: ");
                sb.Append(MainDirectionVector.ToString());
                sb.AppendLine();
            }
            
            return sb.ToString();
        }
    }
}
