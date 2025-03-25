using UnityEngine;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Debug = System.Diagnostics.Debug;
using System.Text;

namespace VR_Koni.OperationRoom
{
    public class SurgeryRecording
    {
        public ReadOnlyCollection<SurgeryFrameData> FrameData
        {
            get { return new ReadOnlyCollection<SurgeryFrameData>(frameData); }
        }
        public bool AtLeastOneInside { get; private set; } = false;


        private List<SurgeryFrameData> frameData = new();

        public SurgeryFrameData? FirstInsideFrame = null;
        
        public GameObject OperationObject;
        public Vector3 Position;
        public Vector3 Scale;
        public Quaternion Rotation;


        private Stopwatch stopWatch = new();
        public List<string> FailureReasons = new();
        private const long MAX_MILLISECONDS = 8000;
        public const string FAILURE_OVERTIME = "Surgery took to long";
        public const string FAILURE_ALL_TO_DEEP = "Tool to deep inside object";
        public const string FAILURE_PARTIAL_TO_DEEP = "Part of tool to deep inside object";
        public const string FAILURE_INSIDE_WHEN_TURNED_ON = "Tool turned on while inside";

        private bool calculatedDeepestPoints = false;

        public event Action<SurgeryRecording> CalculationDone;
        public void AddPointsWirePoints(SurgeryFrameData points)
        {
            frameData.Add(points);
        }

        public void RecordFrame(ToolBehaviour tool)
        {
            OperationObject = tool.OperationObject;
            Record(tool);
            FailureCheck();
        }
        private void Record(ToolBehaviour tool)
        {
            SurgeryFrameData frame = new SurgeryFrameData();
            frame.Timestamp = stopWatch.ElapsedMilliseconds;

            frame.Inside = tool.Inside;
            frame.CutPoints = new List<Vector3>(tool.CutPoints);
            frame.CutPointInside = new List<bool>(tool.CutPointInside);
            frame.SurfacePoints = new List<Vector3>(tool.SurfacePoints);
            frame.HandlePoint = tool.HandlePoint;
            frame.LowerEntryPoint = tool.LowerEntryPoint;
            frame.UpperEntryPoint = tool.UpperEntryPoint;
            frame.TipPoint = tool.TipPoint;
            frame.LowerHit = tool.LowerHit;
            frame.UpperHit = tool.UpperHit;
            frame.WireDepth = tool.currentWireDepth;
            frameData.Add(frame);
            if (AtLeastOneInside == false && frame.Inside == true)
            {
                AtLeastOneInside = true;
            }
            if (FirstInsideFrame == null && frame.Inside)
            {
                FirstInsideFrame = frame;
            }
            //Task.Run(() => { frame.CalculateDeepestPoint(); });
        }
        private void FailureCheck()
        {
            SurgeryFrameData frame = frameData.Last();
            if (FirstInsideFrame != null && frame.Timestamp > MAX_MILLISECONDS + FirstInsideFrame.Timestamp)
            {
                AddFailureReason(FAILURE_OVERTIME);
            }

            bool allInsideCheck = true;
            foreach (bool inside in frame.CutPointInside)
            {
                if (!inside) allInsideCheck = false;
            }
            if (allInsideCheck)
            {
                AddFailureReason(FAILURE_ALL_TO_DEEP);
            }
            if (frame.LowerEntryPoint == Vector3.positiveInfinity || frame.UpperEntryPoint == Vector3.positiveInfinity)
            {
                AddFailureReason(FAILURE_PARTIAL_TO_DEEP);
            }
        }

        public void StartTimer()
        {
            stopWatch.Start();
        }
        public void StopTimer()
        {
            stopWatch.Stop();
        }
        public void AddFailureReason(string reason)
        {
            lock (FailureReasons)
            {
                if (FailureReasons.Contains(reason)) return;
                FailureReasons.Add(reason);
            }
        }

        public void CaclulateDeepestPoint()
        {
            if (!calculatedDeepestPoints)
            {
                calculatedDeepestPoints = true;
                Task.Run(() => { CalcDeepestPoints(); });
            }
        }
        private void CalcDeepestPoints()
        {

            /*
            foreach (SurgeryFrameData frameData in frameData)
            {
                Task.Run(() => { frameData.CalculateDeepestPoint(); });

            }
            CalculationDone?.Invoke(this);*/
        }
        public override string ToString()
        {
            StringBuilder stringBuilder = new StringBuilder();
            foreach (SurgeryFrameData frame in frameData)
            { stringBuilder.AppendLine(frame.ToString()); }
            return stringBuilder.ToString();
        }
    }


}
