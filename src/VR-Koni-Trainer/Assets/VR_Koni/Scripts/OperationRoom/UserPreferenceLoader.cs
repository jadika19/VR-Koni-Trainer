using System;
using Unity.XR.CoreUtils;
using UnityEngine;
using VR_Koni.UserData;

namespace VR_Koni.OperationRoom
{
    public class UserPreferenceLoader : MonoBehaviour
    {
        void Start()
        {
            GameObject[] PatientArray = Array.Empty<GameObject>();
            GameObject[] PlayerArray = Array.Empty<GameObject>();

            PatientArray = GameObject.FindGameObjectsWithTag("Patient");
            PlayerArray = GameObject.FindGameObjectsWithTag("Player");

            foreach (GameObject patient in PatientArray)
            {
                float yTransition = patient.transform.position.y +
                                    DataManager.Instance.CurrentUser.Preferences.PatientHeight;

                patient.transform.position = new Vector3(patient.transform.position.x,
                                                         yTransition,
                                                         patient.transform.position.z);
            }

            foreach (GameObject player in PlayerArray)
            {
                CharacterController charController = player.GetComponent<CharacterController>();
                GameObject cameraOffset = player.GetNamedChild("Camera Offset");
                XROrigin xrOrigin = player.GetComponent<XROrigin>();

                charController.height += DataManager.Instance.CurrentUser.Preferences.PersonHeight;
                charController.center = new Vector3(charController.center.x,
                                                    charController.center.y - charController.height / 2,
                                                    charController.center.z);

                cameraOffset.transform.position = new Vector3(cameraOffset.transform.position.x,
                                                              cameraOffset.transform.position.y + 
                                                              DataManager.Instance.CurrentUser.Preferences.PersonHeight,
                                                              cameraOffset.transform.position.z);
                
                xrOrigin.CameraYOffset += DataManager.Instance.CurrentUser.Preferences.PersonHeight;
            }
        }
    }
}
