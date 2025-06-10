using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using DocumentFormat.OpenXml.Spreadsheet;
using UnityEngine;
using VR_Koni.UserData.Export;
using Mono.Data.Sqlite;
using OfficeOpenXml.Packaging.Ionic.Zlib;
using Unity.Mathematics;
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
        public float SlingOnTime { get; private set; }
        //The ContactTime is defined in milliseconds
        public float ContactTime { get; private set; }
        public float MaxDepthInMM { get; private set; }
        public double VolumeInMM { get; private set; }
        
        private List<SDFShapes.TransformData> frameData = new();
        private List<string> failureReasons = new();

        public List<string> imagePaths = new List<string>();

        public const string SQL_SELECT_HEADER =
            "id, username, timestamp, max_depth, lletz, contact_time, sling_on_time, volume, data, failure_reason";
        
        //Constructor for SurgeryWriteToDB
        public Surgery(List<SDFShapes.TransformData> frameData, float volume, float slingOnTime, float contactTime) 
        {
            Id = -1;
            Username = DataManager.Instance.CurrentUser.Username.Hashed;
            Timestamp = DateTime.Now;
            
          //  foreach (SDFShapes.TransformData frame in frameData)
            //{
          //      this.frameData.Add(new SDFShapes.TransformData(frame.position, frame.rotation,frame.depth*(-1000),frame.timestamp));
           // }
            this.frameData = frameData
                             .Select(x =>
                             {
                                 var modified = x;
                                 modified.depth = x.depth * -1000;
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

            SlingOnTime = slingOnTime;
            ContactTime = contactTime;
        }
        //Constructor for SurgeryLoadFromDB
        public Surgery(IDataReader result)
        {
            Id = result.GetInt16(0);
            Username = result.GetString(1);
            Timestamp = DateTime.ParseExact(result.GetString(2), "dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture);
            MaxDepthInMM = result.GetFloat(3);
            LLETZ = result.GetInt32(4);
            ContactTime = result.GetFloat(5);
            SlingOnTime = result.GetFloat(6);
            VolumeInMM = result.GetFloat(7);
            frameData = ParseTransformData(result.GetString(8)); //TODO implement correctly
            CultureInfo usCultureInfo = new CultureInfo("en-US");
            failureReasons = result.GetString(9).Split(',').ToList();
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
                $"{x.depth.ToString("F7", usCultureInfo)}>"));
            
            Dictionary<string, object> parameters = new Dictionary<string, object>
            {
                ["@username"] = Username,
                ["@timestamp"] = Timestamp.ToString("dd.MM.yyyy HH:mm:ss", germanCultureInfo),
                ["@max_depth"] = MaxDepthInMM.ToString("F7", usCultureInfo),
                ["@lletz"] = LLETZ,
                ["@contact_time"] = ContactTime.ToString("F7", usCultureInfo),
                ["@sling_on_time"] = SlingOnTime.ToString("F7", usCultureInfo),
                ["@volume"] = VolumeInMM.ToString("F7", usCultureInfo),
                ["@data"] = serializedFrameData,
                ["@failure_reason"] = string.Join(',', failureReasons),
            };

            return parameters;
        }

        public List<Tuple<float, float>> FetchCuttingDataFromDB()
        {
            List<Tuple<float, float>> result;
            string data = DataManager.Instance.FetchCuttingData(Id);
            if (string.IsNullOrEmpty(data))
            {
                Debug.LogError($"{nameof(FetchCuttingDataFromDB)}: No cutting data found for Id: {Id}.");
                return new List<Tuple<float, float>>();
            }

            CultureInfo usCultureInfo = new CultureInfo("en-US");
            string[] cuttingData = data.Split(';');
            result = cuttingData.Select(x =>
                                {
                                    string[] split = x.Split(',');
                                    Tuple<float, float> tup = new(float.Parse(split[0].Trim('<'), usCultureInfo),
                                                                  float.Parse(split[1].Trim('>'), usCultureInfo));
                                    return tup;
                                })
                                .ToList();

            return result;
        }



        public string ToCSV(string emoji = null)
        {
            CultureInfo ci = new("en-us");
            return @$"{emoji ?? Username}, {MaxDepthInMM.ToString("F3", ci)}, " +
                   @$"{LLETZ.ToString("F3", ci)}, {ContactTime.ToString("F3", ci)}, " +
                   @$"{VolumeInMM.ToString("F3", ci)}, {SlingOnTime.ToString("F3", ci)}, {Timestamp:yyyy-MM-dd}";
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

        public Row ToExcel(string emoji = null)
        {
            Row row = new();

            row.AppendChild(ExportExcel.AddCellWithText(emoji ?? Username));
            row.AppendChild(ExportExcel.AddCellWithNumber(MaxDepthInMM));
            row.AppendChild(ExportExcel.AddCellWithNumber(LLETZ));
            row.AppendChild(ExportExcel.AddCellWithNumber(ContactTime));
            row.AppendChild(ExportExcel.AddCellWithNumber(VolumeInMM));
            row.AppendChild(ExportExcel.AddCellWithNumber(SlingOnTime));
            row.AppendChild(ExportExcel.AddCellWithDate(Timestamp));

            return row;
        }
        private List<SDFShapes.TransformData> ParseTransformData(string input){
            var result = new List<SDFShapes.TransformData>();
            var entries = input.Split(';');

            foreach (var entry in entries)
            {
                var trimmed = entry.Trim();
                if (string.IsNullOrEmpty(trimmed)) continue;

                // Expecting format: <timestamp,(x,y,z),(x,y,z,w),depth>
                trimmed = trimmed.Trim('<', '>');

                // Split around top-level commas ignoring nested ones
                var parts = SplitTopLevel(trimmed);

                float timestamp = float.Parse(parts[0], CultureInfo.InvariantCulture);
                Vector3 position = ParseVector3(parts[1]);
                Quaternion rotation = ParseQuaternion(parts[2]);
                float depth = float.Parse(parts[3], CultureInfo.InvariantCulture);

                var data = new SDFShapes.TransformData
                {
                    timestamp = timestamp,
                    position = position,
                    rotation = rotation,
                    depth = depth
                };

                result.Add(data);
            }

        return result;
    }

    private Vector3 ParseVector3(string s)
    {
        var nums = s.Trim('(', ')').Split(',');
        return new Vector3(
            float.Parse(nums[0], CultureInfo.InvariantCulture),
            float.Parse(nums[1], CultureInfo.InvariantCulture),
            float.Parse(nums[2], CultureInfo.InvariantCulture)
        );
    }

    private Quaternion ParseQuaternion(string s)
    {
        var nums = s.Trim('(', ')').Split(',');
        return new Quaternion(
            float.Parse(nums[0], CultureInfo.InvariantCulture),
            float.Parse(nums[1], CultureInfo.InvariantCulture),
            float.Parse(nums[2], CultureInfo.InvariantCulture),
            float.Parse(nums[3], CultureInfo.InvariantCulture)
        );
    }
    private List<string> SplitTopLevel(string s)
    {
        var result = new List<string>();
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
    }
}
