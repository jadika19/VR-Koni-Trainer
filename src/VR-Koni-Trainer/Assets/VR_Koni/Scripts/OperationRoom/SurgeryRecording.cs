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
using System.Text.Json.Nodes;
using System.Text.Json;
using VR_Koni.UserData;
using System.Text.Json.Serialization;

namespace VR_Koni.OperationRoom
{
    public class SurgeryRecording
    {
        public bool AtLeastOneInside { get; private set; } = false;

        public List<SurgeryFrameData> FrameData { get; set; } = new();

        public SurgeryFrameData FirstInsideFrame { get; set; } = null;
        public SurgeryFrameData LastInsideFrame { get; set; } = null;
        public float DeepestCut { get; set; } = 0f;
        public long SurgeryTime { get; set; } = 0;
        public double Volume { get; set; } = 0d;

        [JsonIgnore(Condition = JsonIgnoreCondition.Always)]
        public GameObject OperationObject;
        [JsonIgnore(Condition = JsonIgnoreCondition.Always)]
        public Vector3 Position = Vector3.zero;
        [JsonIgnore(Condition = JsonIgnoreCondition.Always)]
        public Vector3 Scale = Vector3.zero;
        [JsonIgnore(Condition = JsonIgnoreCondition.Always)]
        public Quaternion Rotation = Quaternion.identity;

        [JsonIgnore(Condition = JsonIgnoreCondition.Always)]
        public GameObject CutOut;
        [JsonIgnore(Condition = JsonIgnoreCondition.Always)]
        public GameObject Remainings;

        private Stopwatch stopWatch = new();
        public List<string> FailureReasons { get; set; } = new();
        private const long MAX_MILLISECONDS = 8000;
        public const string FAILURE_OVERTIME = "Surgery took to long";
        public const string FAILURE_ALL_TO_DEEP = "Tool to deep inside object";
        public const string FAILURE_PARTIAL_TO_DEEP = "Part of tool to deep inside object";
        public const string FAILURE_INSIDE_WHEN_TURNED_ON = "Tool turned on while inside";

        private bool calculatedDeepestPoints = false;

        public event Action<SurgeryRecording> OnCalculationDone;


        public void AddPointsWirePoints(SurgeryFrameData points)
        {
            FrameData.Add(points);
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
            frame.LowerEntryPoints = new List<RaycastHit>(tool.LowerEntryPoints);
            frame.UpperEntryPoints = new List<RaycastHit>(tool.UpperEntryPoints);
            frame.HandlePoint = tool.HandlePoint;
            foreach (RaycastHit hit in tool.LowerEntryPoints)
            {
                frame.LowerEntryPointUVs.Add(hit.textureCoord);
            }
            foreach (RaycastHit hit in tool.UpperEntryPoints)
            {
                frame.UpperEntryPointUVs.Add(hit.textureCoord);
            }
            frame.TipPoint = tool.TipPoint;
            frame.CutDepth = tool.CurrentWireDepth;
            FrameData.Add(frame);

            if (AtLeastOneInside == false && frame.Inside == true)
            {
                AtLeastOneInside = true;
            }

            if (FirstInsideFrame == null && frame.Inside)
            {
                FirstInsideFrame = frame;
            }
            if (FirstInsideFrame != null && LastInsideFrame == null && !frame.Inside)
            {
                LastInsideFrame = frame;
            }

            if (frame.CutDepth > DeepestCut)
            {
                DeepestCut = frame.CutDepth;
            }
            //Task.Run(() => { frame.CalculateDeepestPoint(); });
        }
        private void FailureCheck()
        {
            SurgeryFrameData frame = FrameData.Last();
            if (FirstInsideFrame != null && frame.Timestamp > MAX_MILLISECONDS + FirstInsideFrame.Timestamp)
            {
                AddFailureReason(FAILURE_OVERTIME);
            }
            
            //If any of the points to the wire sides is inside, the snare is too deep inside
            if (frame.CutPointInside[0]||frame.CutPointInside[^1])
            {
                AddFailureReason(FAILURE_ALL_TO_DEEP);
            }
        }

        public void StartTimer()
        {
            stopWatch.Start();
        }
        public void StopTimer()
        {
            stopWatch.Stop();
            SurgeryTime = stopWatch.ElapsedMilliseconds;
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

            }*/
            OnCalculationDone?.Invoke(this);
        }

        public JsonObject SerializeData()
        {
            JsonObject json = new JsonObject();
            json["Serialized Data"] = JsonSerializer.Serialize(this, JsonSerializerOptions());

            return json;
        }
        public JsonObject SerializeGameobjects()
        {
            JsonObject gameObjectData = new JsonObject();
            gameObjectData["OperationObject"] = GameObjectSerializer.SerializeGameObject(OperationObject);
            gameObjectData["CutOutObject"] = GameObjectSerializer.SerializeGameObject(CutOut);
            gameObjectData["RemainingObject"] = GameObjectSerializer.SerializeGameObject(Remainings);
            gameObjectData["Position"] = new JsonArray(Position.x, Position.y, Position.z);
            gameObjectData["Scale"] = new JsonArray(Scale.x, Scale.y, Scale.z);
            gameObjectData["Rotation"] = new JsonArray(Rotation.x, Rotation.y, Rotation.z, Rotation.w);
            return gameObjectData;
        }
        public static SurgeryRecording Deserialize(JsonObject data)
        {
            SurgeryRecording recording = JsonSerializer.Deserialize<SurgeryRecording>(data["Serialized Data"], JsonSerializerOptions());

            return recording;
        }
        public static SurgeryRecording Deserialize(JsonObject data, JsonObject gameObjectData)
        {
            SurgeryRecording recording = SurgeryRecording.Deserialize(data);
            recording.OperationObject = GameObjectSerializer.DeserializeGameObject(gameObjectData["OperationObject"].ToString());
            recording.CutOut = GameObjectSerializer.DeserializeGameObject(gameObjectData["CutOutObject"].ToString());
            recording.Remainings = GameObjectSerializer.DeserializeGameObject(gameObjectData["RemainingObject"].ToString());
            recording.Position.x = gameObjectData["Position"].AsArray()[0].GetValue<float>();
            recording.Position.y = gameObjectData["Position"].AsArray()[1].GetValue<float>();
            recording.Position.z = gameObjectData["Position"].AsArray()[2].GetValue<float>();
            recording.Scale.x = gameObjectData["Scale"].AsArray()[0].GetValue<float>();
            recording.Scale.y = gameObjectData["Scale"].AsArray()[1].GetValue<float>();
            recording.Scale.z = gameObjectData["Scale"].AsArray()[2].GetValue<float>();
            recording.Rotation.x = gameObjectData["Rotation"].AsArray()[0].GetValue<float>();
            recording.Rotation.y = gameObjectData["Rotation"].AsArray()[1].GetValue<float>();
            recording.Rotation.z = gameObjectData["Rotation"].AsArray()[2].GetValue<float>();
            recording.Rotation.w = gameObjectData["Rotation"].AsArray()[3].GetValue<float>();
            return recording;
        }
        public override string ToString()
        {
            StringBuilder stringBuilder = new StringBuilder();
            foreach (SurgeryFrameData frame in FrameData)
            { stringBuilder.AppendLine(frame.ToString()); }
            return stringBuilder.ToString();
        }

        private static JsonSerializerOptions JsonSerializerOptions()
        {
            JsonSerializerOptions options = new JsonSerializerOptions();
            options.NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals;
            options.IgnoreReadOnlyProperties = true;
            options.IgnoreReadOnlyFields = true;
            options.IncludeFields = true;
            return options;
        }
    }


}
