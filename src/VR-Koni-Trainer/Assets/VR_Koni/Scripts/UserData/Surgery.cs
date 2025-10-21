using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using Mono.Data.Sqlite;
using Unity.Mathematics;
using UnityEngine;
using VR_Koni.OperationRoom;
using VR_Koni.SDF.Raymarching.Scripts;

namespace VR_Koni.UserData
{
    /// <summary>
    /// Class <c>Surgery</c> models a training attempt (regarding of it was successful or a failure) of a certain User.
    /// </summary>
    [Serializable]
    public class Surgery
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public DateTime Timestamp { get; private set; }
        public int LLETZ { get; private set; }
        //The SlingOnTime is defined in milliseconds
        public float SlingOnTimeInSeconds { get; private set; }
        //The ContactTime is defined in milliseconds
        public float ContactTimeInSeconds { get; private set; }
        public float MaxDepthInMM { get; private set; }
        public double VolumeInMM { get; private set; }
        private readonly Queue<float> velocityWindow = new Queue<float>();
        private float LastVelocity = 0f;
        private int WindowSize = 8;
        
        private List<SDFShapes.TransformData> frameData = new();
        private List<FailureChecker.LoseCriteria> loseCriteria = new();

        public const string SQL_SELECT_HEADER =
            "id, username, timestamp, max_depth, lletz, contact_time, sling_on_time, volume, data, failure_reason";
        
        //Constructor for SurgeryWriteToDB
        public Surgery(List<SDFShapes.TransformData> frameData, float volume, float slingOnTime, float contactTime, List<FailureChecker.LoseCriteria> loseCriteria) 
        {
            if (DataManager.Instance.CurrentUser != null)
                Username = DataManager.Instance.CurrentUser.Username;

            Id = -1;
            //Username = DataManager.Instance.CurrentUser.Username.Hashed;
            Timestamp = DateTime.Now;
            this.loseCriteria = loseCriteria;

            this.frameData = frameData
                             .Select((x, i) =>
                             {
                                 var modified = x;
                                 modified.depth = x.depth * -1000;

                                 modified.mainDirectionCoordinate = CalculateMainDirectionCoordinateForFrame(i, frameData);
                                 //modified.velocity = GetVelocity();
                                 modified.velocity = CalculateVelocityForFrame(i, frameData);

                                 //Debug.Log($"Frame {i}: Depth: {modified.depth}, MainDirection: {modified.mainDirectionCoordinate}, Velocity: {modified.velocity}");

                                 return modified;
                             })
                             .ToList();
            
            MaxDepthInMM = this.frameData.Max(x=> x.depth);
            LLETZ = MaxDepthInMM switch
            {
                < 8 => math.abs(8 - (int)MaxDepthInMM),
                > 10 => math.abs(10 - ((int)MaxDepthInMM + 1)),
                _ => 0
            };
            VolumeInMM = volume*1000;

            SlingOnTimeInSeconds = slingOnTime / 1000;
            ContactTimeInSeconds = contactTime / 1000;
        }
        
        //Constructor for SurgeryLoadFromDB
        public Surgery(IDataReader result)
        {
            Id = result.GetInt16(0);
            Username = result.GetString(1);
            Timestamp = DateTime.ParseExact(result.GetString(2), "dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture);
            MaxDepthInMM = result.GetFloat(3);
            LLETZ = result.GetInt32(4);
            ContactTimeInSeconds = result.GetFloat(5);
            SlingOnTimeInSeconds = result.GetFloat(6);
            VolumeInMM = result.GetFloat(7);
            frameData = ParseTransformData(result.GetString(8)); //TODO implement correctly
            CultureInfo usCultureInfo = new CultureInfo("en-US");
            loseCriteria = FailureChecker.ParseLoseCriteria(result.GetString(9));
        }

        /// <summary>
        /// Prepares the current objects data as a collection of SQL parameters for database insertion.
        /// <para>
        /// - Formats <see cref="CuttingData"/> into a string using the classic C# tuple format: "{Item1,Item2},{Item3,Item4},...".
        /// - Ensures numeric values (<see cref="MaxDepthInMM"/>, <see cref="LLETZ"/>, etc.) are represented with 7 decimal places for consistency.
        /// - Handles date formatting (<see cref="Timestamp"/>) using DE culture ifno, outputting date in "dd.MM.yyyy HH:mm:ss" format.
        /// - Includes additional fields like <see cref="Username"/>, and <see cref="SerializedCancerCutoutString"/>.
        /// - Handles date formatting (<see cref="Timestamp"/>) using DE culture ifno, outputting date in "dd.MM.yyyy HH:mm:ss" format.
        /// - Includes additional fields like <see cref="Username"/>, and <see cref="SerializedCancerCutoutString"/>.
        /// - Returns the complete collection of <see cref="SqliteParameter"/> objects, which are ready to be added to a SQL command.
        /// </para>
        /// </summary>
        public Dictionary<string, object> GetSqlParameters()
        {            
            CultureInfo germanCultureInfo = new CultureInfo("de-DE");
            CultureInfo usCultureInfo = new CultureInfo("en-US");
           
            string serializedFrameData = string.Join(";",frameData.Select(x =>
                $"<{x.timestamp.ToString("F7", usCultureInfo)}," +
                $"{x.position.ToString("F7", usCultureInfo)}," +
                $"{x.rotation.ToString("F7", usCultureInfo)}," +
                $"{x.depth.ToString("F7", usCultureInfo)}," +
                $"{x.mainDirectionCoordinate.ToString("F7", usCultureInfo)}," + 
                $"{x.velocity.ToString("F7", usCultureInfo)}>"));
            
            Dictionary<string, object> parameters = new Dictionary<string, object>
            {
                ["@username"] = Username,
                ["@timestamp"] = Timestamp.ToString("dd.MM.yyyy HH:mm:ss", germanCultureInfo),
                ["@max_depth"] = MaxDepthInMM.ToString("F1", usCultureInfo),
                ["@lletz"] = LLETZ,
                ["@contact_time"] = ContactTimeInSeconds.ToString("F7", usCultureInfo),
                ["@sling_on_time"] = SlingOnTimeInSeconds.ToString("F7", usCultureInfo),
                ["@volume"] = VolumeInMM.ToString("F7", usCultureInfo),
                ["@data"] = serializedFrameData,
                ["@failure_reason"] = string.Join(',', loseCriteria.Select(c => ((int)c)))
            };

            return parameters;
        }

        public static string SQLDepthHeader()
        {
            return
                "username, max_depth, lletz, contact_time, volume, sling_on_time, timestamp, data, meshdata";
        }

        public static string SQLPostQuery()
        {
            return @"
                    INSERT INTO surgery (
                        username, timestamp, max_depth, lletz, contact_time, sling_on_time,
                        volume, data, failure_reason
                    ) VALUES (
                        @username, @timestamp, @max_depth, @lletz, @contact_time,
                        @sling_on_time, @volume, @data, @failure_reason
                    );";
        }
        
        private List<SDFShapes.TransformData> ParseTransformData(string input)
        {
            List<SDFShapes.TransformData> result = new List<SDFShapes.TransformData>();
            string[] entries = input.Split(';');

            foreach (string entry in entries)
            {
                string trimmed = entry.Trim();
                if (string.IsNullOrEmpty(trimmed)) continue;

                // Expecting format: <timestamp,(x,y,z),(x,y,z,w),depth>
                trimmed = trimmed.Trim('<', '>');

                // Split around top-level commas ignoring nested ones
                List<string> parts = SplitTopLevel(trimmed);

                float timestamp = float.Parse(parts[0], CultureInfo.InvariantCulture);
                Vector3 position = ParseVector3(parts[1]);
                Quaternion rotation = ParseQuaternion(parts[2]);
                float depth = float.Parse(parts[3], CultureInfo.InvariantCulture);
                float mainDirectionCoordinate = float.Parse(parts[4], CultureInfo.InvariantCulture);
                float velocity = float.Parse(parts[5], CultureInfo.InvariantCulture);

                SDFShapes.TransformData data = new SDFShapes.TransformData
                {
                    timestamp = timestamp,
                    position = position,
                    rotation = rotation,
                    depth = depth,
                    mainDirectionCoordinate = mainDirectionCoordinate,
                    velocity = velocity
                };

                result.Add(data);
            }

            return result;
        }

        private Vector3 ParseVector3(string s)
        {
            string[] nums = s.Trim('(', ')').Split(',');
            return new Vector3(
                float.Parse(nums[0], CultureInfo.InvariantCulture),
                float.Parse(nums[1], CultureInfo.InvariantCulture),
                float.Parse(nums[2], CultureInfo.InvariantCulture)
            );
        }

        private Quaternion ParseQuaternion(string s)
        {
            string[] nums = s.Trim('(', ')').Split(',');
            return new Quaternion(
                float.Parse(nums[0], CultureInfo.InvariantCulture),
                float.Parse(nums[1], CultureInfo.InvariantCulture),
                float.Parse(nums[2], CultureInfo.InvariantCulture),
                float.Parse(nums[3], CultureInfo.InvariantCulture)
            );
        }
        
        private List<string> SplitTopLevel(string s)
        {
            List<string> result = new List<string>();
            int depth = 0;
            int start = 0;

            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '(') depth++;
                else if (s[i] == ')') depth--;
                else if (s[i] == ',' && depth == 0)
                {
                    result.Add(s.Substring(start, i - start));
                    start = i + 1;
                }
            }

            result.Add(s.Substring(start));
            return result;
        }

    public List<Tuple<float, float>> GetDepthData()
        {
            float initTimeStamp = frameData[0].timestamp;
            return frameData.Select(x => Tuple.Create(x.timestamp - initTimeStamp, x.depth)).ToList();
        }

        public List<Tuple<float, float>> GetVelocityData()
        {
            float initTimeStamp = frameData[0].timestamp;
            return frameData.Select(x => Tuple.Create(x.timestamp - initTimeStamp, x.velocity)).ToList();
        }

        public List<Tuple<float, float>> GetMainDirectionData()
        {
            return frameData.Select(x => Tuple.Create(x.mainDirectionCoordinate, x.depth)).ToList();
        }

        public string GetImagePath()
        {
            string path = Path.Combine(Application.persistentDataPath, "surgeries", $"{Id}");
            return path;
        }

        public string GetFailureReasons()
        {
            string failureReasons = "";
            foreach (FailureChecker.LoseCriteria criteria in loseCriteria)
            {
                failureReasons += (FailureChecker.GetLoseCriteriaAsString(criteria)) + "; ";
            }
            return failureReasons;
        }
        
        private float CalculateMainDirectionCoordinateForFrame(int frameIndex, List<SDFShapes.TransformData> frames)
        {
            if (frames == null || frames.Count == 0 || frameIndex < 0 || frameIndex >= frames.Count || frames.Count < 2)
                return 0f;

            Vector3 entry = frames[0].position;
            Vector3 exit = frames[frames.Count - 1].position;

            Vector3 axis = exit - entry;
            float axisLength = axis.magnitude;
            if (axisLength < 1e-5f)
                return 0f;

            axis.Normalize();

            Vector3 current = frames[frameIndex].position;

            float projected = Vector3.Dot(current - entry, axis);

            return projected * 1000f;
        }

        private float CalculateVelocityForFrame(int index, List<SDFShapes.TransformData> frames)
        {
            if (index <= 0 || index >= frames.Count)
                return 0f;
            
            var prev = frames[index - 1];
            var curr = frames[index];
            
            float deltaTime = curr.timestamp - prev.timestamp;
            if (deltaTime <= 0f) return LastVelocity;
            
            float distance = Vector3.Distance(curr.position, prev.position);
            float velocity = distance / deltaTime * 1000f;
            
            // Moving Average over multiple Frames
            velocityWindow.Enqueue(velocity);
            if (velocityWindow.Count > WindowSize)
                velocityWindow.Dequeue();
            
            // Smoothing
            float smoothed = 0f;
            foreach (var v in velocityWindow)
                smoothed += v;
            smoothed /= velocityWindow.Count;
            
            LastVelocity = Mathf.Lerp(LastVelocity, smoothed, 0.4f);

            return LastVelocity;
        }
    }
}

