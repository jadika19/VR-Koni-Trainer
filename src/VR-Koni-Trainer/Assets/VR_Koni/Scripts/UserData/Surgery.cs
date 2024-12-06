using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text;
using System.Linq;
using System.Runtime.Serialization.Formatters.Binary;
using DocumentFormat.OpenXml.Spreadsheet;
using JetBrains.Annotations;
using Unity.Mathematics;
using UnityEngine;
using VR_Koni.UserData.Export;
using Mono.Data.Sqlite;

namespace VR_Koni.UserData
{
    /// <summary>
    /// Class <c>Surgery</c> models a training attempt (regarding of it was successful or a failure) of a certain User.
    /// </summary>
    [Serializable]
    public class Surgery
    {
        // (Unity) timestamp , depth in mm
        public List<Tuple<float, float>> CuttingData { get; } = new();
        public int SurgeryId { get; set; }
        public int NumOfCuts { get; }

        [CanBeNull]
        public string Username { get; set; }

        public DateTime Date { get; }
        public int LLETZ { get; }
        public float OperationTime { get; }
        public float ContactTime { get; }
        public float MaxDepth { get; }
        public double Volume { get; }
        public string SerializedCancerCutoutString { get; set; }
        public bool NeedsUpdate { get; set; }
        
        internal string ImagePath { get; set; }
        
        /// <summary>
        /// Constructor of the class Surgery, could either be used manual or by creating an instance from the DB.
        /// </summary>
        /// <param name="surgeryId">ID of the Surgery, set when inserting into DB.
        /// If created manually, use the default argument.</param>
        /// <param name="username">username of the Users that's responsible for the Surgery.
        ///     This should be set when assigning an Surgery to an User and could be used to write LINQ-Queries.
        ///     If the User doesn't exists at the moment of creation, use the default argument.</param>
        /// <param name="depth"></param>
        /// <param name="lletz"></param>
        /// <param name="contactTime"></param>
        /// <param name="volume"></param>
        /// <param name="operationTime"></param>
        /// <param name="date"></param>
        /// <param name="numOfCuts"></param>
        /// <param name="serializedGameObject">The Gameobject representing the Cancer Cutout of that surgery</param>
        /// <param name="imagePath"> path to the image for this surgery</param>
        public Surgery(string username, 
                       float depth, 
                       int lletz, 
                       float contactTime,
                       float volume, 
                       float operationTime,
                       DateTime date, 
                       int numOfCuts, 
                       string serializedGameObject, 
                       int surgeryId = -1,
                       string imagePath ="")// imagePath is empty so that we don't have to adjust the current codebase
        {
            SurgeryId = surgeryId;
            NeedsUpdate = false;
            MaxDepth = depth;
            Username = username;
            LLETZ = lletz;
            Volume = volume;
            ContactTime = contactTime;
            OperationTime = operationTime;
            Date = date;
            NumOfCuts = numOfCuts;
            SerializedCancerCutoutString = serializedGameObject;
            ImagePath = imagePath;
        }

        public Surgery(User user, float operationTime, float contactTime, float maxDepth, double volume,
                       List<Tuple<float, float>> data, string serializedCancerCutoutString, string imagePath = "") // imagePath is empty so that we dont have to adjust the current codebase
        {
            SurgeryId = -1;
            Username = user.Clearname;
            NeedsUpdate = true;
            MaxDepth = maxDepth;
            OperationTime = operationTime;
            Volume = volume;
            ContactTime = contactTime;
            Date = DateTime.Now;

            CuttingData = data.Select(x => new Tuple<float, float>(x.Item1, x.Item2)).ToList();
            ImagePath = imagePath;

            NumOfCuts = 0;
            for (int i = 0; i < CuttingData.Count; i++)
            {
                if (CuttingData[i].Item2 < 0.001f)
                {
                    NumOfCuts++;
                    for (++i; i < CuttingData.Count && CuttingData[i].Item2 < 0.001f; i++) {}
                }
            }

            LLETZ = maxDepth switch
            {
                < 8 => NumOfCuts + math.abs(8 - (int)maxDepth),
                > 10 => NumOfCuts + math.abs(10 - ((int)maxDepth + 1)),
                _ => NumOfCuts
            };
            LLETZ--;
            SerializedCancerCutoutString = serializedCancerCutoutString;
        }
        
        /// <summary>
        /// Prepares the current objects data as a collection of SQL parameters for database insertion.
        /// <para>
        /// - Formats <see cref="CuttingData"/> into a string using the classic C# tuple format: "{Item1,Item2},{Item3,Item4},...".
        /// - Ensures numeric values (<see cref="MaxDepth"/>, <see cref="LLETZ"/>, etc.) are represented with 7 decimal places for consistency.
        /// - Handles date formatting (<see cref="Date"/>) using DE culture ifno, outputting date in "dd.MM.yyyy HH:mm:ss" format.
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
            parameters.Add(new SqliteParameter("@operationdate", Date.ToString("dd.MM.yyyy HH:mm:ss", germanCultureInfo)));
            parameters.Add(new SqliteParameter("@depth", MaxDepth.ToString("F7", usCultureInfo)));
            parameters.Add(new SqliteParameter("@lletz", LLETZ));
            parameters.Add(new SqliteParameter("@contacttime", ContactTime.ToString("F7", usCultureInfo)));
            parameters.Add(new SqliteParameter("@operationtime", OperationTime.ToString("F7", usCultureInfo)));
            parameters.Add(new SqliteParameter("@volume", Volume.ToString("F7", usCultureInfo)));
            parameters.Add(new SqliteParameter("@numofcuts", NumOfCuts));

            //use the classic c# tuple formatting "<x1,y1>,<x2,y2>,..." 
            string formattedCuttingData = string.Join(",", CuttingData.Select(tuple => $"<{tuple.Item1.ToString("F7", usCultureInfo)},{tuple.Item2.ToString("F7", usCultureInfo)}>"));
            parameters.Add(new SqliteParameter("@depthdata", formattedCuttingData));
            parameters.Add(new SqliteParameter("@meshdata", SerializedCancerCutoutString));
            //not checked to be null here because it does not matter if a surgery does not have a picture
            parameters.Add(new SqliteParameter("@imagePath", ImagePath));

            return parameters;
        }
        
        public List<Tuple<float, float>> FetchCuttingDataFromDB()
        {
            string result = DataManager.Instance.FetchCuttingData(SurgeryId);
            if (string.IsNullOrEmpty(result))
            {
                Debug.LogError($"{nameof(FetchCuttingDataFromDB)}: No cutting data found for surgeryId: {SurgeryId}.");
                return new List<Tuple<float, float>>();
            }

            return result.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                 .Select(item =>
                 {
                     //ensures that the data starts with '<' and ends with '>' since we added the data in c# tuple ToString style
                     if (item.StartsWith("<") && item.EndsWith(">"))
                     {
                         string content = item.Trim('<', '>');
                         string[] parts = content.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                         if (parts.Length == 2)
                         {
                             try
                             {
                                 float item1 = float.Parse(parts[0], new CultureInfo("en-US")); //we used usCultureInfo to export
                                 float item2 = float.Parse(parts[1], new CultureInfo("en-US")); // we used usCultureInfo to export
                                 return new Tuple<float, float>(item1, item2);
                             }
                             catch (Exception ex)
                             {
                                 Debug.LogError($"{nameof(FetchCuttingDataFromDB)}: Error parsing '{item}': {ex.Message}");
                                 return default;
                             }
                         }
                         else
                         {
                             Debug.LogWarning($"{nameof(FetchCuttingDataFromDB)}: Skipping invalid tuple data from the DB: {item}");
                             return default;
                         }
                     }
                     else
                     {
                         Debug.LogWarning($"{nameof(FetchCuttingDataFromDB)}: Skipping malformed data from the DB: {item}");
                         return default;
                     }
                 })
                 .Where(tuple => tuple != null) //filter invalid entries out, meaning pass only tuples
                 .ToList();
        }
        
        public string ToCSV(string emoji = null)
        {
            CultureInfo ci = new("en-us");
            return @$"{emoji ?? Username}, {MaxDepth.ToString("F3", ci)}, " +
                   @$"{LLETZ.ToString("F3", ci)}, {ContactTime.ToString("F3", ci)}, " +
                   @$"{Volume.ToString("F3", ci)}, {OperationTime.ToString("F3", ci)}, {Date:yyyy-MM-dd}, {NumOfCuts}";
        }

        /// <summary>
        /// <c>SQLHeader</c> headers the SQL
        /// </summary>
        /// <returns>username, depth, lletz, contacttime, volume, operationtime, operationdate</returns>
        public static string SQLHeader()
        {
            return "username, depth, lletz, contacttime, volume, operationtime, operationdate, numofcuts, meshdata, imagepath";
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
            row.AppendChild(ExportExcel.AddCellWithNumber(MaxDepth));
            row.AppendChild(ExportExcel.AddCellWithNumber(LLETZ));
            row.AppendChild(ExportExcel.AddCellWithNumber(ContactTime));
            row.AppendChild(ExportExcel.AddCellWithNumber(Volume));
            row.AppendChild(ExportExcel.AddCellWithNumber(OperationTime));
            row.AppendChild(ExportExcel.AddCellWithDate(Date));
            row.AppendChild(ExportExcel.AddCellWithNumber(NumOfCuts));

            return row;
        }
    }
}
