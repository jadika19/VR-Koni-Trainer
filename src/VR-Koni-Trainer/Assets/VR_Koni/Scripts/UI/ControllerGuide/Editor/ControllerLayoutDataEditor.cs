using UnityEditor;
using UnityEngine;
using VR_Koni.UI.ControllerGuide;

namespace VR_Koni.UI.ControllerGuide.Editor
{
    [CustomEditor(typeof(ControllerLayoutData))]
    public class ControllerLayoutDataEditor : UnityEditor.Editor
    {
        private int selectedLineIndex = -1;
        private int selectedAnchorIndex = -1;

        public override void OnInspectorGUI()
        {
            ControllerLayoutData data = (ControllerLayoutData)target;

            serializedObject.Update();

            SerializedProperty controllerTypeProp = serializedObject.FindProperty("controllerType");
            SerializedProperty cleanTextureProp = serializedObject.FindProperty("cleanTexture");
            SerializedProperty leaderLinesProp = serializedObject.FindProperty("leaderLines");
            SerializedProperty anchorsProp = serializedObject.FindProperty("anchors");

            EditorGUILayout.PropertyField(controllerTypeProp);
            EditorGUILayout.PropertyField(cleanTextureProp);

            Texture2D tex = (Texture2D)cleanTextureProp.objectReferenceValue;

            if (tex != null)
            {
                EditorGUILayout.Space(10);
                EditorGUILayout.HelpBox(
                    "Step 1: Select a line (List 1) or a button anchor (List 2) below.\n" +
                    "Step 2: Click in the image preview above to set the start position (for lines) or text position (for button anchors).\n" +
                    "Step 3: Adjust the properties in the detail section below as desired.", 
                    MessageType.Info);

                // Slider for editor preview font size
                int anchorFontSize = EditorPrefs.GetInt("ControllerLayoutEditor_AnchorFontSize", 12);
                anchorFontSize = EditorGUILayout.IntSlider("Anchor Text Font Size", anchorFontSize, 8, 30);
                EditorPrefs.SetInt("ControllerLayoutEditor_AnchorFontSize", anchorFontSize);

                EditorGUILayout.Space(5);

                // Reserve rect for image preview matching texture aspect ratio
                float aspect = (float)tex.width / tex.height;
                Rect rect = GUILayoutUtility.GetAspectRect(aspect);

                // Draw the texture
                UnityEngine.GUI.DrawTexture(rect, tex, ScaleMode.ScaleToFit);

                float texAspect = (float)tex.width / tex.height;

                // 1. Draw all leader lines
                for (int i = 0; i < data.LeaderLines.Count; i++)
                {
                    ControllerLayoutData.LeaderLine line = data.LeaderLines[i];
                    float startX = rect.x + line.StartPosition.x * rect.width;
                    float startY = rect.y + (1.0f - line.StartPosition.y) * rect.height;

                    float endX;
                    float endY;

                    if (line.Length > 0f)
                    {
                        float angleRad = line.Rotation * Mathf.Deg2Rad;
                        float endNormalizedX = line.StartPosition.x + Mathf.Cos(angleRad) * line.Length;
                        float endNormalizedY = line.StartPosition.y + Mathf.Sin(angleRad) * line.Length * texAspect;

                        endX = rect.x + endNormalizedX * rect.width;
                        endY = rect.y + (1.0f - endNormalizedY) * rect.height;

                        float thickness = line.Thickness <= 0f ? 2f : line.Thickness;
                        
                        // Highlight selected line in green, others in black
                        bool isLineSelected = (selectedLineIndex == i);
                        Handles.color = isLineSelected ? Color.green : Color.black;
                        Handles.DrawAAPolyLine(thickness, new Vector3(startX, startY, 0f), new Vector3(endX, endY, 0f));
                        
                        // Draw line name at start point of line (subtle identifier in editor)
                        GUIStyle lineNameStyle = new GUIStyle();
                        lineNameStyle.normal.textColor = isLineSelected ? Color.green : Color.gray;
                        lineNameStyle.fontSize = 9;
                        lineNameStyle.alignment = TextAnchor.MiddleCenter;
                        UnityEngine.GUI.Label(new Rect(startX - 50, startY - 15, 100, 15), line.Name, lineNameStyle);
                    }
                }

                // 2. Draw all mapped labels
                for (int i = 0; i < data.Anchors.Count; i++)
                {
                    ControllerLayoutData.ButtonAnchor anchor = data.Anchors[i];
                    float labelX = rect.x + anchor.NormalizedPosition.x * rect.width;
                    float labelY = rect.y + (1.0f - anchor.NormalizedPosition.y) * rect.height;

                    bool isAnchorSelected = (selectedAnchorIndex == i);

                    GUIStyle labelStyle = new GUIStyle();
                    labelStyle.normal.textColor = isAnchorSelected ? Color.green : Color.black;
                    labelStyle.alignment = TextAnchor.MiddleCenter;
                    labelStyle.fontStyle = FontStyle.Bold;
                    labelStyle.fontSize = anchorFontSize;

                    UnityEngine.GUI.Label(new Rect(labelX - 100, labelY - 10, 200, 20), anchor.Button.ToString(), labelStyle);
                }

                // Handle mouse click on preview image
                Event e = Event.current;
                if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition))
                {
                    float rx = Mathf.Clamp01((e.mousePosition.x - rect.x) / rect.width);
                    float ry = Mathf.Clamp01(1.0f - ((e.mousePosition.y - rect.y) / rect.height));

                    if (selectedLineIndex >= 0 && selectedLineIndex < data.LeaderLines.Count)
                    {
                        SerializedProperty lineProp = leaderLinesProp.GetArrayElementAtIndex(selectedLineIndex);
                        lineProp.FindPropertyRelative("StartPosition").vector2Value = new Vector2(rx, ry);
                        serializedObject.ApplyModifiedProperties();
                        e.Use();
                    }
                    else if (selectedAnchorIndex >= 0 && selectedAnchorIndex < data.Anchors.Count)
                    {
                        SerializedProperty anchorProp = anchorsProp.GetArrayElementAtIndex(selectedAnchorIndex);
                        anchorProp.FindPropertyRelative("NormalizedPosition").vector2Value = new Vector2(rx, ry);
                        serializedObject.ApplyModifiedProperties();
                        e.Use();
                    }
                }
            }

            EditorGUILayout.Space(10);

            // ==================== LIST 1: LEADER LINES ====================
            EditorGUILayout.LabelField("1. Leader Lines List (Click on name to select/place):", EditorStyles.boldLabel);
            for (int i = 0; i < leaderLinesProp.arraySize; i++)
            {
                SerializedProperty lineProp = leaderLinesProp.GetArrayElementAtIndex(i);
                SerializedProperty nameProp = lineProp.FindPropertyRelative("Name");

                EditorGUILayout.BeginHorizontal();

                // Selection button
                GUIStyle selectStyle = new GUIStyle(UnityEngine.GUI.skin.button);
                if (selectedLineIndex == i)
                {
                    selectStyle.normal.textColor = Color.green;
                    selectStyle.fontStyle = FontStyle.Bold;
                }

                string lineLabel = string.IsNullOrEmpty(nameProp.stringValue) ? $"Line {i + 1}" : nameProp.stringValue;
                if (GUILayout.Button(lineLabel, selectStyle, GUILayout.Width(150)))
                {
                    selectedLineIndex = i;
                    selectedAnchorIndex = -1; // Deselect anchor
                }

                // Name field
                EditorGUILayout.PropertyField(nameProp, GUIContent.none, GUILayout.Width(150));

                GUILayout.FlexibleSpace();

                if (GUILayout.Button("Remove", GUILayout.Width(75)))
                {
                    leaderLinesProp.DeleteArrayElementAtIndex(i);
                    selectedLineIndex = -1;
                    serializedObject.ApplyModifiedProperties();
                    EditorGUILayout.EndHorizontal();
                    break;
                }

                EditorGUILayout.EndHorizontal();
            }

            if (GUILayout.Button("Add New Line"))
            {
                leaderLinesProp.arraySize++;
                selectedLineIndex = leaderLinesProp.arraySize - 1;
                selectedAnchorIndex = -1;

                SerializedProperty newLine = leaderLinesProp.GetArrayElementAtIndex(selectedLineIndex);
                newLine.FindPropertyRelative("Name").stringValue = $"Line {leaderLinesProp.arraySize}";
                newLine.FindPropertyRelative("Thickness").floatValue = 2f;
                newLine.FindPropertyRelative("Length").floatValue = 0.1f;
                newLine.FindPropertyRelative("StartPosition").vector2Value = new Vector2(0.5f, 0.5f);
                serializedObject.ApplyModifiedProperties();
            }

            EditorGUILayout.Space(10);

            // ==================== LIST 2: BUTTON ANCHORS ====================
            EditorGUILayout.LabelField("2. Button Anchors List (Click on name to select/place):", EditorStyles.boldLabel);

            for (int i = 0; i < anchorsProp.arraySize; i++)
            {
                SerializedProperty anchorProp = anchorsProp.GetArrayElementAtIndex(i);
                SerializedProperty buttonProp = anchorProp.FindPropertyRelative("Button");
                SerializedProperty posProp = anchorProp.FindPropertyRelative("NormalizedPosition");

                EditorGUILayout.BeginHorizontal();

                // Highlight selected button
                GUIStyle selectStyle = new GUIStyle(UnityEngine.GUI.skin.button);
                if (selectedAnchorIndex == i)
                {
                    selectStyle.normal.textColor = Color.green;
                    selectStyle.fontStyle = FontStyle.Bold;
                }

                string btnLabel = buttonProp.enumDisplayNames[buttonProp.enumValueIndex];
                if (GUILayout.Button(btnLabel, selectStyle, GUILayout.Width(180)))
                {
                    selectedAnchorIndex = i;
                    selectedLineIndex = -1; // Deselect line
                }

                // Dropdown to choose the button type
                EditorGUILayout.PropertyField(buttonProp, GUIContent.none, GUILayout.Width(150));

                // Position coordinate view
                EditorGUILayout.PropertyField(posProp, GUIContent.none, GUILayout.Width(150));

                GUILayout.FlexibleSpace();

                if (GUILayout.Button("Remove", GUILayout.Width(75)))
                {
                    anchorsProp.DeleteArrayElementAtIndex(i);
                    selectedAnchorIndex = -1;
                    serializedObject.ApplyModifiedProperties();
                    EditorGUILayout.EndHorizontal();
                    break;
                }

                EditorGUILayout.EndHorizontal();
            }

            if (GUILayout.Button("Add New Button Anchor"))
            {
                anchorsProp.arraySize++;
                selectedAnchorIndex = anchorsProp.arraySize - 1;
                selectedLineIndex = -1;
                
                SerializedProperty newAnchor = anchorsProp.GetArrayElementAtIndex(selectedAnchorIndex);
                newAnchor.FindPropertyRelative("NormalizedPosition").vector2Value = new Vector2(0.5f, 0.5f);
                serializedObject.ApplyModifiedProperties();
            }

            // ==================== DETAIL EDITORS ====================
            if (selectedLineIndex >= 0 && selectedLineIndex < leaderLinesProp.arraySize)
            {
                EditorGUILayout.Space(15);
                EditorGUILayout.LabelField($"Details for {data.LeaderLines[selectedLineIndex].Name}:", EditorStyles.boldLabel);
                EditorGUILayout.BeginVertical("box");

                SerializedProperty lineProp = leaderLinesProp.GetArrayElementAtIndex(selectedLineIndex);
                SerializedProperty nameProp = lineProp.FindPropertyRelative("Name");
                SerializedProperty posProp = lineProp.FindPropertyRelative("StartPosition");
                SerializedProperty lengthProp = lineProp.FindPropertyRelative("Length");
                SerializedProperty rotProp = lineProp.FindPropertyRelative("Rotation");
                SerializedProperty thicknessProp = lineProp.FindPropertyRelative("Thickness");

                EditorGUILayout.PropertyField(nameProp, new GUIContent("Line Name"));
                EditorGUILayout.PropertyField(posProp, new GUIContent("Start Coordinate (X/Y)"));
                
                lengthProp.floatValue = EditorGUILayout.Slider("Line Length", lengthProp.floatValue, 0f, 0.5f);
                rotProp.floatValue = EditorGUILayout.Slider("Line Angle (Degrees)", rotProp.floatValue, 0f, 360f);
                thicknessProp.floatValue = EditorGUILayout.Slider("Line Thickness (px)", thicknessProp.floatValue, 1f, 10f);

                EditorGUILayout.EndVertical();
            }
            else if (selectedAnchorIndex >= 0 && selectedAnchorIndex < anchorsProp.arraySize)
            {
                EditorGUILayout.Space(15);
                EditorGUILayout.LabelField($"Details for Button Anchor {data.Anchors[selectedAnchorIndex].Button}:", EditorStyles.boldLabel);
                EditorGUILayout.BeginVertical("box");

                SerializedProperty anchorProp = anchorsProp.GetArrayElementAtIndex(selectedAnchorIndex);
                SerializedProperty buttonProp = anchorProp.FindPropertyRelative("Button");
                SerializedProperty posProp = anchorProp.FindPropertyRelative("NormalizedPosition");

                EditorGUILayout.PropertyField(buttonProp, new GUIContent("Button"));
                EditorGUILayout.PropertyField(posProp, new GUIContent("Text Coordinate (X/Y)"));

                EditorGUILayout.EndVertical();
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
