using UnityEngine;
using VContainer;
using VR_Koni.Core.Services;

namespace VR_Koni.OperationRoom
{
    public class UserPreferenceLoader : MonoBehaviour
    {
        private ISessionService sessionService;

        [Inject]
        public void Construct(ISessionService sessionService)
        {
            this.sessionService = sessionService;
        }

        public void Apply()
        {
            GameObject[] PatientArray = GameObject.FindGameObjectsWithTag("Patient");
            float patientHeight = sessionService.CurrentUser?.Preferences?.PatientHeight ?? 0f;

            foreach (GameObject patient in PatientArray)
            {
                float yTransition = patient.transform.position.y + patientHeight;

                patient.transform.position = new Vector3(
                                                         patient.transform.position.x,
                                                         yTransition,
                                                         patient.transform.position.z
                                                        );
            }
        }
    }
}
