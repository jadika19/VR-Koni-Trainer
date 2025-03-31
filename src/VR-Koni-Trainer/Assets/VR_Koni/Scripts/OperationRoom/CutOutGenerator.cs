using System;
using System.Threading.Tasks;
using UnityEngine;
using VR_Koni.Cutting;
using VR_Koni.OperationRoom;
using VR_Koni.UserData;

public class CutOutGenerator : MonoBehaviour
{
    public event Action<SurgeryRecording> OnCutOutGenerated;
    [SerializeField] private GameObject generatedCutout;
    [SerializeField] private GameObject remainingObject;

    private void Start()
    {
        GetComponent<OperationRecorder>().OnOperationDone += StartGeneratingCutout;
    }

    private void OnDisable()
    {
        GetComponent<OperationRecorder>().OnOperationDone -= StartGeneratingCutout;
    }

    public void StartGeneratingCutout(SurgeryRecording surgeryData)
    {
            try
            {
                GenerateCutout(surgeryData);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error in GenerateCutout: {ex.Message}\n{ex.StackTrace}");
            }
            DataManager.Instance.SaveSurgeryRecordingObjectsToDisc(surgeryData);
            OnCutOutGenerated?.Invoke(surgeryData);
    }
    private void GenerateCutout(SurgeryRecording surgeryData)
    {
        (remainingObject, generatedCutout) = WilpertGeneration.MainCuttingAndGeneration(surgeryData);
        surgeryData.OperationObject.SetActive(false);
        surgeryData.CutOut = generatedCutout;
        surgeryData.Remainings = remainingObject;
    }
}
