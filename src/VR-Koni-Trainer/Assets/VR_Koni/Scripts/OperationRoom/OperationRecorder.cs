using System;
using System.Security.Cryptography;
using UnityEngine;
using VR_Koni.Cutting;
using VR_Koni.UserData;

namespace VR_Koni.OperationRoom
{
    public class OperationRecorder : MonoBehaviour
    {
        [SerializeField] private ToolBehaviour tool;

        public event Action<SurgeryRecording> OnOperationDone;


        private SurgeryRecording currentSurgery;
        private bool lastToolState = false;
        public bool operationFinished = false;

        private void Start()
        {

            GameManager gameManager = GetComponent<GameManager>();
            if(gameManager == null)
            {
                GameObject[] list = GameObject.FindGameObjectsWithTag("GameController");
                foreach(GameObject item in list)
                {
                    if (item.TryGetComponent<GameManager>(out gameManager)) break;
                }
            }
            gameManager.RegisterNewOperationRecorder(this);


            tool.OnPointPositionsUpdateDone += OnToolPositionUpdate;
            DataManager dataManager = DataManager.Instance;
            if (dataManager.CurrentUser == null)
            {
                dataManager.LogInDebugUser();
            }
            byte[] b = new byte[4];

        }


        private void OnToolPositionUpdate()
        {
            if (!operationFinished)
            {
                if (lastToolState != tool.Active)
                {
                    ToolStateSwitch();
                }
                if (!operationFinished && tool.Active)
                {
                    currentSurgery.RecordFrame(tool);
                }
                lastToolState = tool.Active;
            }
            
            ValidateGripCollision();
        }
        
        private void ValidateGripCollision()
        {
            if (tool.OnGripKoniColliding())
            {
                AddGameOverReasonToSurgery(3);
            }
        }
        
        private void ToolStateSwitch()
        {
            Debug.Log("Tool State Switch");
            if (tool.Active)
            {
                currentSurgery ??= new SurgeryRecording(this); 
                currentSurgery.StartTimer();
                //DataManager.Instance.OperationStart();
                if (tool.Inside)
                {
                    AddGameOverReasonToSurgery(4);
                }
            }
            else if (currentSurgery.AtLeastOneInside)
            {
                Debug.Log("Turned Off");
                if (currentSurgery.AtLeastOneInside)
                {
                    if (tool.Inside)
                    {
                        AddGameOverReasonToSurgery(5);
                    }
                    currentSurgery.CaclulateDeepestPoint();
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
            DataManager.Instance.SaveNewSurgery(currentSurgery);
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
            currentSurgery ??= new SurgeryRecording(this);
            currentSurgery.AddGameOverReason(reason);
        }
    }
}
