using System;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using VR_Koni.UserData;

namespace VR_Koni.GUI.HeightAdjustment
{
    public class HeightAdjustmentButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private string tagToMove;
        [SerializeField] private float speed = 0.01f;
        [SerializeField] private string direction;

        private UserPreferences userPreferences;

        private bool isButtonHeld;
        private GameObject[] gameObjectsToMove = Array.Empty<GameObject>();


        /// <summary>
        /// <see cref="currrentOffset"/> The current offset relative to the scene object.
        /// </summary>
        private float currrentOffset;

        private void Update()
        {
            if (!isButtonHeld) return;

            foreach (GameObject obj in gameObjectsToMove)
            {
                Vector3 dirVec = direction == "up" ? Vector3.up : Vector3.down;
                if (tagToMove == "Player")
                {
                    CharacterController charController = obj.GetComponent<CharacterController>();
                    GameObject cameraOffset = obj.GetNamedChild("Camera Offset");

                    charController.height += (speed * Time.deltaTime * 1);
                    charController.center = new Vector3(charController.center.x,
                                                        charController.center.y - charController.height / 2,
                                                        charController.center.z);
                    cameraOffset.transform.Translate(speed * Time.deltaTime * dirVec, Space.World);
                }
                else
                {
                    obj.transform.Translate(speed * Time.deltaTime * dirVec, Space.World);
                }
            }
            
            switch (direction)
            {
                case "up":
                    currrentOffset += (speed * Time.deltaTime * 1);
                    break;
                    
                case "down":
                    currrentOffset -= (speed * Time.deltaTime * 1);
                    break;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            isButtonHeld = true;
            gameObjectsToMove = GameObject.FindGameObjectsWithTag(tagToMove);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isButtonHeld = false;
            
            switch (tagToMove)
            {
                case "Player":
                    DataManager.Instance.CurrentUser.Preferences.PersonHeight += currrentOffset;
                    DataManager.Instance.WriteOrUpdateUserPreferences();
                    break;
                
                case "Patient":
                    DataManager.Instance.CurrentUser.Preferences.PatientHeight += currrentOffset;
                    DataManager.Instance.WriteOrUpdateUserPreferences();
                    break;
            }

            currrentOffset = 0.0f;
        }
    }
}
