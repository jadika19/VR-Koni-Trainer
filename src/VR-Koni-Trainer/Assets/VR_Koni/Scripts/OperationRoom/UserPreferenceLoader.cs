using Unity.XR.CoreUtils;
using UnityEngine;
using VR_Koni.Domain;
using VR_Koni.UserData;

namespace VR_Koni.OperationRoom
{
    public class UserPreferenceLoader : MonoBehaviour
    {
        void Start()
        {
            GameObject[] PatientArray = GameObject.FindGameObjectsWithTag("Patient");

            foreach (GameObject patient in PatientArray)
            {
                float yTransition = patient.transform.position.y +
                                    DataManager.Instance.CurrentUser.Preferences.PatientHeight;

                patient.transform.position = new Vector3(
                                                         patient.transform.position.x,
                                                         yTransition,
                                                         patient.transform.position.z
                                                        );
            }
        }
    }
}
