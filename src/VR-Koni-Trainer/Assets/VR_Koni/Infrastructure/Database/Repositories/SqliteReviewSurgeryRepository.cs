using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using UnityEngine;
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;
using VR_Koni.Infrastructure.Database.Connection;

using static VR_Koni.Infrastructure.Database.Repositories.SurgeryRepositoryHelper;

namespace VR_Koni.Infrastructure.Database.Repositories
{
    public class SqliteReviewSurgeryRepository : IReviewSurgeryRepository
    {
        private readonly IReviewDatabaseConnectionProvider provider;

        public SqliteReviewSurgeryRepository(IReviewDatabaseConnectionProvider provider)
        {
            this.provider = provider;
        }
        
        public Surgery GetById(int id)
        {
            using IDbConnection con = provider.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            bool hasPatientId = HasColumn(con, "surgery", "patient_id");
            cmd.CommandText = $"SELECT {GetCompatibleSelectColumns(con, hasPatientId)} FROM surgery WHERE id = @id;";
            AddParam(cmd, "@id", id);
            using IDataReader reader = cmd.ExecuteReader();
            return reader.Read() ? MapSurgery(reader) : null;
        }
        
        public IReadOnlyList<Surgery> GetAllExcludingAdmin()
        {
            using IDbConnection con = provider.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            bool hasPatientId = HasColumn(con, "surgery", "patient_id");
            cmd.CommandText = $"SELECT {GetCompatibleSelectColumns(con, hasPatientId)} FROM surgery WHERE username != 'admin' ORDER BY username;";
            using IDataReader reader = cmd.ExecuteReader();
            List<Surgery> list = new List<Surgery>();
            while (reader.Read())
            {
                list.Add(MapSurgery(reader));
            }

            return list;
        }
        
        public IReadOnlyList<Surgery> GetByUsername(string username)
        {
            using IDbConnection con = provider.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            bool hasPatientId = HasColumn(con, "surgery", "patient_id");
            cmd.CommandText = $"SELECT {GetCompatibleSelectColumns(con, hasPatientId)} FROM surgery WHERE username = @u ORDER BY Timestamp ASC;";
            AddParam(cmd, "@u", username);
            using IDataReader reader = cmd.ExecuteReader();
            List<Surgery> list = new List<Surgery>();
            while (reader.Read())
            {
                list.Add(MapSurgery(reader));
            }

            return list;
        }

        public IReadOnlyList<string> GetDistinctUsernames()
        {
            using IDbConnection con = provider.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = "SELECT DISTINCT username FROM surgery WHERE username != 'admin' ORDER BY username ASC;";
            using IDataReader reader = cmd.ExecuteReader();
            List<string> list = new List<string>();
            while (reader.Read())
            {
                list.Add(reader.GetString(0));
            }
            return list;
        }

        public IReadOnlyList<Surgery> GetSurgeries(StatisticsQuery query)
        {
            using IDbConnection con = provider.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            bool hasPatientId = HasColumn(con, "surgery", "patient_id");

            List<string> filters = new List<string>();

            // User Scope
            if (query.UserScope.Type == UserScopeType.SingleUser)
            {
                if (string.IsNullOrEmpty(query.UserScope.Username))
                {
                    return new List<Surgery>();
                }
                filters.Add("username = @user");
                AddParam(cmd, "@user", query.UserScope.Username);
            }
            else if (query.UserScope.Type == UserScopeType.Self)
            {
                // This branch is now reached if StatisticsFilterState.ToQuery(null) was called.
                // We must not return all users' data.
                return new List<Surgery>();
            }
            else if (query.UserScope.Type == UserScopeType.AllUsers)
            {
                filters.Add("username != 'admin'");
            }

            // Outcome Filter
            if (query.OutcomeFilter == OutcomeFilter.Failed)
            {
                filters.Add("(failure_reason IS NOT NULL AND failure_reason != '' AND failure_reason != '[]')");
            }
            else if (query.OutcomeFilter == OutcomeFilter.Succeeded)
            {
                filters.Add("(failure_reason IS NULL OR failure_reason = '' OR failure_reason = '[]')");
            }

            // Patient Filter
            if (query.PatientFilter.Type == PatientFilterType.SinglePatient)
            {
                filters.Add(hasPatientId ? "patient_id = @pid" : "finding_id = @pid");
                AddParam(cmd, "@pid", query.PatientFilter.PatientId);
            }

            string whereClause = filters.Count > 0 ? " WHERE " + string.Join(" AND ", filters) : "";
            cmd.CommandText = $"SELECT {GetCompatibleSelectColumns(con, hasPatientId)} FROM surgery {whereClause} ORDER BY Timestamp ASC;";

            using IDataReader reader = cmd.ExecuteReader();
            List<Surgery> list = new List<Surgery>();
            while (reader.Read())
            {
                list.Add(MapSurgery(reader));
            }
            return list;
        }
        
        
        private string GetCompatibleSelectColumns(IDbConnection con, bool hasPatientId)
        {
            string slingIdColumn = HasColumn(con, "surgery", "sling_id")
                ? "sling_id"
                : "1 AS sling_id";
            string referenceDepthMinColumn = HasColumn(con, "surgery", "reference_depth_min")
                ? "reference_depth_min"
                : "0 AS reference_depth_min";
            string referenceDepthMaxColumn = HasColumn(con, "surgery", "reference_depth_max")
                ? "reference_depth_max"
                : "0 AS reference_depth_max";

            if (hasPatientId)
            {
                return "id, username, Timestamp, max_depth, lletz, contact_time, sling_on_time, " +
                       $"volume, data, failure_reason, koni_transform, patient_id, {slingIdColumn}, " +
                       $"{referenceDepthMinColumn}, {referenceDepthMaxColumn}";
            }
            else
            {
                return "id, username, Timestamp, max_depth, lletz, contact_time, sling_on_time, " +
                       $"volume, data, failure_reason, koni_transform, finding_id, {slingIdColumn}, " +
                       $"{referenceDepthMinColumn}, {referenceDepthMaxColumn}";
            }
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
            int      slingId=r.IsDBNull(12)?1:r.GetInt32(12);
            int      referenceDepthMin = r.IsDBNull(13) ? 0 : r.GetInt32(13);
            int      referenceDepthMax = r.IsDBNull(14) ? 0 : r.GetInt32(14);

            return new Surgery(id, username, timestamp, maxDepth, lletz,
                               contactTime, slingTime, volume, frames, criteria,
                               koniPos, koniRot, patientId, slingId,
                               referenceDepthMin, referenceDepthMax);
        }
    }
}
