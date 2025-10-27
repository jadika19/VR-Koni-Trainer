using System;
using DocumentFormat.OpenXml.Spreadsheet;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Helper;
using VR_Koni.UserData;
using Color = UnityEngine.Color;

namespace VR_Koni.UI.Views.HeightAdjustment.Scripts
{
    public class HeightAdjustment : UIManager
    {
        [SerializeField] private string tagToMove;
        [SerializeField] private float speed = 0.01f;

        private UserPreferences userPreferences;
    
        private VisualElement upButton;
        private VisualElement downButton;

        private bool isButtonHeld;
        private string currentDirection;
        private GameObject[] gameObjectsToMove = Array.Empty<GameObject>();
        private float currentOffset;
    
        public override void SetupVisualElements(VisualElement rootElement)
        {
            upButton = rootElement.Q<VisualElement>("HeightUp");
            downButton = rootElement.Q<VisualElement>("HeightDown");

            if (upButton == null || downButton == null)
                Debug.LogError("HeightAdjustmentManager: Buttons not found in UXML!");
        }
    
        public override void SubscribeToEvents()
        {
            upButton.RegisterCallback<PointerDownEvent>(OnUpButtonDown);
            upButton.RegisterCallback<PointerUpEvent>(OnButtonUp);

            downButton.RegisterCallback<PointerDownEvent>(OnDownButtonDown);
            downButton.RegisterCallback<PointerUpEvent>(OnButtonUp);
        }
    
        public override void UnsubscribeFromEvents()
        {
            upButton.UnregisterCallback<PointerDownEvent>(OnUpButtonDown);
            upButton.UnregisterCallback<PointerUpEvent>(OnButtonUp);

            downButton.UnregisterCallback<PointerDownEvent>(OnDownButtonDown);
            downButton.UnregisterCallback<PointerUpEvent>(OnButtonUp);
        }
    
        public override void ResetViewSelections()
        {
            isButtonHeld = false;
            currentOffset = 0f;
        }
        
        private void OnUpButtonDown(PointerDownEvent evt)
        {
            upButton.AddToClassList("active");
            StartMovement("up");
        }
        private void OnDownButtonDown(PointerDownEvent evt)
        {
            downButton.AddToClassList("active");
            StartMovement("down");
        }
        private void OnButtonUp(PointerUpEvent evt)
        {
            upButton.RemoveFromClassList("active");
            downButton.RemoveFromClassList("active");
            StopMovement();
        }
    
        private void StartMovement(string direction)
        {
            isButtonHeld = true;
            currentDirection = direction;
            gameObjectsToMove = GameObject.FindGameObjectsWithTag(tagToMove);
        }
    
        private void StopMovement()
        {
            isButtonHeld = false;

            UserPreferences prefs = DataManager.Instance.CurrentUser.Preferences;
            switch (tagToMove)
            {
                case "Player":
                    prefs.PersonHeight += currentOffset;
                    break;
                case "Patient":
                    prefs.PatientHeight += currentOffset;
                    break;
            }
            DataManager.Instance.WriteCurrentUserPreferences();

            currentOffset = 0f;
        }
    
        private void Update()
        {
            if (!isButtonHeld) return;

            Vector3 dirVec = currentDirection == "up" ? Vector3.up : Vector3.down;

            foreach (GameObject obj in gameObjectsToMove)
            {
                switch (tagToMove)
                {
                    case "Player":
                        GameObject cameraOffset = obj.GetNamedChild("Camera Offset");
                        cameraOffset.transform.Translate(speed * Time.deltaTime * dirVec, Space.World);
                        break;
                    case "Patient":
                        obj.transform.Translate(speed * Time.deltaTime * dirVec, Space.World);
                        break;
                }
            }

            currentOffset += (speed * Time.deltaTime * (currentDirection == "up" ? 1 : -1));
        }
    }
}
