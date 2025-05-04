using TMPro;
using UnityEngine;
using VR_Koni.OperationRoom;

namespace VR_Koni.GUI.Results
{
    public class ResultLooseMenu : FadingMenu
    {
        [SerializeField] private TextMeshProUGUI[] MistakeTitles = new TextMeshProUGUI[5];
        [SerializeField] private TextMeshProUGUI[] MistakeDescriptions = new TextMeshProUGUI[5];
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
            if (sr.FailureReasons.Count == 0) return;
            for (int i = 0; i < MistakeTitles.Length; i++)
            {
                MistakeTitles[i].text = i < sr.FailureReasons.Count ? sr.FailureReasons[i] : "";
                MistakeDescriptions[i].text = "";
            }
        }
    }
}
