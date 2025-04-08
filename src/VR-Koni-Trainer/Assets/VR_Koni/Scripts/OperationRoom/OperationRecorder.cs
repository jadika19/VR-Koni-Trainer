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
        private bool operationFinished = false;
        public const string FAILURE_TOOL_STILL_INSIDE = "Tool Still Inside";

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
        }
        private void ToolStateSwitch()
        {
            Debug.Log("Tool State Switch");
            if (tool.Active)
            {
                currentSurgery = new();
                currentSurgery.StartTimer();
                //DataManager.Instance.OperationStart();
                if (tool.Inside)
                {
                    currentSurgery.AddFailureReason(SurgeryRecording.FAILURE_INSIDE_WHEN_TURNED_ON);
                }
            }
            else if (currentSurgery.AtLeastOneInside)
            {
                Debug.Log("Turned Off");
                if (currentSurgery.AtLeastOneInside)
                {
                    if (tool.Inside)
                    {
                        Debug.Log(FAILURE_TOOL_STILL_INSIDE);
                        currentSurgery.AddFailureReason(FAILURE_TOOL_STILL_INSIDE);
                    }
                    operationFinished = true;
#if DEBUG
                    Debug.Log(currentSurgery.ToString());
#endif
                    DataManager.Instance.SaveNewSurgery(currentSurgery);
                    OnOperationDone?.Invoke(currentSurgery);
                    currentSurgery.CaclulateDeepestPoint();
                }
                operationFinished = true;
            }
        }
    }
}
