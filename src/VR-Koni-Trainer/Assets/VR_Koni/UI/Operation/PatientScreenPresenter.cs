using VR_Koni.Core;
using VR_Koni.Core.Services;
using VR_Koni.UI.Views.Patient.Scripts;

namespace VR_Koni.UI.Operation
{
    public class PatientScreenPresenter
    {
        private readonly IPatientSelectionService patientService;
        private PatientScreenManager view;

        public PatientScreenPresenter(IPatientSelectionService patientService)
        {
            this.patientService = patientService;
        }

        public void Bind(PatientScreenManager patientScreenManager)
        {
            view = patientScreenManager;
            IPatientData patient = patientService.SelectedPatient;
            if (patient == null) return;
            (int dbMin, int dbMax) = patientService.GetCutSettings(patient.ID);
            int minDepth = dbMin != 0 ? dbMin : patient.IdealCuttingDepth.x;
            int maxDepth = dbMax != 0 ? dbMax : patient.IdealCuttingDepth.y;
            view.ShowPatient(patient, minDepth, maxDepth);
        }

        public void Unbind()
        {
            view = null;
        }
    }
}
