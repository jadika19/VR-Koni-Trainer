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
    }
}
