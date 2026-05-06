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
            view.ShowPatient(patientService.SelectedPatient);
        }

        public void Unbind()
        {
            view = null;
        }
    }
}
