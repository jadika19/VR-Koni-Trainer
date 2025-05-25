using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VR_Koni.ElectroSnare;
using VR_Koni.OperationRoom;
using VR_Koni.UserData;

namespace VR_Koni.GUI.Results
{
    public class ResultVictoryMenu : FadingMenu
    {
        [SerializeField] private TextMeshProUGUI labelLletzScore;
        [SerializeField] private TextMeshProUGUI labelMaxDepth;
        [SerializeField] private TextMeshProUGUI labelContactDuration;
        [SerializeField] private float cutoutScale;

        private GameObject cutoutObject;

        private GameObject operationRoomManager;

        private void OnEnable()
        {
            operationRoomManager = GameObject.Find("OperationRoomManager");
            if (operationRoomManager != null)
            {
                operationRoomManager.GetComponent<OperationRecorder>().OnOperationDone += SetResults;
                operationRoomManager.GetComponent<CutOutGenerator>().OnCutOutGenerated += SetCutout;
            }
        }

        private void OnDisable()
        {
            if (operationRoomManager != null)
            {
                operationRoomManager.GetComponent<OperationRecorder>().OnOperationDone -= SetResults;
                operationRoomManager.GetComponent<CutOutGenerator>().OnCutOutGenerated -= SetCutout;
            }

        }

        private void SetResults(SurgeryRecording sr)
        {
            Surgery s = DataManager.Instance.LastSurgery;

            labelLletzScore.text = s.LLETZ.ToString();
            labelMaxDepth.text = s.MaxDepthInMM.ToString("F3") + " mm";
            labelContactDuration.text = s.ContactTime.ToString("F3") + " s";
        }
        private void SetCutout(SurgeryRecording sr)
        {
            if (!sr.CutOut) return;
            cutoutObject = sr.CutOut;
            cutoutObject.transform.eulerAngles = new Vector3(0f, 0f, 0f);
            cutoutObject.transform.localScale = new Vector3(cutoutScale, cutoutScale, cutoutScale);
            //cutoutObject.GetComponent<XRGrabInteractable>().enabled = true;
            MoveToPoint mtp = cutoutObject.AddComponent<MoveToPoint>();
            mtp.snapToTransform = GameObject.Find("CancerCutoutParent").transform;
            mtp.snapToInitialPosition = false;
            mtp.applyRotation = false;

        }

        private void Update()
        {
            if (cutoutObject)
                cutoutObject.transform.Rotate(Vector3.up, 15 * Time.deltaTime);
            //cutoutObject.transform.RotateAround(cutoutObject.GetComponent<Renderer>().bounds.center, Vector3.up, 15 * Time.deltaTime);
        }
    }
}
