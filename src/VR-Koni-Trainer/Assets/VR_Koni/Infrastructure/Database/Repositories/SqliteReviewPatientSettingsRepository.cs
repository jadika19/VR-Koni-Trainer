using System.Data;
using VR_Koni.Core.Repositories;
using VR_Koni.Infrastructure.Database.Connection;

namespace VR_Koni.Infrastructure.Database.Repositories
{
    /// <summary>
    /// SQLite implementation of IReviewPatientSettingsRepository.
    /// Reads per-patient cutting depth from the patient_settings table of the
    /// active review source. A value of 0 means "no override set".
    /// </summary>
    public class SqliteReviewPatientSettingsRepository : IReviewPatientSettingsRepository
    {
        private readonly IReviewDatabaseConnectionProvider provider;

        public SqliteReviewPatientSettingsRepository(IReviewDatabaseConnectionProvider provider)
        {
            this.provider = provider;
        }

        /// <inheritdoc/>
        public PatientSettings GetForPatient(int patientId)
        {
            using IDbConnection con = provider.OpenConnection();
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

        private static PatientSettings MapSettings(IDataReader r) =>
            new PatientSettings
            {
                PatientId        = System.Convert.ToInt32(r.GetValue(0)),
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
