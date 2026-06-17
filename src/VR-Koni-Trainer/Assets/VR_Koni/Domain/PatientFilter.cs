namespace VR_Koni.Domain
{
    public enum PatientFilterType
    {
        AllPatients,
        SinglePatient
    }

    public class PatientFilter
    {
        public PatientFilterType Type { get; }
        public int PatientId { get; }

        private PatientFilter(PatientFilterType type, int patientId = -1)
        {
            Type = type;
            PatientId = patientId;
        }

        public static PatientFilter AllPatients() => new PatientFilter(PatientFilterType.AllPatients);
        public static PatientFilter SinglePatient(int patientId) => new PatientFilter(PatientFilterType.SinglePatient, patientId);

        public override bool Equals(object obj)
        {
            if (obj is PatientFilter other)
            {
                return Type == other.Type && PatientId == other.PatientId;
            }
            return false;
        }

        public override int GetHashCode()
        {
            return (Type, PatientId).GetHashCode();
        }
    }
}
