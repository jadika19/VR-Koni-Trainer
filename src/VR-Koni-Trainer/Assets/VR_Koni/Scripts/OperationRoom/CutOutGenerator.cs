using System;
using System.Threading.Tasks;
using CSGV1;
using UnityEngine;
using VR_Koni.Cutting;
using VR_Koni.OperationRoom;
using VR_Koni.UserData;
using VR_Koni.CancerScreenshot;

public class CutOutGenerator : MonoBehaviour
{
    public event Action<SurgeryRecording> OnCutOutGenerated;
    [SerializeField] private GameObject generatedCutout;
    [SerializeField] private GameObject remainingObject;
    
    public MeshGenerationMode generationMode=MeshGenerationMode.ConstructiveSolidGeometry;
    public int CutAccuracy=1000;

    private CSG csg;

    public enum MeshGenerationMode
    {
        WilpertGeneration,
        ConstructiveSolidGeometry
    }

    private void Start()
    {
        GetComponent<OperationRecorder>().OnOperationDone += StartGeneratingCutout;
        if (generationMode == MeshGenerationMode.ConstructiveSolidGeometry)
        {
            PreloadCSG();
        }
    }

    private void PreloadCSG()
    {
        GameObject objectToCut = GameObject.FindGameObjectWithTag("Snare").GetComponent<ToolBehaviour>().operationObject;
        csg = MeshCutter3D.ConvertToCSGWithTransform(objectToCut);
    }

    private void OnDisable()
    {
        GetComponent<OperationRecorder>().OnOperationDone -= StartGeneratingCutout;
    }

    public void StartGeneratingCutout(SurgeryRecording surgeryData)
    {
        try
        {
            if(surgeryData.GameOverReason == 0)
             GenerateCutout(surgeryData);
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error in GenerateCutout: {ex.Message}\n{ex.StackTrace}");
        }
        // DataManager.Instance.SaveSurgeryRecordingObjectsToDisc(surgeryData);
        OnCutOutGenerated?.Invoke(surgeryData);
    }
    private void GenerateCutout(SurgeryRecording surgeryData)
    {
        switch(generationMode)
        {
            case MeshGenerationMode.WilpertGeneration:
                (remainingObject, generatedCutout) = WilpertGeneration.MainCuttingAndGeneration(surgeryData);
                break;
            
            case MeshGenerationMode.ConstructiveSolidGeometry:
                (remainingObject, generatedCutout) = MeshCutter3D.CutMesh(surgeryData, csg, CutAccuracy);
                break;
            
            default:
                (remainingObject, generatedCutout) = MeshCutter3D.CutMesh(surgeryData, csg, CutAccuracy);
                break;
        }

        surgeryData.OperationObject.SetActive(false);
        surgeryData.CutOut = generatedCutout;
        surgeryData.Remainings = remainingObject;
    }
}
