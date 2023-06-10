using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.VisualScripting;
using UnityEngine;
using Valve.VR;

public class AccuracyTest : MonoBehaviour
{

    public SteamVR_TrackedObject TrackedObject;
    
    public SteamVR_Action_Boolean triggerAction;
    
    // filepath to write measuremtns into a csv file
    private string filePath;
    
    // Start is called before the first frame update
    void Start()
    {
        TrackedObject = GetComponent<SteamVR_TrackedObject>();
        
        // Specify the file path where you want to write the data
        filePath = Application.dataPath + "/ControllerData.csv";
        
        // Write header row to the CSV file
        WriteCSVLine("PositionX,PositionY,PositionZ,RotationX,RotationY,RotationZ");

    }

    // Update is called once per frame
    void Update()
    {
        if (TrackedObject.isValid)
        {
            // Get the position and rotation of the controller
            Vector3 position = TrackedObject.transform.position;
            Quaternion rotation = TrackedObject.transform.rotation;
            
            // Get Euler angles from the rotation Quaternion
            Vector3 eulerAngles = rotation.eulerAngles;
            
            //===== get single values =====
            
            // translation
            float posX = position.x;
            float posY = position.y;
            float posZ = position.z;
            
            // rotation
            float rotX = eulerAngles.x;
            float rotY = eulerAngles.y;
            float rotZ = eulerAngles.z;
            
            // Example: Log the position and rotation
            Debug.Log("Controller Position: " + position);
            Debug.Log("Controller Rotation: " + rotation);
            
            // Example: Log the Euler angles
            Debug.Log("Controller Euler Angles: " + eulerAngles);
            
            // Write the data to the CSV file
            WriteCSVLine(position.x.ToString(), position.y.ToString(), position.z.ToString(),
                eulerAngles.x.ToString(), eulerAngles.y.ToString(), eulerAngles.z.ToString());
        }
    }
    
    /// <summary>
    /// Method to write into a csv file
    /// </summary>
    /// <param name="values"></param>
    private void WriteCSVLine(params string[] values)
    {
        // Create or append to the file
        using (StreamWriter writer = new StreamWriter(filePath, true))
        {
            // Join the values with commas to form a CSV line
            string line = string.Join(",", values);

            // Write the line to the file
            writer.WriteLine(line);
        }
    }
}
