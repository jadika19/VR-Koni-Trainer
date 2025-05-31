using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text;
using System.Linq;
using System.Runtime.Serialization.Formatters.Binary;
using DocumentFormat.OpenXml.Spreadsheet;
using JetBrains.Annotations;
using Unity.Mathematics;
using UnityEngine;
using VR_Koni.UserData.Export;
using Mono.Data.Sqlite;
using VR_Koni.Graph;
using VR_Koni.OperationRoom;
using System.Text.Json.Nodes;
using System.Text.Json;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Wordprocessing;

namespace VR_Koni.UserData
{
    /// <summary>
    /// Class <c>Surgery</c> models a training attempt (regarding of it was successful or a failure) of a certain User.
    /// </summary>
    [Serializable]
    public class Surgery
    {
        public int Id { get; set; }

        [CanBeNull]
        public string Username { get; set; }
        public DateTime Timestamp { get; }
        public int LLETZ { get; }
        public float SlingOnTime { get; }
        public float ContactTime { get; }
        /// <summary>
        /// Depth in millimeters
        /// </summary>
        public float MaxDepthInMM { get; }
        /// <summary>
        /// Depth in meters
        /// </summary>
        public float MaxDepth { get; }
        public double Volume { get; }
        // public bool NeedsUpdate { get; set; }
        public bool SurgeryFailed { get; set; }

        // (Unity) timestamp , depth in mm
        [Obsolete("Use SurgeryFrameData instead")]
        public List<Tuple<float, float>> CuttingData { get; set; } = new();
        #region SurgeryRecording
        private bool surgeryRecordingLoaded = false;
        public List<SurgeryFrameData> SurgeryFrameData
        {
            get
            {
                if (!surgeryRecordingLoaded)
                {
                    LoadSurgeryRecording();
                }
                return surgeryFrameData;
            }
            set => surgeryFrameData = value;
        }
        public SurgeryRecording SurgeryRecording
        {
            get
            {
                if (!surgeryRecordingLoaded)
                {
                    LoadSurgeryRecording();
                }
                return surgeryRecording;
            }
            set => surgeryRecording = value;
        }
        public List<string> FailureReasons
        {
            get
            {
                if (!surgeryRecordingLoaded)
                {
                    LoadSurgeryRecording();
                }
                return failureReasons;
            }
            set => failureReasons = value;
        }

        private List<SurgeryFrameData> surgeryFrameData = new();
        private SurgeryRecording surgeryRecording;
        private List<string> failureReasons = new();
        #endregion
        public ICollection<string> ImagePaths = new List<string>();
        public const string SQL_SELECT_HEADER = "id, username, timestamp, max_depth, lletz, contact_time, sling_on_time, volume, data, failure_reason";



        /// <summary>
        /// Constructor of the class Surgery, could either be used manual or by creating an instance from the DB.
        /// </summary>
        /// <param name="id">ID of the Surgery, set when inserting into DB.
        /// If created manually, use the default argument.</param>
        /// <param name="username">username of the Users that's responsible for the Surgery.
        ///     This should be set when assigning an Surgery to an User and could be used to write LINQ-Queries.
        ///     If the User doesn't exists at the moment of creation, use the default argument.</param>
        /// <param name="depthInMM"></param>
        /// <param name="lletz"></param>
        /// <param name="contactTime"></param>
        /// <param name="volume"></param>
        /// <param name="slingOnTime"></param>
        /// <param name="timestamp"></param>
        /// <param name="serializedGameObject">The Gameobject representing the Cancer Cutout of that surgery</param>
        /// 
        //id, username, timestamp, depth, lletz, contacttime, sling_on_time, volume, data, failureReasons
        public Surgery(
                       string username,
                       DateTime timestamp,
                       float depthInMM,
                       int lletz,
                       float contactTime,
                       float slingOnTime,
                       float volume,
                       string data,
                       string failureReasons,
                       int id = -1
                      )
        {
            Id = id;
            Username = username;
            Timestamp = timestamp;
            MaxDepthInMM = depthInMM;
            MaxDepth = MaxDepthInMM / 1000f;
            LLETZ = lletz;
            ContactTime = contactTime;
            SlingOnTime = slingOnTime;
            Volume = volume;

            CultureInfo usCultureInfo = new CultureInfo("en-US");
            string[] cuttingData = data.Split(';');
            CuttingData = cuttingData.Select(x =>
            {
                string[] split = x.Split(',');
                Tuple<float, float> tup = new(float.Parse(split[0].Trim('<'), usCultureInfo), float.Parse(split[1].Trim('>'), usCultureInfo));
                return tup;
            }).ToList();

            FailureReasons = failureReasons.Split(',').ToList();
        }
        public Surgery(User user, SurgeryRecording recording, params string[] imagePaths) // imagePath is empty so that we dont have to adjust the current codebase
        {
            surgeryRecordingLoaded = true;
            SurgeryRecording = recording;
            Id = -1;
            if (user == null)
            {
                Username = "TESTING";
            }
            else
            {
                Username = user.Username.Hashed;
            }
            MaxDepth = recording.DeepestCut;
            MaxDepthInMM = MaxDepth * 1000f;
            SlingOnTime = recording.SurgeryTime;
            Volume = recording.Volume;
            if (recording.FrameData.First() != null && recording.FrameData.Last() != null)
            {
                ContactTime = (recording.FrameData.Last().Timestamp - recording.FrameData.First().Timestamp) / 1000f;
            }
            else
            {
                ContactTime = 0f;
            }

            Timestamp = DateTime.Now;
            Debug.Log("Starting conversion to CuttingData");
            SurgeryFrameData = new(recording.FrameData);
            CuttingData = SurgeryFrameData.Select(x => new Tuple<float, float>(x.Timestamp, x.CutDepth)).ToList();
            foreach (string path in imagePaths)
            {
                ImagePaths.Add(path);
            }

            LLETZ = MaxDepthInMM switch
            {
                < 8 => math.abs(8 - (int)MaxDepthInMM),
                > 10 => math.abs(10 - ((int)MaxDepthInMM + 1)),
                _ => 1
            };
        }

        public Surgery(IDataReader result) {
            Id = result.GetInt16(0);
            Username = result.GetString(1);
            Timestamp = DateTime.ParseExact(result.GetString(2), "dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture);
            MaxDepthInMM = result.GetFloat(3);
            MaxDepth = MaxDepthInMM / 1000f;
            LLETZ = result.GetInt32(4);
            ContactTime = result.GetFloat(5);
            SlingOnTime = result.GetFloat(6);
            Volume = result.GetFloat(7);
            
            CultureInfo usCultureInfo = new CultureInfo("en-US");
            string[] cuttingData = result.GetString(8).Split(';');
            CuttingData = cuttingData.Select(x =>
            {
                string[] split = x.Split(',');
                Tuple<float, float> tup = new(float.Parse(split[0].Trim('<'), usCultureInfo), float.Parse(split[1].Trim('>'), usCultureInfo));
                return tup;
            }).ToList();

            FailureReasons = result.GetString(9).Split(',').ToList();
        }


        private void LoadSurgeryRecording()
        {
            if (surgeryRecordingLoaded) return;
            SurgeryRecording = DataManager.Instance.LoadSurgeryRecordingFromDisc(Id);
            if (SurgeryRecording == null) return;
            SurgeryFrameData = SurgeryRecording.FrameData;
            FailureReasons = SurgeryRecording.GetFailureReasonsAsString();


            surgeryRecordingLoaded = true;
        }


        /// <summary>
        /// Prepares the current objects data as a collection of SQL parameters for database insertion.
        /// <para>
        /// - Formats <see cref="CuttingData"/> into a string using the classic C# tuple format: "{Item1,Item2},{Item3,Item4},...".
        /// - Ensures numeric values (<see cref="MaxDepthInMM"/>, <see cref="LLETZ"/>, etc.) are represented with 7 decimal places for consistency.
        /// - Handles date formatting (<see cref="Timestamp"/>) using DE culture ifno, outputting date in "dd.MM.yyyy HH:mm:ss" format.
        /// - Includes additional fields like <see cref="Username"/>, and <see cref="SerializedCancerCutoutString"/>.
        /// - Returns the complete collection of <see cref="SqliteParameter"/> objects, which are ready to be added to a SQL command.
        /// </para>
        /// </summary>
        public ICollection<IDbDataParameter> GetSqlParameters()
        {
            ICollection<IDbDataParameter> parameters = new List<IDbDataParameter>();

            CultureInfo germanCultureInfo = new CultureInfo("de-DE");
            CultureInfo usCultureInfo = new CultureInfo("en-US");

            parameters.Add(new SqliteParameter("@username", Username));
            parameters.Add(new SqliteParameter("@timestamp", Timestamp.ToString("dd.MM.yyyy HH:mm:ss", germanCultureInfo)));
            parameters.Add(new SqliteParameter("@max_depth", MaxDepthInMM.ToString("F7", usCultureInfo)));
            parameters.Add(new SqliteParameter("@lletz", LLETZ));
            parameters.Add(new SqliteParameter("@contact_time", ContactTime.ToString("F7", usCultureInfo)));
            parameters.Add(new SqliteParameter("@sling_on_time", SlingOnTime.ToString("F7", usCultureInfo)));
            parameters.Add(new SqliteParameter("@volume", Volume.ToString("F7", usCultureInfo)));

            //use the classic c# tuple formatting "<x1,y1>,<x2,y2>,..." 
            string formattedCuttingData = string.Join(";", CuttingData.Select(tuple => $"<{tuple.Item1.ToString("F7", usCultureInfo)},{tuple.Item2.ToString("F7", usCultureInfo)}>"));
            parameters.Add(new SqliteParameter("@data", formattedCuttingData));
            parameters.Add(new SqliteParameter("@failure_reason", string.Join(',', failureReasons)));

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
                Tuple<float, float> tup = new(float.Parse(split[0].Trim('<'), usCultureInfo), float.Parse(split[1].Trim('>'), usCultureInfo));
                return tup;
            }).ToList();

            return result;
        }



        public string ToCSV(string emoji = null)
        {
            CultureInfo ci = new("en-us");
            return @$"{emoji ?? Username}, {MaxDepthInMM.ToString("F3", ci)}, " +
                   @$"{LLETZ.ToString("F3", ci)}, {ContactTime.ToString("F3", ci)}, " +
                   @$"{Volume.ToString("F3", ci)}, {SlingOnTime.ToString("F3", ci)}, {Timestamp:yyyy-MM-dd}";
        }

        public static string SQLDepthHeader()
        {
            return
                "username, max_depth, lletz, contact_time, volume, sling_on_time, timestamp, data, meshdata";
        }

        public Row ToExcel(string emoji = null)
        {
            Row row = new();

            row.AppendChild(ExportExcel.AddCellWithText(emoji ?? Username));
            row.AppendChild(ExportExcel.AddCellWithNumber(MaxDepthInMM));
            row.AppendChild(ExportExcel.AddCellWithNumber(LLETZ));
            row.AppendChild(ExportExcel.AddCellWithNumber(ContactTime));
            row.AppendChild(ExportExcel.AddCellWithNumber(Volume));
            row.AppendChild(ExportExcel.AddCellWithNumber(SlingOnTime));
            row.AppendChild(ExportExcel.AddCellWithDate(Timestamp));

            return row;
        }

        /// <summary>
        /// <see cref="ExtractSurgeryFromDatabase"/> is supposed to extract all the data from the table surgery
        /// from the sqlite file.
        /// We expect the sqlite file to always have a table called "surgery" so we can safely call
        /// <c>select * from surgery</c>, get the data in the form stored in the database, then convert it to c# types
        /// so that we can get a collection of collection of <see cref="VR_Koni.UserData.Surgery"/>.
        /// </summary>
        /// <param name="sqliteFilePath"></param>
        /// <exception cref="FileNotFoundException"></exception>
        /// <exception cref="SqliteException"></exception>
        public static List<Surgery> ExtractSurgeryFromDatabase(string sqliteFilePath)
        {
            if (!File.Exists(sqliteFilePath))
            {
                throw new
                    FileNotFoundException($"{nameof(ExtractSurgeryFromDatabase)}: " +
                                          $"The file '{sqliteFilePath}' does not exist.");
            }

            List<Surgery> surgeries = new();
            string QUERY = $@"SELECT {SQL_SELECT_HEADER} FROM surgery";

            try
            {
                using SqliteConnection connection = new($"URI=file:{sqliteFilePath}");
                connection.Open();

                using SqliteCommand command = new(QUERY, connection);
                using SqliteDataReader reader = command.ExecuteReader();

                while (reader.Read())
                {
                    string username = reader.IsDBNull(1) ? null : Hashing.ToSHA256(reader.GetString(1));
                    Surgery surgery = new Surgery(
                                            id: reader.GetInt16(0),
                                            username: username,
                                            timestamp: DateTime.ParseExact(reader.GetString(2), "dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture),
                                            depthInMM: reader.GetFloat(3),
                                            lletz: reader.GetInt32(4),
                                            contactTime: reader.GetFloat(5),
                                            slingOnTime: reader.GetFloat(6),
                                            volume: reader.GetFloat(7),
                                            data: reader.GetString(8),
                                            failureReasons: reader.GetString(9)
                                           );
                    surgeries.Add(surgery);
                }
            }
            catch (SqliteException ex)
            {
                Debug.LogError($"SQLite Error: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error: {ex.Message}\n{ex.StackTrace}");
                throw;
            }

            return surgeries;
        }
    }
}
