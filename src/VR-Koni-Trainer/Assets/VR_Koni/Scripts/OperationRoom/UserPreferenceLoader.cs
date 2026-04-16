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

        private void Start()
        {
            GameObject[] PatientArray = GameObject.FindGameObjectsWithTag("Patient");

            foreach (GameObject patient in PatientArray)
            {
                float yTransition = patient.transform.position.y +
                                    (sessionService.CurrentUser?.Preferences?.PatientHeight ?? 0f);

                patient.transform.position = new Vector3(
                                                         patient.transform.position.x,
                                                         yTransition,
                                                         patient.transform.position.z
                                                        );
            }
        }
    }
}
