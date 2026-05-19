using System.Data;
using VR_Koni.Core.Repositories;
using VR_Koni.Infrastructure.Database.Connection;

namespace VR_Koni.Infrastructure.Database.Repositories
{
    /// <summary>
    /// SQLite implementation of IPatientSettingsRepository.
    /// Reads and writes admin-editable per-patient cutting depth overrides
    /// from the patient_settings table. A value of 0 means "no override set".
    /// </summary>
    public class SqlitePatientSettingsRepository : IPatientSettingsRepository
    {
        private readonly ReviewDatabaseConnection db;

        public SqlitePatientSettingsRepository(ReviewDatabaseConnection db)
        {
            this.db = db;
        }

        /// <inheritdoc/>
        public PatientSettings GetForPatient(int patientId)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText =
                "SELECT patient_id, ideal_cut_depth_min, ideal_cut_depth_max " +
                "FROM patient_settings WHERE patient_id = @patient_id;";
            AddParam(cmd, "@patient_id", patientId);
            using IDataReader reader = cmd.ExecuteReader();
            if (!reader.Read())
                return new PatientSettings { PatientId = patientId };
            return MapSettings(reader);
        }

        /// <inheritdoc/>
        public void Save(int patientId, PatientSettings settings)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO patient_settings (patient_id, ideal_cut_depth_min, ideal_cut_depth_max)
                VALUES (@patient_id, @ideal_cut_depth_min, @ideal_cut_depth_max)
                ON CONFLICT(patient_id) DO UPDATE SET
                    ideal_cut_depth_min = excluded.ideal_cut_depth_min,
                    ideal_cut_depth_max = excluded.ideal_cut_depth_max;";
            AddParam(cmd, "@patient_id",          patientId);
            AddParam(cmd, "@ideal_cut_depth_min", settings.IdealCutDepthMin);
            AddParam(cmd, "@ideal_cut_depth_max", settings.IdealCutDepthMax);
            cmd.ExecuteNonQuery();
        }

        private static PatientSettings MapSettings(IDataReader r) =>
            new PatientSettings
            {
                PatientId       = System.Convert.ToInt32(r.GetValue(0)),
                IdealCutDepthMin = System.Convert.ToInt32(r.GetValue(1)),
                IdealCutDepthMax = System.Convert.ToInt32(r.GetValue(2)),
            };

        private static void AddParam(IDbCommand cmd, string name, object value)
        {
            IDbDataParameter p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = value;
            cmd.Parameters.Add(p);
        }
    }
}
