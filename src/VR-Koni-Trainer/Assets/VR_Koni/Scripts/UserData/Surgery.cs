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
    /// Stores depth, velocity, timestamps, volume of tissue removed, and failure criteria.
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
        public int FindingID {get; private set;}
        // Internal data for velocity calculation
        private readonly Queue<float> velocityWindow = new Queue<float>();
        private float LastVelocity = 0f;
        
        // Constants
        private const int WindowSize = 8;
        // private const int LLETZ_MIN_DEPTH = 8;
        // private const int LLETZ_MAX_DEPTH = 10;
        private const float THOUSANDFLOAT = 1000f;
        private const int THOUSAND = 1000;
        private const float VELOCITY_SMOOTHING_FACTOR = 0.4f;
        private const float DIRECTION_EPSILON = 1e-5f;
        private const string FLOAT_FORMAT = "F7";
        private const string MAX_DEPTH_FORMAT = "F1";
        private const string TIMESTAMP_FORMAT = "dd.MM.yyyy HH:mm:ss";
        
        public List<SDFShapes.TransformData> frameData = new();
        private List<FailureChecker.LoseCriteria> loseCriteria = new();

        public Vector3 KoniPosition {get; private set;}
        public Quaternion KoniRotation {get; private set;}
        public Vector3 KoniScale {get; private set;}

        public const string SQL_SELECT_HEADER =
            "id, username, timestamp, max_depth, lletz, contact_time, sling_on_time, volume, data, failure_reason, koni_transform, finding_id";
        
        /// <summary>
        /// Constructor used when writing a new Surgery to the DB
        /// Initializes frame data, calculates MaxDepth, LLETZ, velocity, and main direction per frame.
        /// </summary>
        /// <param name="frameData">List of TransformData for each frame in the surgery</param>
        /// <param name="volume">The volume of tissue removed</param>
        /// <param name="slingOnTime">Time the sling was on in milliseconds</param>
        /// <param name="contactTime">Contact time in milliseconds</param>
        /// <param name="loseCriteria">List of failure criteria applicable for this surgery attempt</param>
        public Surgery(List<SDFShapes.TransformData> frameData, float volume, float slingOnTime, float contactTime, List<FailureChecker.LoseCriteria> loseCriteria, Transform koniTransform = null, int findingid = -1) 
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
                                 modified.depth = x.depth * -THOUSAND;

                                 modified.mainDirectionCoordinate = CalculateMainDirectionCoordinateForFrame(i, frameData);
                                 modified.velocity = CalculateVelocityForFrame(i, frameData);

                                 return modified;
                             })
                             .ToList();
            
            MaxDepthInMM = frameData.Any() ? frameData.Max(f => f.depth * -THOUSANDFLOAT) : 0f;

            int minDepth = DataManager.Instance.selectedPatient.IdealCuttingDepth.x;
            int maxDepth = DataManager.Instance.selectedPatient.IdealCuttingDepth.y;
            
            LLETZ = MaxDepthInMM switch
            {
                float d when d < minDepth => math.abs(minDepth - (int)MaxDepthInMM),
                float d when d > maxDepth => math.abs(maxDepth - ((int)MaxDepthInMM + 1)),
                _ => 0
            };
            VolumeInMM = volume*THOUSAND;

            SlingOnTimeInSeconds = slingOnTime / THOUSAND;
            ContactTimeInSeconds = contactTime / THOUSAND;

            if (koniTransform is not null)
            {
                KoniPosition = koniTransform.position;
                KoniRotation = koniTransform.rotation;
            }

            KoniScale = new Vector3(5, 5, 5);

            FindingID = findingid == -1 ? DataManager.Instance.selectedPatient.ID : findingid;
        }
        
        //Constructor for SurgeryLoadFromDB
        /// <summary>
        /// Constructor used when loading Surgery data from the database
        /// Parses frame data, timestamps, LLETZ, depth, and failure reasons
        /// </summary>
        /// <param name="result">IDataReader containing a row from the surgery table</param>
        public Surgery(IDataReader result)
        {
            Id = result.GetInt16(0);
            Username = result.GetString(1);
            Timestamp = DateTime.ParseExact(result.GetString(2), TIMESTAMP_FORMAT, CultureInfo.InvariantCulture);
            MaxDepthInMM = result.GetFloat(3);
            LLETZ = result.GetInt32(4);
            ContactTimeInSeconds = result.GetFloat(5);
            SlingOnTimeInSeconds = result.GetFloat(6);
            VolumeInMM = result.GetFloat(7);
            frameData = ParseTransformData(result.GetString(8));
            loseCriteria = FailureChecker.ParseLoseCriteria(result.GetString(9));

            string[] parts = result.GetString(10).Split(';');
            KoniPosition = ParseVector3(parts[0]);
            KoniRotation = ParseQuaternion(parts[1]);
            KoniScale = new Vector3(5, 5, 5);
            FindingID = result.GetInt16(11);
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
                $"<{x.timestamp.ToString(FLOAT_FORMAT, usCultureInfo)}," +
                $"{x.position.ToString(FLOAT_FORMAT, usCultureInfo)}," +
                $"{x.rotation.ToString(FLOAT_FORMAT, usCultureInfo)}," +
                $"{x.depth.ToString(FLOAT_FORMAT, usCultureInfo)}," +
                $"{x.mainDirectionCoordinate.ToString(FLOAT_FORMAT, usCultureInfo)}," + 
                $"{x.velocity.ToString(FLOAT_FORMAT, usCultureInfo)}>"));

            string serializedKoniTransform =
                $"{KoniPosition.ToString(FLOAT_FORMAT, usCultureInfo)};"+
                $"{KoniRotation.ToString(FLOAT_FORMAT, usCultureInfo)};"+
                $"{KoniScale.ToString(FLOAT_FORMAT, usCultureInfo)}";
            
            Dictionary<string, object> parameters = new Dictionary<string, object>
            {
                ["@username"] = Username,
                ["@timestamp"] = Timestamp.ToString(TIMESTAMP_FORMAT, germanCultureInfo),
                ["@max_depth"] = MaxDepthInMM.ToString(MAX_DEPTH_FORMAT, usCultureInfo),
                ["@lletz"] = LLETZ,
                ["@contact_time"] = ContactTimeInSeconds.ToString(FLOAT_FORMAT, usCultureInfo),
                ["@sling_on_time"] = SlingOnTimeInSeconds.ToString(FLOAT_FORMAT, usCultureInfo),
                ["@volume"] = VolumeInMM.ToString(FLOAT_FORMAT, usCultureInfo),
                ["@data"] = serializedFrameData,
                ["@failure_reason"] = string.Join(',', loseCriteria.Select(c => ((int)c))),
                ["@finding_id"] = DataManager.Instance.selectedPatient.ID,
                ["@koni_transform"] = serializedKoniTransform,
            };

            return parameters;
        }

        /// <summary>
        /// Returns a SQL insert query string for the surgery table
        /// </summary>
        /// <returns>SQL insert query string</returns>
        public static string SQLPostQuery()
        {
            return @"
                    INSERT INTO surgery (
                        username, timestamp, max_depth, lletz, contact_time, sling_on_time,
                        volume, data, failure_reason, finding_id, koni_transform
                    ) VALUES (
                        @username, @timestamp, @max_depth, @lletz, @contact_time,
                        @sling_on_time, @volume, @data, @failure_reason, @finding_id, @koni_transform
                    );";
        }
        
        /// <summary>
        /// Parses the serialized frame data string from the database into a list of TransformData.
        /// </summary>
        /// <param name="input">Serialized frame data string</param>
        /// <returns>List of TransformData objects</returns>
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

        /// <summary>
        /// Parses a string "(x,y,z)" into a Unity Vector3
        /// </summary>
        /// <param name="s">String representation of a vector</param>
        /// <returns>Vector3 object</returns>
        private Vector3 ParseVector3(string s)
        {
            string[] nums = s.Trim('(', ')').Split(',');
            return new Vector3(
                float.Parse(nums[0], CultureInfo.InvariantCulture),
                float.Parse(nums[1], CultureInfo.InvariantCulture),
                float.Parse(nums[2], CultureInfo.InvariantCulture)
            );
        }

        /// <summary>
        /// Parses a string "(x,y,z,w)" into a Unity Quaternion
        /// </summary>
        /// <param name="s">String representation of a quaternion</param>
        /// <returns>Quaternion object</returns>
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
        
        /// <summary>
        /// Splits a comma-separated string at top-level commas, ignoring commas inside parentheses
        /// </summary>
        /// <param name="s">Input String</param>
        /// <returns>List of top-level substrings</returns>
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

        /// <summary>
        /// Returns a list of depth values relative to the first frame timestamp
        /// </summary>
        /// <returns>List of (relativeTime, depth) tuples</returns>
        public List<Tuple<float, float>> GetDepthData()
        {
            if (frameData == null || frameData.Count == 0)
                return new List<Tuple<float, float>>();
            
            float initTimeStamp = frameData[0].timestamp;
            return frameData.Select(x => Tuple.Create(x.timestamp - initTimeStamp, x.depth)).ToList();
        }

        /// <summary>
        /// Returns a list of velocity values relative to the first frame timestamp
        /// </summary>
        /// <returns>List of (relativeTime, velocity) tuples</returns>
        public List<Tuple<float, float>> GetVelocityData()
        {
            if (frameData == null || frameData.Count == 0)
                return new List<Tuple<float, float>>();
            
            float initTimeStamp = frameData[0].timestamp;
            return frameData.Select(x => Tuple.Create(x.timestamp - initTimeStamp, x.velocity)).ToList();
        }

        /// <summary>
        /// Returns a list of main direction coordinates paired with depth
        /// </summary>
        /// <returns>List of (mainDirection, depth) tuples</returns>
        public List<Tuple<float, float>> GetMainDirectionData()
        {
            return frameData.Select(x => Tuple.Create(x.mainDirectionCoordinate, x.depth)).ToList();
        }

        /// <summary>
        /// Returns the file path where images related to this surgery are stored
        /// </summary>
        /// <returns>File path string</returns>
        public string GetImagePath()
        {
            string path = Path.Combine(Application.persistentDataPath, "surgeries", $"{Id}");
            return path;
        }

        /// <summary>
        /// Returns a human-readable string of failure reasons encountered during surgery
        /// </summary>
        /// <returns>Semicolon-separated failure reason string</returns>
        public string GetFailureReasons()
        {
            string failureReasons = "";
            foreach (FailureChecker.LoseCriteria criteria in loseCriteria)
            {
                failureReasons += (FailureChecker.GetLoseCriteriaAsString(criteria)) + "; ";
            }
            return failureReasons;
        }
        
        /// <summary>
        /// Calculates the main direction coordinate for a given frame along the tool axis
        /// </summary>
        /// <param name="frameIndex">Index of the frame to calculate</param>
        /// <param name="frames">List of frames to use for calculation</param>
        /// <returns>Projected coordinate along the main axis (scaled)</returns>
        private float CalculateMainDirectionCoordinateForFrame(int frameIndex, List<SDFShapes.TransformData> frames)
        {
            if (frames == null || frames.Count == 0 || frameIndex < 0 || frameIndex >= frames.Count || frames.Count < 2)
                return 0f;

            Vector3 entry = frames[0].position;
            Vector3 exit = frames[frames.Count - 1].position;

            Vector3 axis = exit - entry;
            float axisLength = axis.magnitude;
            if (axisLength < DIRECTION_EPSILON)
                return 0f;

            axis.Normalize();

            Vector3 current = frames[frameIndex].position;

            float projected = Vector3.Dot(current - entry, axis);

            return projected * THOUSANDFLOAT;
        }

        /// <summary>
        /// Calculates the velocity for a given frame using a moving average of previous frames
        /// </summary>
        /// <param name="index">Index of the frame to calculate velocity for</param>
        /// <param name="frames">List of frames to use</param>
        /// <returns>Smoothed velocity value</returns>
        private float CalculateVelocityForFrame(int index, List<SDFShapes.TransformData> frames)
        {
            if (index <= 0 || index >= frames.Count)
                return 0f;
            
            var prev = frames[index - 1];
            var curr = frames[index];
            
            float deltaTime = curr.timestamp - prev.timestamp;
            if (deltaTime <= 0f) return LastVelocity;
            
            float distance = Vector3.Distance(curr.position, prev.position);
            float velocity = distance / deltaTime * THOUSANDFLOAT;
            
            // Moving Average over multiple Frames
            velocityWindow.Enqueue(velocity);
            if (velocityWindow.Count > WindowSize)
                velocityWindow.Dequeue();
            
            // Smoothing
            float smoothed = 0f;
            foreach (var v in velocityWindow)
                smoothed += v;
            smoothed /= velocityWindow.Count;
            
            LastVelocity = Mathf.Lerp(LastVelocity, smoothed, VELOCITY_SMOOTHING_FACTOR);

            return LastVelocity;
        }
    }
}

