using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using VR_Koni.OperationRoom;

namespace VR_Koni.GUI.Results
{
    public class ResultLoseMenu : FadingMenu
    {
        [SerializeField] private GameObject[] MistakeGroups = new GameObject[5];
        private GameObject operationRoomManager;

        private void OnEnable()
        {
            operationRoomManager = GameObject.Find("OperationRoomManager");
            if (operationRoomManager != null)
                operationRoomManager.GetComponent<OperationRecorder>().OnOperationDone += ShowMistakes;
        }

        private void OnDisable()
        {
            if (operationRoomManager != null)
                operationRoomManager.GetComponent<OperationRecorder>().OnOperationDone -= ShowMistakes;
        }

        private void ShowMistakes(SurgeryRecording sr)
        {
            int failureStartIndex = 0;
            if (sr.GameOverReason != 0)
            {   
                MistakeGroups[0].SetActive(true);
                MistakeGroups[0].transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = "Game Over Reason";
                MistakeGroups[0].transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = sr.GetGameOverReasonAsString();
                failureStartIndex = 1;
            }
                
            
            for (int i = 0; i < sr.FailureReasons.Count; i++)
            {
                 int currentIndex = i + failureStartIndex;
                 MistakeGroups[currentIndex].SetActive(true);
                 MistakeGroups[currentIndex].transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = $"Failure Reason: {sr.FailureReasons[i]}";
                 MistakeGroups[currentIndex].transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = sr.GetFailureReasonsAsString()[i];
            }
            
        }
    }
}
