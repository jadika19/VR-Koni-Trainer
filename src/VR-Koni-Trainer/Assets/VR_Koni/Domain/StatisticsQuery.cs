namespace VR_Koni.Domain
{
    public class StatisticsQuery
    {
        public UserScope UserScope { get; }
        public OutcomeFilter OutcomeFilter { get; }
        public PatientFilter PatientFilter { get; }

        public StatisticsQuery(UserScope userScope, OutcomeFilter outcomeFilter, PatientFilter patientFilter)
        {
            UserScope = userScope;
            OutcomeFilter = outcomeFilter;
            PatientFilter = patientFilter;
        }
    }
}
