using System.Data;

namespace VR_Koni.Domain
{
    /// <summary>
    /// Per-patient training parameters stored in SQLite.
    /// Loaded by PatientSelectionService; falls back to PatientSO defaults when no row exists.
    /// </summary>
    public class PatientSettings
    {
        public int PatientId { get; set; }
        public int IdealCutDepthMin { get; set; }
        public int IdealCutDepthMax { get; set; }

        public const string SQL_SELECT =
            "SELECT ideal_cut_depth_min, ideal_cut_depth_max " +
            "FROM patient_settings WHERE patient_id = @patient_id;";

        public const string UPSERT_QUERY = @"
            INSERT INTO patient_settings (patient_id, ideal_cut_depth_min, ideal_cut_depth_max)
            VALUES (@patient_id, @ideal_cut_depth_min, @ideal_cut_depth_max)
            ON CONFLICT(patient_id) DO UPDATE SET
                ideal_cut_depth_min = excluded.ideal_cut_depth_min,
                ideal_cut_depth_max = excluded.ideal_cut_depth_max;";

        public PatientSettings() { }

        public PatientSettings(IDataReader reader)
        {
            IdealCutDepthMin = reader.GetInt16(0);
            IdealCutDepthMax = reader.GetInt16(1);
        }
    }
}
