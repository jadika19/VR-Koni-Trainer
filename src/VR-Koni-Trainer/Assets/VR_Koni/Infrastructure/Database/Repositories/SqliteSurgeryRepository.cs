using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using UnityEngine;
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;

namespace VR_Koni.Infrastructure.Database.Repositories
{
    /// <summary>
    /// SQLite implementation of ISurgeryRepository. Extracts surgery read/write from DataManager.
    /// SQL and serialization that previously lived in Surgery.cs now lives here.
    /// </summary>
    public class SqliteSurgeryRepository : ISurgeryRepository
    {
        private readonly DatabaseConnection db;

        public SqliteSurgeryRepository(DatabaseConnection db)
        {
            this.db = db;
        }

        // Column order must match MapSurgery's reader.GetXxx(index) calls.
        private const string SELECT_COLUMNS =
            "id, username, Timestamp, max_depth, lletz, contact_time, sling_on_time, " +
            "volume, data, failure_reason, koni_transform, patient_id, finding_id";

        private const string INSERT_SQL = @"
            INSERT INTO surgery (
                username, Timestamp, max_depth, lletz, contact_time, sling_on_time,
                volume, data, failure_reason, patient_id, koni_transform
            ) VALUES (
                @username, @Timestamp, @max_depth, @lletz, @contact_time,
                @sling_on_time, @volume, @data, @failure_reason, @patient_id, @koni_transform
            );";

        private const string UPDATE_SQL = @"
            UPDATE surgery SET
                username       = @username,
                Timestamp      = @Timestamp,
                max_depth      = @max_depth,
                lletz          = @lletz,
                contact_time   = @contact_time,
                sling_on_time  = @sling_on_time,
                volume         = @volume,
                data           = @data,
                failure_reason = @failure_reason,
                patient_id     = @patient_id,
                koni_transform = @koni_transform
            WHERE id = @id;";

        private const string FLOAT_FORMAT      = "F7";
        private const string MAX_DEPTH_FORMAT  = "F1";
        private const string TIMESTAMP_FORMAT  = "dd.MM.yyyy HH:mm:ss";

        /// <inheritdoc/>
        public Surgery GetById(int id)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            bool hasPatientId = HasColumn(con, "surgery", "patient_id");
            cmd.CommandText = $"SELECT {GetCompatibleSelectColumns(hasPatientId)} FROM surgery WHERE id = @id;";
            AddParam(cmd, "@id", id);
            using IDataReader reader = cmd.ExecuteReader();
            return reader.Read() ? MapSurgery(reader) : null;
        }

        /// <inheritdoc/>
        public IReadOnlyList<Surgery> GetByUsername(string username)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            bool hasPatientId = HasColumn(con, "surgery", "patient_id");
            cmd.CommandText = $"SELECT {GetCompatibleSelectColumns(hasPatientId)} FROM surgery WHERE username = @u ORDER BY Timestamp ASC;";
            AddParam(cmd, "@u", username);
            using IDataReader reader = cmd.ExecuteReader();
            List<Surgery> list = new List<Surgery>();
            while (reader.Read())
            {
                list.Add(MapSurgery(reader));
            }

            return list;
        }
        
        public IReadOnlyList<Surgery> GetAllExcludingAdmin()
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            bool hasPatientId = HasColumn(con, "surgery", "patient_id");
            cmd.CommandText = $"SELECT {GetCompatibleSelectColumns(hasPatientId)} FROM surgery WHERE username != 'admin' ORDER BY username;";
            using IDataReader reader = cmd.ExecuteReader();
            List<Surgery> list = new List<Surgery>();
            while (reader.Read())
            {
                list.Add(MapSurgery(reader));
            }

            return list;
        }
        
        public void Insert(Surgery surgery)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            bool hasPatientId = HasColumn(con, "surgery", "patient_id");
            cmd.CommandText = GetCompatibleInsertSql(hasPatientId);
            BindSurgeryParams(cmd, surgery, hasPatientId);
            cmd.ExecuteNonQuery();

            // Retrieve the auto-assigned row ID and write it back to the domain object.
            cmd.Parameters.Clear();
            cmd.CommandText = "SELECT last_insert_rowid();";
            surgery.Id = Convert.ToInt32(cmd.ExecuteScalar());
        }

        /// <inheritdoc/>
        public void Update(Surgery surgery)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            bool hasPatientId = HasColumn(con, "surgery", "patient_id");
            cmd.CommandText = GetCompatibleUpdateSql(hasPatientId);
            BindSurgeryParams(cmd, surgery, hasPatientId);
            AddParam(cmd, "@id", surgery.Id);
            cmd.ExecuteNonQuery();
        }

        /// <inheritdoc/>
        public void Delete(int id)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = "DELETE FROM surgery WHERE id = @id;";
            AddParam(cmd, "@id", id);
            cmd.ExecuteNonQuery();
        }

        // Frame data is stored inline in the surgery row (the `data` TEXT column).
        // SaveFrameData / LoadFrameData are reserved for future binary frame storage.
        /// <inheritdoc/>
        public void SaveFrameData(int surgeryId, byte[] frameData) =>
            throw new NotImplementedException("Binary frame storage not yet implemented.");
        
        /// <inheritdoc/>
        public byte[] LoadSurgeryFrameData(int surgeryId) =>
            throw new NotImplementedException("Binary frame storage not yet implemented.");

        // --- mapping ---

        private bool HasColumn(IDbConnection con, string tableName, string columnName)
        {
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = $"PRAGMA table_info({tableName});";
            using IDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                if (reader.GetString(1) == columnName)
                {
                    return true;
                }
            }
            return false;
        }

        private string GetCompatibleSelectColumns(bool hasPatientId)
        {
            if (hasPatientId)
            {
                return "id, username, Timestamp, max_depth, lletz, contact_time, sling_on_time, " +
                       "volume, data, failure_reason, koni_transform, patient_id";
            }
            else
            {
                return "id, username, Timestamp, max_depth, lletz, contact_time, sling_on_time, " +
                       "volume, data, failure_reason, koni_transform, finding_id";
            }
        }

        private string GetCompatibleInsertSql(bool hasPatientId)
        {
            string col = hasPatientId ? "patient_id" : "finding_id";
            return $@"
                INSERT INTO surgery (
                    username, Timestamp, max_depth, lletz, contact_time, sling_on_time,
                    volume, data, failure_reason, {col}, koni_transform
                ) VALUES (
                    @username, @Timestamp, @max_depth, @lletz, @contact_time,
                    @sling_on_time, @volume, @data, @failure_reason, @patient_id_param, @koni_transform
                );";
        }

        private string GetCompatibleUpdateSql(bool hasPatientId)
        {
            string col = hasPatientId ? "patient_id" : "finding_id";
            return $@"
                UPDATE surgery SET
                    username       = @username,
                    Timestamp      = @Timestamp,
                    max_depth      = @max_depth,
                    lletz          = @lletz,
                    contact_time   = @contact_time,
                    sling_on_time  = @sling_on_time,
                    volume         = @volume,
                    data           = @data,
                    failure_reason = @failure_reason,
                    {col}          = @patient_id_param,
                    koni_transform = @koni_transform
                WHERE id = @id;";
        }

        private static void BindSurgeryParams(IDbCommand cmd, Surgery surgery, bool hasPatientId)
        {
            CultureInfo us = CultureInfo.InvariantCulture;
            CultureInfo de = new CultureInfo("de-DE");

            string frames = string.Join(";", surgery.SurgeryFrame.Select(x =>
                $"<{x.Timestamp.ToString(FLOAT_FORMAT, us)}," +
                $"{x.Position.ToString(FLOAT_FORMAT, us)}," +
                $"{x.Rotation.ToString(FLOAT_FORMAT, us)}," +
                $"{x.Depth.ToString(FLOAT_FORMAT, us)}," +
                $"{x.MainDirectionCoordinate.ToString(FLOAT_FORMAT, us)}," +
                $"{x.Velocity.ToString(FLOAT_FORMAT, us)}>"));

            string koni =
                $"{surgery.KoniPosition.ToString(FLOAT_FORMAT, us)};" +
                $"{surgery.KoniRotation.ToString(FLOAT_FORMAT, us)};" +
                $"{surgery.KoniScale.ToString(FLOAT_FORMAT, us)}";

            string failureReasons = string.Join(',', surgery.GetLoseCriteriaIds());

            AddParam(cmd, "@username",       surgery.Username);
            AddParam(cmd, "@Timestamp",      surgery.Timestamp.ToString(TIMESTAMP_FORMAT, de));
            AddParam(cmd, "@max_depth",      surgery.MaxDepthInMm.ToString(MAX_DEPTH_FORMAT, us));
            AddParam(cmd, "@lletz",          surgery.LLETZ);
            AddParam(cmd, "@contact_time",   surgery.ContactTimeInSeconds.ToString(FLOAT_FORMAT, us));
            AddParam(cmd, "@sling_on_time",  surgery.SlingOnTimeInSeconds.ToString(FLOAT_FORMAT, us));
            AddParam(cmd, "@volume",         surgery.VolumeInMm.ToString(FLOAT_FORMAT, us));
            AddParam(cmd, "@data",           frames);
            AddParam(cmd, "@failure_reason", failureReasons);
            AddParam(cmd, "@patient_id_param", surgery.PatientId);
            AddParam(cmd, "@koni_transform", koni);
        }

        private static Surgery MapSurgery(IDataReader r)
        {
            // Column index order matches GetCompatibleSelectColumns exactly.
            int      id          = r.GetInt16(0);
            string   username    = r.GetString(1);
            DateTime timestamp   = DateTime.ParseExact(r.GetString(2), TIMESTAMP_FORMAT, CultureInfo.InvariantCulture);
            float    maxDepth    = r.GetFloat(3);
            int      lletz       = r.GetInt32(4);
            float    contactTime = r.GetFloat(5);
            float    slingTime   = r.GetFloat(6);
            double   volume      = r.GetFloat(7);
            List<SurgeryFrame> frames   = Surgery.ParseSurgeryFrame(r.GetString(8));
            List<LoseCriteria> criteria = Surgery.ParseLoseCriteria(r.GetString(9));
            string[] parts       = r.GetString(10).Split(';');
            Vector3    koniPos   = Surgery.ParseVector3(parts[0]);
            Quaternion koniRot   = Surgery.ParseQuaternion(parts[1]);
            int      patientId   = r.GetInt16(11);

            return new Surgery(id, username, timestamp, maxDepth, lletz,
                contactTime, slingTime, volume, frames, criteria,
                koniPos, koniRot, patientId);
        }

        private static void AddParam(IDbCommand cmd, string name, object value)
        {
            IDbDataParameter p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(p);
        }
    }
}
