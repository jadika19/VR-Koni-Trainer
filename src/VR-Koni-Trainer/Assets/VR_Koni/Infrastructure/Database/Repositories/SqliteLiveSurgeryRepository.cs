using System;
using System.Data;
using System.Globalization;
using System.Linq;
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;

using static VR_Koni.Infrastructure.Database.Repositories.SurgeryRepositoryHelper;

namespace VR_Koni.Infrastructure.Database.Repositories
{
    /// <summary>
    /// SQLite implementation of ILiveSurgeryRepository, reading and writing surgeries
    /// against the local live database.
    /// </summary>
    public class SqliteLiveSurgeryRepository : ILiveSurgeryRepository
    {
        private readonly DatabaseConnection db;

        public SqliteLiveSurgeryRepository(DatabaseConnection db)
        {
            this.db = db;
        }

        private const string FLOAT_FORMAT      = "F7";
        private const string MAX_DEPTH_FORMAT  = "F1";
        
        public void Insert(Surgery surgery)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            bool hasPatientId = HasColumn(con, "surgery", "patient_id");
            bool hasReferenceDepth = HasColumn(con, "surgery", "reference_depth_min")
                                     && HasColumn(con, "surgery", "reference_depth_max");
            cmd.CommandText = GetCompatibleInsertSql(hasPatientId, hasReferenceDepth);
            BindSurgeryParams(cmd, surgery);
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
            bool hasReferenceDepth = HasColumn(con, "surgery", "reference_depth_min")
                                     && HasColumn(con, "surgery", "reference_depth_max");
            cmd.CommandText = GetCompatibleUpdateSql(hasPatientId, hasReferenceDepth);
            BindSurgeryParams(cmd, surgery);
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

        // --- mapping ---
        

        private string GetCompatibleInsertSql(bool hasPatientId, bool hasReferenceDepth)
        {
            string col = hasPatientId ? "patient_id" : "finding_id";
            string referenceColumns = hasReferenceDepth ? ", reference_depth_min, reference_depth_max" : "";
            string referenceValues = hasReferenceDepth ? ", @reference_depth_min, @reference_depth_max" : "";
            return $@"
                INSERT INTO surgery (
                    username, Timestamp, max_depth, lletz, contact_time, sling_on_time,
                    volume, data, failure_reason, {col}, koni_transform, sling_id{referenceColumns}
                ) VALUES (
                    @username, @Timestamp, @max_depth, @lletz, @contact_time,
                    @sling_on_time, @volume, @data, @failure_reason, @patient_id_param, @koni_transform, @sling_id{referenceValues}
                );";
        }

        private string GetCompatibleUpdateSql(bool hasPatientId, bool hasReferenceDepth)
        {
            string col = hasPatientId ? "patient_id" : "finding_id";
            string referenceSet = hasReferenceDepth
                ? @",
                    reference_depth_min = @reference_depth_min,
                    reference_depth_max = @reference_depth_max"
                : "";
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
                    koni_transform = @koni_transform,
                    sling_id       = @sling_id{referenceSet}
                WHERE id = @id;";
        }

        private static void BindSurgeryParams(IDbCommand cmd, Surgery surgery)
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
            AddParam(cmd,"@sling_id",surgery.SlingId);
            AddParam(cmd, "@reference_depth_min", surgery.ReferenceDepthMin);
            AddParam(cmd, "@reference_depth_max", surgery.ReferenceDepthMax);
        }
    }
}
