using System;
using System.Threading.Tasks;
using UnityEngine;
using VR_Koni.Cutting;
using VR_Koni.OperationRoom;

public class CutOutGenerator : MonoBehaviour
{
    public static event Action<GameObject,GameObject>? OnCutOutGenerated;
    [SerializeField]private GameObject _generatedCutout;
    [SerializeField] private GameObject _remainingObject;

    private void Start()
    {
        OperationRecorder.OnOperationDone += GenerateCutout;
    }

    private void OnDisable()
    {
        OperationRecorder.OnOperationDone -= GenerateCutout;
    }

    public void StartGeneratingCutout(SurgeryRecording surgeryData)
    {
        Task.Run(() =>
        {
            try
            {
                GenerateCutout(surgeryData);
            }
            catch (Exception ex)
            {
                Debug.Log($"Error in GenerateCutout: {ex.Message}\n{ex.StackTrace}");
            }
        });
    }
    private void GenerateCutout(SurgeryRecording surgeryData)
    {
        (_remainingObject, _generatedCutout) = WilpertGeneration.MainCuttingAndGeneration(surgeryData);
        Destroy(surgeryData.OperationObject);
        OnCutOutGenerated?.Invoke(_generatedCutout,_remainingObject);
    }
}
