using System;
using UnityEngine;
using VR_Koni.UserData;

namespace VR_Koni.OperationRoom
{
    public class OperationRecorder : MonoBehaviour
    {
        // Serialized Fields
        [SerializeField] private ToolBehaviour toolBehaviour;

        // Events
        public event Action<SurgeryRecording> OnOperationDone;

        // Private Fields
        private SurgeryRecording currentSurgery;
        private bool lastToolState;
        
        // Public Fields
        public bool operationFinished;

        private void Start()
        {
            GameManager.Instance.RegisterNewOperationRecorder(this);

            if (DataManager.Instance.CurrentUser == null)
                DataManager.Instance.LogInDebugUser();
        }

        private void Update()
        {
            OnToolPositionUpdate();
        }

        private void OnToolPositionUpdate()
        {
            if (operationFinished) return;

            if (lastToolState != toolBehaviour.Active)
                HandleToolStateSwitch();

            if (toolBehaviour.Active && toolBehaviour.Inside)
                currentSurgery.RecordFrame();

            lastToolState = toolBehaviour.Active;
            
            ValidateGripCollision();
        }
        
        private void ValidateGripCollision()
        {
            if (toolBehaviour.OnGripKoniColliding())
            {
                AddGameOverReasonToSurgery(3);
            }
        }
        
        private void HandleToolStateSwitch()
        {
            Debug.Log("Tool State Switch");

            if (toolBehaviour.Active)
            {
                currentSurgery ??= new SurgeryRecording(); 
                currentSurgery.StartTimer();

                if (toolBehaviour.Inside)
                    AddGameOverReasonToSurgery(4);
            }
            else if (currentSurgery.AtLeastOneInside)
            {
                Debug.Log("Turned Off");
                if (currentSurgery.AtLeastOneInside)
                {
                    if (toolBehaviour.Inside)
                    {
                        AddGameOverReasonToSurgery(5);
                    }
                    EndOperation();
                }
                
                operationFinished = true;
            }
        }

        public void EndOperation()
        {
            if (operationFinished) return;
            operationFinished = true;
#if DEBUG
            Debug.Log(currentSurgery.ToString());
#endif
            //DataManager.Instance.WriteSurgery(currentSurgery);
            OnOperationDone?.Invoke(currentSurgery);
        }
        
        /// <summary>
        /// Triggers a GameOverReason when the Sling is dropped, depending on conditions
        /// </summary>
        /// <param name="isActive">Activation state of sling</param>
        public void OnSnareDrop(bool isActive)
        {
            if (operationFinished) return;
            
            // When the sling is inside the donut
            if (currentSurgery?.FrameData[^1] is {Inside : true })
            {
                AddGameOverReasonToSurgery(6);
            }
            
            // When the sling is active
            if (isActive)
            {
                AddGameOverReasonToSurgery(8);
            }
            
        }

        /// <summary>
        /// Adds a GameOverReason to the current surgery. If current surgery is not set a new one is initialized
        /// </summary>
        /// <param name="reason">integer key of GameOverReason</param>
        public void AddGameOverReasonToSurgery(int reason)
        {
            currentSurgery ??= new SurgeryRecording();
            currentSurgery.AddGameOverReason(reason);
        }
    }
}
