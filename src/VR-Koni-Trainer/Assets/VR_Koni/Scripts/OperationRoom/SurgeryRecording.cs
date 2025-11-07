using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using UnityEngine;
using UnityEngine.Localization;
using VR_Koni.GUI;
using VR_Koni.UserData;
using Debug = UnityEngine.Debug;

namespace VR_Koni.OperationRoom
{
    public class SurgeryRecording
    {
        // Constants
        private const long MAX_MILLISECONDS = 8000;
        
        // Private Fields
        private ToolBehaviour toolBehaviour;
        private Stopwatch stopWatch = new();
        private OperationRecorder operationRecorder;

        // Core data
        public bool AtLeastOneInside { get; private set; } = false;
        public List<SurgeryFrameData> FrameData { get; set; } = new();
        public float DeepestCut { get; set; } = 0f;
        public long SurgeryTime { get; set; } = 0;
        public double Volume { get; set; } = 0d;
        public List<int> FailureReasons { get; set; } = new();
        public int GameOverReason { get; set; } = 0;

        // Runtime-only objects
        [JsonIgnore(Condition = JsonIgnoreCondition.Always)]
        public GameObject OperationObject;

        [JsonIgnore(Condition = JsonIgnoreCondition.Always)]
        public GameObject CutOut;

        [JsonIgnore(Condition = JsonIgnoreCondition.Always)]
        public GameObject Remainings;

        [JsonIgnore(Condition = JsonIgnoreCondition.Always)]
        public Vector3 Position = Vector3.zero;

        [JsonIgnore(Condition = JsonIgnoreCondition.Always)]
        public Vector3 Scale = Vector3.zero;

        [JsonIgnore(Condition = JsonIgnoreCondition.Always)]
        public Quaternion Rotation = Quaternion.identity;
        
        /// <summary>
        /// Map of gameover key as integer to localized string description
        /// </summary>
        private static readonly Dictionary<int, LocalizedString> gameOverDict = new()
        {
            { 1, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureSurgeryTookTooLong") },
            { 2, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolTooDeep") },
            { 3, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolHandleContactWithDonut") },
            { 4, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolTurnedOnInside") },
            { 5, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolStillInside") },
            { 6, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolDroppedInside") },
            { 7, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolContactWithCylinderWhileActive") },
            { 8, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolDroppedWhileActive") },
            { 9, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureWireHitWrongObject") },
            { 10, new LocalizedString(ProjectConstants.UiToolKitLocalizationTableName, "FailureToolContactWithSpeculumWhileActive") }
        };
        // Todo: add Failures
        private static readonly Dictionary<int, LocalizedString> failureDict = new()
        {
            
        };

        // Constructor
        public SurgeryRecording()
        {
            // toolBehaviour = GameManager.Instance.GetToolBehaviour();
        }

        public SurgeryRecording(OperationRecorder operationRecorder)
        {
            this.operationRecorder = operationRecorder;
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

        // Frame recording
        public void RecordFrame()
        {
            OperationObject = toolBehaviour.operationObject;
            Record();
            FailureCheck();
        }

        private void Record()
        {
            SurgeryFrameData frame = new()
            {
                Timestamp = stopWatch.ElapsedMilliseconds,
                Inside = toolBehaviour.Inside,
                CutPoints = new List<Vector3>(toolBehaviour.cutPoints),
                CutPointInside = new List<bool>(toolBehaviour.cutPointInside),
                SurfacePoints = new List<Vector3>(toolBehaviour.surfacePoints),
                LowerEntryPoints = new List<RaycastHit>(toolBehaviour.lowerEntryPoints),
                UpperEntryPoints = new List<RaycastHit>(toolBehaviour.upperEntryPoints),
                HandlePoint = toolBehaviour.handelPointTransform.position,
                TipPoint = toolBehaviour.tipPointTransform.position,
                CutDepth = toolBehaviour.currentWireDepth
            };
            
            foreach (RaycastHit hit in toolBehaviour.lowerEntryPoints)
            {
                frame.LowerEntryPointUVs.Add(hit.textureCoord);
            }

            foreach (RaycastHit hit in toolBehaviour.upperEntryPoints)
            {
                frame.UpperEntryPointUVs.Add(hit.textureCoord);
            }

            frame.MainDirectionVector = CalculateMainDirection();
            FrameData.Add(frame);

            if (!AtLeastOneInside && frame.Inside)
                AtLeastOneInside = true;

            if (frame.CutDepth > DeepestCut)
                DeepestCut = frame.CutDepth;
        }
        
        public Vector3 CalculateMainDirection()
        {
            List<Vector3> validPoints = new();
            for (int i = 0; i < toolBehaviour.cutPoints.Count; i++)
            {
                if (i < toolBehaviour.cutPoints.Count - 1 && toolBehaviour.cutPointInside[i])
                    validPoints.Add(toolBehaviour.cutPoints[i]);
            }

            if (validPoints.Count >= 2)
            {
                Vector3 totalDirection = Vector3.zero;
                for (int i = 0; i < validPoints.Count - 1; i++)
                {
                    Vector3 direction = (validPoints[i + 1] - validPoints[i]).normalized;
                    totalDirection += direction;
                }

                return totalDirection.normalized;
            }
            
            return Vector3.zero;
        }

        // Failure detection
        private void FailureCheck()
        {
            SurgeryFrameData frame = FrameData.Last();
            SurgeryFrameData firstFrame = FrameData.FirstOrDefault();

            if (firstFrame != null && frame.Timestamp > firstFrame.Timestamp + MAX_MILLISECONDS)
                AddGameOverReason(1);

            if (frame.CutPointInside.Count > 0 && (frame.CutPointInside[0] || frame.CutPointInside[^1]))
                AddGameOverReason(2);
        }

        
        /// <summary>
        /// Sets the GameOverReason
        /// </summary>
        /// <param name="reason">integer key of gameover</param>
        public void AddGameOverReason(int reason)
        {
            if (!operationRecorder.operationFinished)
            {
                GameOverReason = reason;
                Debug.LogError(GetGameOverReasonAsString());
                operationRecorder.EndOperation();
            }
        }
        
        /// <summary>
        /// Adds a failure to FailureReasons List
        /// </summary>
        /// <param name="reason">integer key of failure</param>
        public void AddFailureReason(int reason)
        {
            if (!operationRecorder.operationFinished)
            {
                lock (FailureReasons)
                {
                    if (FailureReasons.Contains(reason)) return;
                    FailureReasons.Add(reason);
                }
            }
        }

        public void AddPointsWirePoints(SurgeryFrameData points)
        {
            FrameData.Add(points);
        }

        // Serialization
        public JsonObject SerializeData()
        {
            return new JsonObject
            {
                ["Serialized Data"] = JsonSerializer.Serialize(this, GetJsonSerializerOptions())
            };
        }

        public JsonObject SerializeGameobjects()
        {
            JsonObject gameObjectData = new();
            gameObjectData["OperationObject"] = OperationObject ? GameObjectSerializer.SerializeGameObject(OperationObject) : "";
            gameObjectData["CutOutObject"] = CutOut ? GameObjectSerializer.SerializeGameObject(CutOut) : "";
            gameObjectData["RemainingObject"] = Remainings ? GameObjectSerializer.SerializeGameObject(Remainings) : "";

            gameObjectData["Position"] = new JsonArray(Position.x, Position.y, Position.z);
            gameObjectData["Scale"] = new JsonArray(Scale.x, Scale.y, Scale.z);
            gameObjectData["Rotation"] = new JsonArray(Rotation.x, Rotation.y, Rotation.z, Rotation.w);
            return gameObjectData;
        }

        public static SurgeryRecording Deserialize(JsonObject data)
        {
            return JsonSerializer.Deserialize<SurgeryRecording>(
                data["Serialized Data"], GetJsonSerializerOptions());
        }

        public static SurgeryRecording Deserialize(JsonObject data, JsonObject gameObjectData)
        {
            SurgeryRecording recording = Deserialize(data);

            recording.OperationObject = GameObjectSerializer.DeserializeGameObject(gameObjectData["OperationObject"].ToString());
            recording.CutOut = GameObjectSerializer.DeserializeGameObject(gameObjectData["CutOutObject"].ToString());
            recording.Remainings = GameObjectSerializer.DeserializeGameObject(gameObjectData["RemainingObject"].ToString());

            JsonArray pos = gameObjectData["Position"].AsArray();
            recording.Position = new Vector3(pos[0].GetValue<float>(), pos[1].GetValue<float>(), pos[2].GetValue<float>());

            JsonArray scale = gameObjectData["Scale"].AsArray();
            recording.Scale = new Vector3(scale[0].GetValue<float>(), scale[1].GetValue<float>(), scale[2].GetValue<float>());

            JsonArray rot = gameObjectData["Rotation"].AsArray();
            recording.Rotation = new Quaternion(rot[0].GetValue<float>(), rot[1].GetValue<float>(), rot[2].GetValue<float>(), rot[3].GetValue<float>());

            return recording;
        }

        // Debug / logging
        public override string ToString()
        {
            StringBuilder sb = new();
            foreach (SurgeryFrameData frame in FrameData)
            {
                sb.AppendLine(frame.ToString());
            }

            return sb.ToString();
        }

        // JSON Options
        private static JsonSerializerOptions GetJsonSerializerOptions()
        {
            return new JsonSerializerOptions
            {
                NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
                IgnoreReadOnlyProperties = true,
                IgnoreReadOnlyFields = true,
                IncludeFields = true
            };
        }
        
        /// <summary>
        /// Returns the Failure reason List as localized strings
        /// </summary>
        /// <returns>List of localized FailureReasons as strings</returns>
        public List<string> GetFailureReasonsAsString()
        {
            List<string> failureReasonsString = new();
            foreach (int failurekey in FailureReasons)
            {
                failureReasonsString.Add(failureDict[failurekey].GetLocalizedString());
            }
            return failureReasonsString;
        }
        
        /// <summary>
        /// Returns the Game Over reason as localized String
        /// </summary>
        /// <returns>localized GameOverReason as string</returns>
        public string GetGameOverReasonAsString()
        {
            return gameOverDict[GameOverReason].GetLocalizedString();
        }
    }
}
