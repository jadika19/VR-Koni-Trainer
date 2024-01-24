using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using DocumentFormat.OpenXml.Office2010.ExcelAc;
using DocumentFormat.OpenXml.Spreadsheet;
using JetBrains.Annotations;

namespace UserData
{
    /// <summary>
    /// Class <c>Surgery</c> models a training attempt (regarding of it was successful or a failure) of a certain User.
    /// </summary>

    [Serializable]
    public class Surgery
    {
        public enum RemovalSuccess
        {
            Partial,
            Complete,
        }

        // (Unity) timestamp , depth in mm
        private List<Tuple<float, float>> cuttingData = new();
        public List<Tuple<float, float>> CuttingData
        {
            get => cuttingData;
        }
        
        private int surgeryId;
        public int SurgeryId
        {
            get => surgeryId;
        }
        
        [CanBeNull] private string username;
        public string Username
        {
            get => username;
            set => username = value;
        }

        private RemovalSuccess removal;

        public RemovalSuccess Removal
        {
            get => removal;
        }

        private DateTime date;

        public DateTime Date
        {
            get => date;
        }

        private int lletz;

        public int LLETZ
        {
            get => lletz;
        }

        private float operationTime;

        public float OperationTime
        {
            get => operationTime;
        }

        private float contactTime;

        public float ContactTime
        {
            get => contactTime;
        }

        private float maxDepth;

        public float MaxDepth
        {
            get => maxDepth;
        }

        private double volume;

        public double Volume
        {
            get => volume;
        }
        
        //TODO: Depth-Chart
        //TODO: Mesh-data of cutout
        
        private bool needsUpdate;
        public bool NeedsUpdate
        {
            get => needsUpdate;
            set => needsUpdate = value;
        }
        
        /// <summary>
        /// Constructor of the class Surgery, could either be used manual or by creating an instance from the DB.
        /// </summary>
        /// <param name="surgeryId">ID of the Surgery, set when inserting into DB.
        /// If created manually, use the default argument.</param>
        /// <param name="username">username of the Users that's responsible for the Surgery.
        /// This should be set when assigning an Surgery to an User and could be used to write LINQ-Queries.
        /// If the User doesn't exists at the moment of creation, use the default argument.</param>
        /// <param name="needsUpdate">Shows that local (unity) data isn't synced with the DataBase.
        /// If created manually, use the default argument.</param>
        public Surgery(string username, float depth, int lletz, float contactTime, float volume, float operationTime, DateTime date)
        {
            surgeryId = -1; // why???
            needsUpdate = false;
            maxDepth = depth;
            this.username = username;
            this.lletz = lletz;
            this.volume = volume;
            this.contactTime = contactTime;
            this.operationTime = operationTime;
            this.date = date;
        }

        public Surgery(User user) {
            surgeryId = -1;
            username = user.Clearname;
            needsUpdate = true;

            // debug mode
            lletz = 0;
            contactTime = .0f;
            maxDepth = .8f;
            volume = 420f;
        }

        public Surgery(User user, float operationTime, float contactTime, float maxDepth, double volume, List<Tuple<float, float>> cuttingData) {
            surgeryId = -1;
            username = user.Clearname;
            needsUpdate = true;
            this.maxDepth = maxDepth;
            this.operationTime = operationTime;
            this.volume = volume;
            this.contactTime = contactTime;
            date = DateTime.Now;
            this.cuttingData = cuttingData;

            UnityEngine.Debug.Log($"Surgery: {this.cuttingData.Count}");

            // debug mode
            //TODO: calculate lletz score
            lletz = 0;
        }

        public string ToSQLTuple() {
            needsUpdate = false;
            CultureInfo ci = new CultureInfo("en-us");
            return @$"('{new SecureString(username)}', {maxDepth.ToString("F3", ci)},
                {lletz.ToString("F3", ci)},
                {contactTime.ToString("F3", ci)},
                {volume.ToString("F3", ci)},
                {operationTime.ToString("F3", ci)},
                '{date}')".Replace("\n","");
                
        }

        public string ToCSV(string emoji = null) {
            CultureInfo ci = new CultureInfo("en-us");
            return @$"{emoji ?? username}, {maxDepth.ToString("F3", ci)}, " + 
            @$"{lletz.ToString("F3", ci)}, {contactTime.ToString("F3", ci)}, " + 
            @$"{volume.ToString("F3", ci)}, {operationTime.ToString("F3", ci)}, {date}";
        }

        /// <summary>
        /// <c>SQLHeader</c> headers the SQL
        /// </summary>
        /// <returns>username, depth, lletz, contacttime, volume, operationtime, operationdate</returns>
        public static string SQLHeader() {
            return "username, depth, lletz, contacttime, volume, operationtime, operationdate";
        }

        public Row ToExcel(string emoji = null)
        {
            Row row = new Row();
            
            row.AppendChild(ExportExcel.AddCellWithText(emoji ?? username));
            row.AppendChild(ExportExcel.AddCellWithNumber(maxDepth));
            row.AppendChild(ExportExcel.AddCellWithNumber(lletz));
            row.AppendChild(ExportExcel.AddCellWithNumber(contactTime));
            row.AppendChild(ExportExcel.AddCellWithNumber(volume));
            row.AppendChild(ExportExcel.AddCellWithNumber(operationTime));
            row.AppendChild(ExportExcel.AddCellWithText(date.ToString()));
            
            return row;
        }
    }
}
