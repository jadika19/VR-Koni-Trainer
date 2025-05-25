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
        public int SurgeryId { get; set; }
        public int NumOfCuts { get; }

        [CanBeNull]
        public string Username { get; set; }
        public DateTime OperationDate { get; }
        public int LLETZ { get; }
        public float OperationTime { get; }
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
        public bool NeedsUpdate { get; set; }
        public bool SurgeryFailed { get; set; }
        public int SurgeryRecordingID { get; set; }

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



        /// <summary>
        /// Constructor of the class Surgery, could either be used manual or by creating an instance from the DB.
        /// </summary>
        /// <param name="surgeryId">ID of the Surgery, set when inserting into DB.
        /// If created manually, use the default argument.</param>
        /// <param name="username">username of the Users that's responsible for the Surgery.
        ///     This should be set when assigning an Surgery to an User and could be used to write LINQ-Queries.
        ///     If the User doesn't exists at the moment of creation, use the default argument.</param>
        /// <param name="depthInMM"></param>
        /// <param name="lletz"></param>
        /// <param name="contactTime"></param>
        /// <param name="volume"></param>
        /// <param name="operationTime"></param>
        /// <param name="operationDate"></param>
        /// <param name="numOfCuts"></param>
        /// <param name="serializedGameObject">The Gameobject representing the Cancer Cutout of that surgery</param>
        /// <param name="imagePaths"> path to the images for this surgery</param>
        /// 
        //surgeryid, username, operationdate, depth, lletz, contacttime, operationtime, volume, numofcuts, depthdata, failureReasons, surgeryRecordingID
        public Surgery(
                       string username,
                       DateTime operationDate,
                       float depthInMM,
                       int lletz,
                       float contactTime,
                       float operationTime,
                       float volume,
                       int numOfCuts,
                       string depthdata,
                       string failureReasons,
                       int surgeryRecordingID,
                       int surgeryId = -1
                      )
        {
            SurgeryId = surgeryId;
            Username = username;
            OperationDate = operationDate;
            MaxDepthInMM = depthInMM;
            MaxDepth = MaxDepthInMM / 1000f;
            LLETZ = lletz;
            ContactTime = contactTime;
            OperationTime = operationTime;
            Volume = volume;
            NumOfCuts = numOfCuts;

            CultureInfo usCultureInfo = new CultureInfo("en-US");
            string[] cuttingData = depthdata.Split(';');
            CuttingData = cuttingData.Select(x =>
            {
                string[] split = x.Split(',');
                Tuple<float, float> tup = new(float.Parse(split[0].Trim('<'), usCultureInfo), float.Parse(split[1].Trim('>'), usCultureInfo));
                return tup;
            }).ToList();

            FailureReasons = failureReasons.Split(',').ToList();
            SurgeryRecordingID = surgeryRecordingID;
            NeedsUpdate = false;
        }
        public Surgery(User user, SurgeryRecording recording, params string[] imagePaths) // imagePath is empty so that we dont have to adjust the current codebase
        {
            surgeryRecordingLoaded = true;
            SurgeryRecording = recording;
            SurgeryId = -1;
            if (user == null)
            {
                Username = "TESTING";
            }
            else
            {
                Username = user.Clearname;
            }
            NeedsUpdate = true;
            MaxDepth = recording.DeepestCut;
            MaxDepthInMM = MaxDepth * 1000f;
            OperationTime = recording.SurgeryTime;
            Volume = recording.Volume;
            if (recording.FirstInsideFrame != null && recording.LastInsideFrame != null)
            {
                ContactTime = (recording.LastInsideFrame.Timestamp - recording.FirstInsideFrame.Timestamp) / 1000f;
            }
            else
            {
                ContactTime = 0f;
            }

            OperationDate = DateTime.Now;
            Debug.Log("Starting conversion to CuttingData");
            SurgeryFrameData = new(recording.FrameData);
            CuttingData = SurgeryFrameData.Select(x => new Tuple<float, float>(x.Timestamp, x.CutDepth)).ToList();
            foreach (string path in imagePaths)
            {
                ImagePaths.Add(path);
            }

            NumOfCuts = 0;
            for (int i = 0; i < SurgeryFrameData.Count; i++)
            {
                if (SurgeryFrameData[i].CutDepth < 0.001f)
                {
                    NumOfCuts++;
                    for (++i; i < SurgeryFrameData.Count && SurgeryFrameData[i].CutDepth < 0.001f; i++) { }
                }
            }

            LLETZ = MaxDepthInMM switch
            {
                < 8 => NumOfCuts + math.abs(8 - (int)MaxDepthInMM),
                > 10 => NumOfCuts + math.abs(10 - ((int)MaxDepthInMM + 1)),
                _ => NumOfCuts
            };
            LLETZ--;
        }
        private void LoadSurgeryRecording()
        {
            if (surgeryRecordingLoaded) return;
            SurgeryRecording = DataManager.Instance.LoadSurgeryRecordingFromDisc(SurgeryRecordingID);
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
        /// - Handles date formatting (<see cref="OperationDate"/>) using DE culture ifno, outputting date in "dd.MM.yyyy HH:mm:ss" format.
        /// - Includes additional fields like <see cref="Username"/>, <see cref="NumOfCuts"/>, and <see cref="SerializedCancerCutoutString"/>.
        /// - Returns the complete collection of <see cref="SqliteParameter"/> objects, which are ready to be added to a SQL command.
        /// </para>
        /// </summary>
        public ICollection<IDbDataParameter> GetSqlParameters()
        {
            ICollection<IDbDataParameter> parameters = new List<IDbDataParameter>();

            CultureInfo germanCultureInfo = new CultureInfo("de-DE");
            CultureInfo usCultureInfo = new CultureInfo("en-US");

            parameters.Add(new SqliteParameter("@username", Username));
            parameters.Add(new SqliteParameter("@operationdate", OperationDate.ToString("dd.MM.yyyy HH:mm:ss", germanCultureInfo)));
            parameters.Add(new SqliteParameter("@depth", MaxDepthInMM.ToString("F7", usCultureInfo)));
            parameters.Add(new SqliteParameter("@lletz", LLETZ));
            parameters.Add(new SqliteParameter("@contacttime", ContactTime.ToString("F7", usCultureInfo)));
            parameters.Add(new SqliteParameter("@operationtime", OperationTime.ToString("F7", usCultureInfo)));
            parameters.Add(new SqliteParameter("@volume", Volume.ToString("F7", usCultureInfo)));

            //use the classic c# tuple formatting "<x1,y1>,<x2,y2>,..." 
            parameters.Add(new SqliteParameter("@numofcuts", NumOfCuts));
            string formattedCuttingData = string.Join(";", CuttingData.Select(tuple => $"<{tuple.Item1.ToString("F7", usCultureInfo)},{tuple.Item2.ToString("F7", usCultureInfo)}>"));
            parameters.Add(new SqliteParameter("@depthdata", formattedCuttingData));
            parameters.Add(new SqliteParameter("@failureReasons", string.Join(',', failureReasons)));
            parameters.Add(new SqliteParameter("@surgeryRecordingID", SurgeryRecordingID));

            return parameters;
        }

        public List<Tuple<float, float>> FetchCuttingDataFromDB()
        {
            List<Tuple<float, float>> result;
            string data = DataManager.Instance.FetchCuttingData(SurgeryId);
            if (string.IsNullOrEmpty(data))
            {
                Debug.LogError($"{nameof(FetchCuttingDataFromDB)}: No cutting data found for surgeryId: {SurgeryId}.");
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
                   @$"{Volume.ToString("F3", ci)}, {OperationTime.ToString("F3", ci)}, {OperationDate:yyyy-MM-dd}, {NumOfCuts}";
        }

        /// <summary>
        /// <c>SQLHeader</c> headers the SQL
        /// </summary>
        /// <returns>surgeryid, username, operationdate, depth, lletz, contacttime, operationtime, volume, numofcuts, depthdata, failureReasons, surgeryRecordingID</returns>
        public static string SQLHeader()
        {
            return "surgeryid, username, operationdate, depth, lletz, contacttime, operationtime, volume, numofcuts, depthdata, failureReasons, surgeryRecordingID";
        }

        public static string SQLDepthHeader()
        {
            return
                "username, depth, lletz, contacttime, volume, operationtime, operationdate, numofcuts, depthdata, meshdata, imagePath";
        }

        public Row ToExcel(string emoji = null)
        {
            Row row = new();

            row.AppendChild(ExportExcel.AddCellWithText(emoji ?? Username));
            row.AppendChild(ExportExcel.AddCellWithNumber(MaxDepthInMM));
            row.AppendChild(ExportExcel.AddCellWithNumber(LLETZ));
            row.AppendChild(ExportExcel.AddCellWithNumber(ContactTime));
            row.AppendChild(ExportExcel.AddCellWithNumber(Volume));
            row.AppendChild(ExportExcel.AddCellWithNumber(OperationTime));
            row.AppendChild(ExportExcel.AddCellWithDate(OperationDate));
            row.AppendChild(ExportExcel.AddCellWithNumber(NumOfCuts));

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
            string QUERY = $@"SELECT {SQLHeader()} FROM surgery";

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
                    surgeryId: reader.GetInt16(0),
                                            username: username,
                                            operationDate: DateTime.ParseExact(reader.GetString(2), "dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture),
                                            depthInMM: reader.GetFloat(3),
                                            lletz: reader.GetInt32(4),
                                            contactTime: reader.GetFloat(5),
                                            operationTime: reader.GetFloat(6),
                                            volume: reader.GetFloat(7),
                                            numOfCuts: reader.GetInt16(8),
                                            depthdata: reader.GetString(9),
                                            failureReasons: reader.GetString(10),
                                            surgeryRecordingID: reader.GetInt32(11)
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
