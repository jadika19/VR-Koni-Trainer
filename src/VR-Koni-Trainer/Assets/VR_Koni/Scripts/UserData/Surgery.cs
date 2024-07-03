using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.Serialization.Formatters.Binary;
using DocumentFormat.OpenXml.Spreadsheet;
using JetBrains.Annotations;
using Unity.Mathematics;
using UnityEngine;
using VR_Koni.UserData.Export;
using CompressionLevel = System.IO.Compression.CompressionLevel;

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
        [CanBeNull] public string Username { get; set; }
        public DateTime Date { get; }
        public int LLETZ { get; }
        public float OperationTime { get; }
        public float ContactTime { get; }
        public float MaxDepth { get; }
        public double Volume { get; }
        public string SerializedCancerCutoutString { get; set; }
        public bool NeedsUpdate { get; set; }

        private static BinaryFormatter bf = new();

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
        /// <param name="surgeryId">ID of the Surgery, set when inserting into DB.
        ///     If created manually, use the default argument.</param>
        /// <param name="deserializedGameObject">The Gameobject representing the Cancer Cutout of that surgery</param>
        public Surgery(string username, float depth, int lletz, float contactTime, float volume, float operationTime,
                       DateTime date, int numOfCuts, string serializedGameObject, int surgeryId = -1)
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
        }

        public Surgery(User user, float operationTime, float contactTime, float maxDepth, double volume, List<Tuple<float, float>> data, string serializedCancerCutoutString)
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

        public string ToSQLTuple()
        {
            string AAAAA;

            using (MemoryStream ms = new())
            {
                using (GZipStream gs = new(ms, CompressionLevel.Optimal))
                {
                    bf.Serialize(gs, CuttingData);
                    gs.Flush();
                }

                AAAAA = Convert.ToBase64String(ms.ToArray());
            }
            
            CultureInfo ci = new("en-us");
            
            string sqlTuple = @$"('{new SecureString(Username)}', {MaxDepth.ToString("F3", ci)},
                {LLETZ.ToString("F3", ci)},
                {ContactTime.ToString("F3", ci)},
                {Volume.ToString("F3", ci)},
                {OperationTime.ToString("F3", ci)},
                '{Date}', {NumOfCuts}, '{AAAAA}', '{SerializedCancerCutoutString}')".Replace("\n", "");
            
            return sqlTuple;
        }

        public List<Tuple<float, float>> FetchCuttingDataFromDB()
        {
            string result = DataManager.Instance.FetchCuttingData(SurgeryId);
            byte[] b = Convert.FromBase64String(result);
            using MemoryStream ms = new(b);
            using GZipStream gs = new(ms, CompressionMode.Decompress);
            return (List<Tuple<float, float>>)bf.Deserialize(gs);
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
            return "username, depth, lletz, contacttime, volume, operationtime, operationdate, numofcuts, meshdata";
        }

        public static string SQLDepthHeader()
        {
            return "username, depth, lletz, contacttime, volume, operationtime, operationdate, numofcuts, depthdata, meshdata";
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
