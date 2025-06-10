/*
using UnityEngine;
using UnityEditor;
using VR_Koni.SDF.Raymarching.Scripts;

[CustomEditor(typeof(SDFTextureGenerator))]
public class SDFTextureGeneratorEditor : Editor
{
    private bool showVisualizationOptions = true;
    
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        
        SDFTextureGenerator generator = (SDFTextureGenerator)target;
        
        // Draw the default inspector up to Visualization section
        DrawPropertiesExcluding(serializedObject, "m_Script", "_boundsColor", "_showBoundsWhenSelected", "_alwaysShowBounds");
        
        // Draw visualization options in a foldout
        EditorGUILayout.Space();
        showVisualizationOptions = EditorGUILayout.Foldout(showVisualizationOptions, "Visualization Options", true);
        if (showVisualizationOptions)
        {
            EditorGUI.indentLevel++;
            
            // Draw visualization properties
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_boundsColor"), new GUIContent("Bounds Color"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_showBoundsWhenSelected"), new GUIContent("Show When Selected"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_alwaysShowBounds"), new GUIContent("Always Show Bounds"));
            
            EditorGUI.indentLevel--;
        }
        
        EditorGUILayout.Space();
        
        // Draw volume size readout
        SerializedProperty minProp = serializedObject.FindProperty("_volumeMin");
        SerializedProperty maxProp = serializedObject.FindProperty("_volumeMax");
        Vector3 size = maxProp.vector3Value - minProp.vector3Value;
        
        EditorGUILayout.LabelField("Volume Size", $"{size.x:F2} × {size.y:F2} × {size.z:F2} units");
        
        // Add a regenerate button that works in play mode
        if (Application.isPlaying)
        {
            EditorGUILayout.Space();
            if (GUILayout.Button("Regenerate SDF Texture", GUILayout.Height(30)))
            {
                generator.ForceRegenerate();
            }
        }
        else
        {
            EditorGUILayout.HelpBox("Enter Play Mode to generate the SDF texture.", MessageType.Info);
        }
        
        // Display memory usage information if in play mode
        if (Application.isPlaying)
        {
            int resolution = serializedObject.FindProperty("_textureResolution").intValue;
            float memorySizeMB = (resolution * resolution * resolution * 4) / (1024f * 1024f);
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Estimated Texture Memory:", $"{memorySizeMB:F2} MB (RFloat format)");
        }
        
        serializedObject.ApplyModifiedProperties();
        
        // Force a scene view update when inspector values change
        if (GUI.changed)
        {
            SceneView.RepaintAll();
        }
    }
}
*/
