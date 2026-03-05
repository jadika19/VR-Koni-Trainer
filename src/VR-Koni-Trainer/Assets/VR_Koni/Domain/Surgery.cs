using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;

namespace VR_Koni.Domain
{
    [Serializable]
    public class Surgery
    {
        public int      Id                   { get; set; }
        public string   Username             { get; set; }
        public DateTime Timestamp            { get; private set; }
        public int      LLETZ                { get; private set; }
        public float    SlingOnTimeInSeconds { get; private set; }
        public float    ContactTimeInSeconds { get; private set; }
        public float    MaxDepthInMm         { get; private set; }
        public double   VolumeInMm           { get; private set; }
        public int      FindingID            { get; private set; }

        public List<SurgeryFrame>     SurgeryFrame;
        private List<LoseCriteria> loseCriteria;

        public Vector3    KoniPosition { get; private set; }
        public Quaternion KoniRotation { get; private set; }
        public Vector3    KoniScale    { get; private set; }

        public const string SQL_SELECT_HEADER =
            "id, username, Timestamp, max_depth, lletz, contact_time, sling_on_time, " +
            "volume, data, failure_reason, koni_transform, finding_id";

        private const int    WINDOW_SIZE        = 8;
        private const float  THOUSANDFLOAT     = 1000f;
        private const int    THOUSAND          = 1000;
        private const float  VELOCITY_SMOOTHING = 0.4f;
        private const float  DIRECTION_EPSILON = 1e-5f;
        private const string FLOAT_FORMAT      = "F7";
        private const string MAX_DEPTH_FORMAT  = "F1";
        private const string TIMESTAMP_FORMAT  = "dd.MM.yyyy HH:mm:ss";

        private readonly Queue<float> velocityWindow = new();
        private float lastVelocity;

        /// <summary>
        /// Constructor for recording a new surgery.
        /// All context values previously read from DataManager are now explicit parameters.
        /// </summary>
        public Surgery(
            List<SurgeryFrame>    surgeryFrame,
            float              volume,
            float              slingOnTime,
            float              contactTime,
            List<LoseCriteria> loseCriteria,
            string             username,
            int                findingId,
            int                idealDepthMin,
            int                idealDepthMax,
            Vector3            koniPosition = default,
            Quaternion         koniRotation = default)
        {
            Username      = username;
            Id            = -1;
            Timestamp     = DateTime.Now;
            FindingID     = findingId;
            this.loseCriteria = loseCriteria;

            SurgeryFrame = surgeryFrame
                .Select((x, i) =>
                {
                    SurgeryFrame f = x;
                    f.Depth                   = x.Depth * -THOUSAND;
                    f.MainDirectionCoordinate = CalculateMainDirection(i, surgeryFrame);
                    f.Velocity                = CalculateVelocity(i, surgeryFrame);
                    return f;
                })
                .ToList();

            MaxDepthInMm = SurgeryFrame.Any()
                ? SurgeryFrame.Max(f => f.Depth * -THOUSANDFLOAT)
                : 0f;

            LLETZ = MaxDepthInMm switch
            {
                var d when d < idealDepthMin => math.abs(idealDepthMin - (int)MaxDepthInMm),
                var d when d > idealDepthMax => math.abs(idealDepthMax - ((int)MaxDepthInMm + 1)),
                _                              => 0
            };

            VolumeInMm           = volume      * THOUSAND;
            SlingOnTimeInSeconds = slingOnTime / THOUSAND;
            ContactTimeInSeconds = contactTime / THOUSAND;
            KoniPosition         = koniPosition;
            KoniRotation         = koniRotation;
            KoniScale            = new Vector3(5, 5, 5);
        }

        /// <summary>Constructor used when loading a row from the database.</summary>
        public Surgery(IDataReader result)
        {
            Id                   = result.GetInt16(0);
            Username             = result.GetString(1);
            Timestamp            = DateTime.ParseExact(result.GetString(2), TIMESTAMP_FORMAT, CultureInfo.InvariantCulture);
            MaxDepthInMm         = result.GetFloat(3);
            LLETZ                = result.GetInt32(4);
            ContactTimeInSeconds = result.GetFloat(5);
            SlingOnTimeInSeconds = result.GetFloat(6);
            VolumeInMm           = result.GetFloat(7);
            SurgeryFrame            = ParseSurgeryFrame(result.GetString(8));
            loseCriteria         = ParseLoseCriteria(result.GetString(9));
            string[] parts       = result.GetString(10).Split(';');
            KoniPosition         = ParseVector3(parts[0]);
            KoniRotation         = ParseQuaternion(parts[1]);
            KoniScale            = new Vector3(5, 5, 5);
            FindingID            = result.GetInt16(11);
        }

        // --- public helpers ---

        /// <summary>True when the surgery had no failure criteria.</summary>
        public bool IsSuccess => loseCriteria.Count == 0;

        /// <summary>
        /// Returns raw failure criterion enum names joined by "; ".
        /// Localization is handled by presenters via FailureChecker.GetLoseCriteriaAsString().
        /// Returns empty string on success — compatible with existing IsNullOrEmpty checks.
        /// </summary>
        public string GetFailureReasons()
        {
            if (loseCriteria.Count == 0) return "";
            return string.Join("; ", loseCriteria.Select(c => c.ToString()));
        }

        public static List<LoseCriteria> ParseLoseCriteria(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return new List<LoseCriteria>();
            return input.Split(',').Select(s => (LoseCriteria)int.Parse(s)).ToList();
        }

        public List<Tuple<float, float>> GetDepthData()
        {
            if (SurgeryFrame == null || SurgeryFrame.Count == 0) return new List<Tuple<float, float>>();
            float t0 = SurgeryFrame[0].Timestamp;
            return SurgeryFrame.Select(x => Tuple.Create(x.Timestamp - t0, x.Depth)).ToList();
        }

        public List<Tuple<float, float>> GetVelocityData()
        {
            if (SurgeryFrame == null || SurgeryFrame.Count == 0) return new List<Tuple<float, float>>();
            float t0 = SurgeryFrame[0].Timestamp;
            return SurgeryFrame.Select(x => Tuple.Create(x.Timestamp - t0, x.Velocity)).ToList();
        }

        public List<Tuple<float, float>> GetMainDirectionData() =>
            SurgeryFrame.Select(x => Tuple.Create(x.MainDirectionCoordinate, x.Depth)).ToList();

        public string GetImagePath() =>
            Path.Combine(Application.persistentDataPath, "surgeries", $"{Id}");

        public Dictionary<string, object> GetSqlParameters()
        {
            CultureInfo us = CultureInfo.InvariantCulture;
            CultureInfo de = new CultureInfo("de-DE");

            string frames = string.Join(";", SurgeryFrame.Select(x =>
                $"<{x.Timestamp.ToString(FLOAT_FORMAT, us)}," +
                $"{x.Position.ToString(FLOAT_FORMAT, us)}," +
                $"{x.Rotation.ToString(FLOAT_FORMAT, us)}," +
                $"{x.Depth.ToString(FLOAT_FORMAT, us)}," +
                $"{x.MainDirectionCoordinate.ToString(FLOAT_FORMAT, us)}," +
                $"{x.Velocity.ToString(FLOAT_FORMAT, us)}>"));

            string koni =
                $"{KoniPosition.ToString(FLOAT_FORMAT, us)};" +
                $"{KoniRotation.ToString(FLOAT_FORMAT, us)};" +
                $"{KoniScale.ToString(FLOAT_FORMAT, us)}";

            return new Dictionary<string, object>
            {
                ["@username"]       = Username,
                ["@Timestamp"]      = Timestamp.ToString(TIMESTAMP_FORMAT, de),
                ["@max_depth"]      = MaxDepthInMm.ToString(MAX_DEPTH_FORMAT, us),
                ["@lletz"]          = LLETZ,
                ["@contact_time"]   = ContactTimeInSeconds.ToString(FLOAT_FORMAT, us),
                ["@sling_on_time"]  = SlingOnTimeInSeconds.ToString(FLOAT_FORMAT, us),
                ["@volume"]         = VolumeInMm.ToString(FLOAT_FORMAT, us),
                ["@data"]           = frames,
                ["@failure_reason"] = string.Join(',', loseCriteria.Select(c => (int)c)),
                ["@finding_id"]     = FindingID,
                ["@koni_transform"] = koni
            };
        }

        public static string SqlPostQuery() => @"
            INSERT INTO surgery (
                username, Timestamp, max_depth, lletz, contact_time, sling_on_time,
                volume, data, failure_reason, finding_id, koni_transform
            ) VALUES (
                @username, @Timestamp, @max_depth, @lletz, @contact_time,
                @sling_on_time, @volume, @data, @failure_reason, @finding_id, @koni_transform
            );";

        // --- private parsing ---

        private List<SurgeryFrame> ParseSurgeryFrame(string input)
        {
            List<SurgeryFrame> list = new List<SurgeryFrame>();
            foreach (string entry in input.Split(';'))
            {
                string t = entry.Trim().Trim('<', '>');
                if (string.IsNullOrEmpty(t)) continue;
                List<string> p = SplitTopLevel(t);
                list.Add(new SurgeryFrame
                {
                    Timestamp               = float.Parse(p[0], CultureInfo.InvariantCulture),
                    Position                = ParseVector3(p[1]),
                    Rotation                = ParseQuaternion(p[2]),
                    Depth                   = float.Parse(p[3], CultureInfo.InvariantCulture),
                    MainDirectionCoordinate = float.Parse(p[4], CultureInfo.InvariantCulture),
                    Velocity                = float.Parse(p[5], CultureInfo.InvariantCulture)
                });
            }
            return list;
        }

        private static Vector3 ParseVector3(string s)
        {
            string[] n = s.Trim('(', ')').Split(',');
            return new Vector3(
                float.Parse(n[0], CultureInfo.InvariantCulture),
                float.Parse(n[1], CultureInfo.InvariantCulture),
                float.Parse(n[2], CultureInfo.InvariantCulture));
        }

        private static Quaternion ParseQuaternion(string s)
        {
            string[] n = s.Trim('(', ')').Split(',');
            return new Quaternion(
                float.Parse(n[0], CultureInfo.InvariantCulture),
                float.Parse(n[1], CultureInfo.InvariantCulture),
                float.Parse(n[2], CultureInfo.InvariantCulture),
                float.Parse(n[3], CultureInfo.InvariantCulture));
        }

        private static List<string> SplitTopLevel(string s)
        {
            List<string> result = new List<string>();
            int depth = 0, start = 0;
            for (int i = 0; i < s.Length; i++)
            {
                if      (s[i] == '(') depth++;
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

        private float CalculateMainDirection(int index, List<SurgeryFrame> frames)
        {
            if (frames == null || frames.Count < 2 || index < 0 || index >= frames.Count)
                return 0f;
            Vector3 axis = frames[^1].Position - frames[0].Position;
            if (axis.magnitude < DIRECTION_EPSILON) return 0f;
            axis.Normalize();
            return Vector3.Dot(frames[index].Position - frames[0].Position, axis) * THOUSANDFLOAT;
        }

        private float CalculateVelocity(int index, List<SurgeryFrame> frames)
        {
            if (index <= 0 || index >= frames.Count) return 0f;
            float dt = frames[index].Timestamp - frames[index - 1].Timestamp;
            if (dt <= 0f) return lastVelocity;
            float v = Vector3.Distance(frames[index].Position, frames[index - 1].Position)
                      / dt * THOUSANDFLOAT;
            velocityWindow.Enqueue(v);
            if (velocityWindow.Count > WINDOW_SIZE) velocityWindow.Dequeue();
            float avg = velocityWindow.Sum() / velocityWindow.Count;
            lastVelocity = Mathf.Lerp(lastVelocity, avg, VELOCITY_SMOOTHING);
            return lastVelocity;
        }
    }
}
