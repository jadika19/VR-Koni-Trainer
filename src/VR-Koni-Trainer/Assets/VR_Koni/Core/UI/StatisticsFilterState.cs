using System;
using System.Collections.Generic;
using VR_Koni.Domain;

namespace VR_Koni.Core.UI
{
    public class StatisticsFilterState
    {
        public UserScope UserScope { get; private set; }
        public OutcomeFilter Outcome { get; private set; }
        public PatientFilter Patient { get; private set; }

        public bool CanSelectUserScope { get; set; }

        public IReadOnlyList<string> UserOptions { get; private set; } = new List<string>();
        public IReadOnlyList<int> PatientOptions { get; private set; } = new List<int>();

        public event Action OnChanged;

        public StatisticsFilterState()
        {
            UserScope = UserScope.Self();
            Outcome = OutcomeFilter.All;
            Patient = PatientFilter.AllPatients();
        }

        public void SetUserScope(UserScope scope)
        {
            if (UserScope.Equals(scope)) return;
            UserScope = scope;
            OnChanged?.Invoke();
        }

        public void SetOutcome(OutcomeFilter outcome)
        {
            if (Outcome == outcome) return;
            Outcome = outcome;
            OnChanged?.Invoke();
        }

        public void SetPatient(PatientFilter patient)
        {
            if (Patient.Equals(patient)) return;
            Patient = patient;
            OnChanged?.Invoke();
        }

        public void SetUserOptions(IEnumerable<string> options)
        {
            UserOptions = new List<string>(options);
            OnChanged?.Invoke();
        }

        public void SetPatientOptions(IEnumerable<int> options)
        {
            PatientOptions = new List<int>(options);
            OnChanged?.Invoke();
        }

        public StatisticsQuery ToQuery(string currentUsername = null)
        {
            UserScope scope = UserScope;
            if (scope.Type == UserScopeType.Self && currentUsername != null)
            {
                scope = UserScope.SingleUser(currentUsername);
            }
            return new StatisticsQuery(scope, Outcome, Patient);
        }
    }
}
