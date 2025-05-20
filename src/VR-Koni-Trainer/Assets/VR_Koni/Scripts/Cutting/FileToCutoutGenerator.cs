using System.IO;
using System.Text.Json.Nodes;
using EditorCools;
using UnityEngine;
using UnityEditor;
using VR_Koni.Cutting;
using VR_Koni.OperationRoom;
using System.Text.Json;
using System.Text.Json.Serialization;

public class FileToCutoutGenerator : MonoBehaviour
{

    [SerializeField] private GameObject operationObject;
    

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    public int cutAccuracy = 1000;

#if UNITY_EDITOR
    [Button]
    public void ChooseFileAndStartGeneration()
    {
        string jsonFilePath = EditorUtility.OpenFilePanel("Choose you SurgeryRecording JSON File", "", "json");
        SurgeryRecording recording = LoadSurgeryRecordingFromDisc(jsonFilePath);
        
        MeshCutter3D.CutMesh(recording, cutAccuracy:cutAccuracy);
        //WilpertGeneration.MainCuttingAndGeneration(recording);
    }
#endif
    
    private SurgeryRecording LoadSurgeryRecordingFromDisc(string jsonFilePath)
    {
        string dataJsonString = File.ReadAllText(jsonFilePath);
        JsonObject dataJson = JsonNode.Parse(dataJsonString) as JsonObject;

        JsonValue serializedData = dataJson["Serialized Data"].AsValue();
        string nestedJsonString = serializedData.GetValue<string>();
        
        
        SurgeryRecording recording = JsonSerializer.Deserialize<SurgeryRecording>(nestedJsonString, JsonSerializerOptions());
        recording.OperationObject = operationObject;

        return recording;
    }
    
    private static JsonSerializerOptions JsonSerializerOptions()
    {
        JsonSerializerOptions options = new JsonSerializerOptions();
        options.NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals;
        options.IgnoreReadOnlyProperties = true;
        options.IgnoreReadOnlyFields = true;
        options.IncludeFields = true;
        return options;
    }
}
