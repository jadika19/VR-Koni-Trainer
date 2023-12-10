using System;
using System.Globalization;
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
        //TODO: discuss if Surgery should be split into two classes: Surgery (Metadata) and SurgeryData
        public enum RemovalSuccess
        {
            Partial,
            Complete,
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

        private TimeSpan onTime;

        public TimeSpan OnTime
        {
            get => onTime;
        }

        private TimeSpan contactTime;

        public TimeSpan ContactTime
        {
            get => contactTime;
        }

        private float maxDepth;

        public float MaxDepth
        {
            get => maxDepth;
        }

        private float volume;

        public float Volume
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
        public Surgery(int surgeryId = -1, string username = null, bool needsUpdate = true, float depth = 0f, int lletz = 0, float volume = 0f)
        {
            this.surgeryId = surgeryId;
            this.username = username;
            this.needsUpdate = needsUpdate;
            maxDepth = depth;
            this.lletz = lletz;
            this.volume = volume;
        }

        public Surgery(User user) {
            surgeryId = -1;
            username = user.Clearname;
            needsUpdate = true;

            // debug mode
            lletz = 0;
            contactTime = new TimeSpan(2);
            maxDepth = .8f;
            volume = 420f;
        }

        public string ToSQLTuple() {
            CultureInfo ci = new CultureInfo("en-us");
            return @$"('{new SecureString(username)}', {maxDepth.ToString("F", ci)},
                {lletz.ToString("F", ci)},
                {contactTime.TotalMilliseconds.ToString("F", ci)},
                {volume.ToString("F", ci)})".Replace("\n","");
        }

        public string ToCSV(string emoji = null) {
            CultureInfo ci = new CultureInfo("en-us");
            return @$"{emoji ?? username}, {maxDepth.ToString("F", ci)}, " + 
            @$"{lletz.ToString("F", ci)}, {contactTime.TotalMilliseconds.ToString("F", ci)}, " + 
            @$"{volume.ToString("F", ci)}";
        }

        public Row ToExcel(string emoji = null)
        {
            Row row = new Row();
            
            row.AppendChild(ExportExcel.AddCellWithText(emoji ?? username));
            row.AppendChild(ExportExcel.AddCellWithText(maxDepth.ToString()));
            row.AppendChild(ExportExcel.AddCellWithNumber(lletz));
            row.AppendChild(ExportExcel.AddCellWithNumber(contactTime.TotalMilliseconds));
            row.AppendChild(ExportExcel.AddCellWithText(volume.ToString()));
            
            return row;
        }
    }
}
