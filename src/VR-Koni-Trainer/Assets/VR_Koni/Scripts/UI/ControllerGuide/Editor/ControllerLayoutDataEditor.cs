using UnityEditor;
using UnityEngine;

namespace VR_Koni.UI.ControllerGuide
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
                    "Schritt 1: Wähle unten eine Linie (Liste 1) oder einen Tasten-Anker (Liste 2) aus.\n" +
                    "Schritt 2: Klicke oben in der Bild-Vorschau, um die Startposition (für Linien) bzw. die Textposition (für Tasten-Anker) festzulegen.\n" +
                    "Schritt 3: Passe unten im Detailbereich die Eigenschaften nach Wunsch an.", 
                    MessageType.Info);

                // Slider for editor preview font size
                int anchorFontSize = EditorPrefs.GetInt("ControllerLayoutEditor_AnchorFontSize", 12);
                anchorFontSize = EditorGUILayout.IntSlider("Schriftgröße der Anker-Texte", anchorFontSize, 8, 30);
                EditorPrefs.SetInt("ControllerLayoutEditor_AnchorFontSize", anchorFontSize);

                EditorGUILayout.Space(5);

                // Reserve rect for image preview matching texture aspect ratio
                float aspect = (float)tex.width / tex.height;
                Rect rect = UnityEngine.GUILayoutUtility.GetAspectRect(aspect);

                // Draw the texture
                UnityEngine.GUI.DrawTexture(rect, tex, UnityEngine.ScaleMode.ScaleToFit);

                float texAspect = (float)tex.width / tex.height;

                // 1. Draw all leader lines
                for (int i = 0; i < data.leaderLines.Count; i++)
                {
                    var line = data.leaderLines[i];
                    float startX = rect.x + line.startPosition.x * rect.width;
                    float startY = rect.y + (1.0f - line.startPosition.y) * rect.height;

                    float endX = startX;
                    float endY = startY;

                    if (line.length > 0f)
                    {
                        float angleRad = line.rotation * Mathf.Deg2Rad;
                        float endNormalizedX = line.startPosition.x + Mathf.Cos(angleRad) * line.length;
                        float endNormalizedY = line.startPosition.y + Mathf.Sin(angleRad) * line.length * texAspect;

                        endX = rect.x + endNormalizedX * rect.width;
                        endY = rect.y + (1.0f - endNormalizedY) * rect.height;

                        float thickness = line.thickness <= 0f ? 2f : line.thickness;
                        
                        // Highlight selected line in green, others in black
                        bool isLineSelected = (selectedLineIndex == i);
                        UnityEditor.Handles.color = isLineSelected ? Color.green : Color.black;
                        UnityEditor.Handles.DrawAAPolyLine(thickness, new Vector3(startX, startY, 0f), new Vector3(endX, endY, 0f));
                        
                        // Draw line name at start point of line (subtle identifier in editor)
                        UnityEngine.GUIStyle lineNameStyle = new UnityEngine.GUIStyle();
                        lineNameStyle.normal.textColor = isLineSelected ? Color.green : Color.gray;
                        lineNameStyle.fontSize = 9;
                        lineNameStyle.alignment = TextAnchor.MiddleCenter;
                        UnityEngine.GUI.Label(new Rect(startX - 50, startY - 15, 100, 15), line.name, lineNameStyle);
                    }
                }

                // 2. Draw all mapped labels
                for (int i = 0; i < data.anchors.Count; i++)
                {
                    var anchor = data.anchors[i];
                    float labelX = rect.x + anchor.normalizedPosition.x * rect.width;
                    float labelY = rect.y + (1.0f - anchor.normalizedPosition.y) * rect.height;

                    bool isAnchorSelected = (selectedAnchorIndex == i);

                    UnityEngine.GUIStyle labelStyle = new UnityEngine.GUIStyle();
                    labelStyle.normal.textColor = isAnchorSelected ? Color.green : Color.black;
                    labelStyle.alignment = TextAnchor.MiddleCenter;
                    labelStyle.fontStyle = FontStyle.Bold;
                    labelStyle.fontSize = anchorFontSize;

                    UnityEngine.GUI.Label(new Rect(labelX - 100, labelY - 10, 200, 20), anchor.button.ToString(), labelStyle);
                }

                // Handle mouse click on preview image
                UnityEngine.Event e = UnityEngine.Event.current;
                if (e.type == UnityEngine.EventType.MouseDown && rect.Contains(e.mousePosition))
                {
                    float rx = Mathf.Clamp01((e.mousePosition.x - rect.x) / rect.width);
                    float ry = Mathf.Clamp01(1.0f - ((e.mousePosition.y - rect.y) / rect.height));

                    if (selectedLineIndex >= 0 && selectedLineIndex < data.leaderLines.Count)
                    {
                        SerializedProperty lineProp = leaderLinesProp.GetArrayElementAtIndex(selectedLineIndex);
                        lineProp.FindPropertyRelative("startPosition").vector2Value = new Vector2(rx, ry);
                        serializedObject.ApplyModifiedProperties();
                        e.Use();
                    }
                    else if (selectedAnchorIndex >= 0 && selectedAnchorIndex < data.anchors.Count)
                    {
                        SerializedProperty anchorProp = anchorsProp.GetArrayElementAtIndex(selectedAnchorIndex);
                        anchorProp.FindPropertyRelative("normalizedPosition").vector2Value = new Vector2(rx, ry);
                        serializedObject.ApplyModifiedProperties();
                        e.Use();
                    }
                }
            }

            EditorGUILayout.Space(10);

            // ==================== LIST 1: LEADER LINES ====================
            EditorGUILayout.LabelField("1. Linien Liste (Klicke auf Namen zum Auswählen/Platzieren):", EditorStyles.boldLabel);
            for (int i = 0; i < leaderLinesProp.arraySize; i++)
            {
                SerializedProperty lineProp = leaderLinesProp.GetArrayElementAtIndex(i);
                SerializedProperty nameProp = lineProp.FindPropertyRelative("name");

                EditorGUILayout.BeginHorizontal();

                // Selection button
                UnityEngine.GUIStyle selectStyle = new UnityEngine.GUIStyle(UnityEngine.GUI.skin.button);
                if (selectedLineIndex == i)
                {
                    selectStyle.normal.textColor = Color.green;
                    selectStyle.fontStyle = FontStyle.Bold;
                }

                string lineLabel = string.IsNullOrEmpty(nameProp.stringValue) ? $"Linie {i + 1}" : nameProp.stringValue;
                if (UnityEngine.GUILayout.Button(lineLabel, selectStyle, UnityEngine.GUILayout.Width(150)))
                {
                    selectedLineIndex = i;
                    selectedAnchorIndex = -1; // Deselect anchor
                }

                // Name field
                EditorGUILayout.PropertyField(nameProp, UnityEngine.GUIContent.none, UnityEngine.GUILayout.Width(150));

                UnityEngine.GUILayout.FlexibleSpace();

                if (UnityEngine.GUILayout.Button("Entfernen", UnityEngine.GUILayout.Width(75)))
                {
                    leaderLinesProp.DeleteArrayElementAtIndex(i);
                    selectedLineIndex = -1;
                    serializedObject.ApplyModifiedProperties();
                    EditorGUILayout.EndHorizontal();
                    break;
                }

                EditorGUILayout.EndHorizontal();
            }

            if (UnityEngine.GUILayout.Button("Neue Linie hinzufügen"))
            {
                leaderLinesProp.arraySize++;
                selectedLineIndex = leaderLinesProp.arraySize - 1;
                selectedAnchorIndex = -1;

                SerializedProperty newLine = leaderLinesProp.GetArrayElementAtIndex(selectedLineIndex);
                newLine.FindPropertyRelative("name").stringValue = $"Linie {leaderLinesProp.arraySize}";
                newLine.FindPropertyRelative("thickness").floatValue = 2f;
                newLine.FindPropertyRelative("length").floatValue = 0.1f;
                newLine.FindPropertyRelative("startPosition").vector2Value = new Vector2(0.5f, 0.5f);
                serializedObject.ApplyModifiedProperties();
            }

            EditorGUILayout.Space(10);

            // ==================== LIST 2: BUTTON ANCHORS ====================
            EditorGUILayout.LabelField("2. Tasten-Anker Liste (Klicke auf Namen zum Auswählen/Platzieren):", EditorStyles.boldLabel);

            for (int i = 0; i < anchorsProp.arraySize; i++)
            {
                SerializedProperty anchorProp = anchorsProp.GetArrayElementAtIndex(i);
                SerializedProperty buttonProp = anchorProp.FindPropertyRelative("button");
                SerializedProperty posProp = anchorProp.FindPropertyRelative("normalizedPosition");

                EditorGUILayout.BeginHorizontal();

                // Highlight selected button
                UnityEngine.GUIStyle selectStyle = new UnityEngine.GUIStyle(UnityEngine.GUI.skin.button);
                if (selectedAnchorIndex == i)
                {
                    selectStyle.normal.textColor = Color.green;
                    selectStyle.fontStyle = FontStyle.Bold;
                }

                string btnLabel = buttonProp.enumDisplayNames[buttonProp.enumValueIndex];
                if (UnityEngine.GUILayout.Button(btnLabel, selectStyle, UnityEngine.GUILayout.Width(180)))
                {
                    selectedAnchorIndex = i;
                    selectedLineIndex = -1; // Deselect line
                }

                // Dropdown to choose the button type
                EditorGUILayout.PropertyField(buttonProp, UnityEngine.GUIContent.none, UnityEngine.GUILayout.Width(150));

                // Position coordinate view
                EditorGUILayout.PropertyField(posProp, UnityEngine.GUIContent.none, UnityEngine.GUILayout.Width(150));

                UnityEngine.GUILayout.FlexibleSpace();

                if (UnityEngine.GUILayout.Button("Entfernen", UnityEngine.GUILayout.Width(75)))
                {
                    anchorsProp.DeleteArrayElementAtIndex(i);
                    selectedAnchorIndex = -1;
                    serializedObject.ApplyModifiedProperties();
                    EditorGUILayout.EndHorizontal();
                    break;
                }

                EditorGUILayout.EndHorizontal();
            }

            if (UnityEngine.GUILayout.Button("Neuen Tasten-Anker hinzufügen"))
            {
                anchorsProp.arraySize++;
                selectedAnchorIndex = anchorsProp.arraySize - 1;
                selectedLineIndex = -1;
                
                SerializedProperty newAnchor = anchorsProp.GetArrayElementAtIndex(selectedAnchorIndex);
                newAnchor.FindPropertyRelative("normalizedPosition").vector2Value = new Vector2(0.5f, 0.5f);
                serializedObject.ApplyModifiedProperties();
            }

            // ==================== DETAIL EDITORS ====================
            if (selectedLineIndex >= 0 && selectedLineIndex < leaderLinesProp.arraySize)
            {
                EditorGUILayout.Space(15);
                EditorGUILayout.LabelField($"Details für {data.leaderLines[selectedLineIndex].name}:", EditorStyles.boldLabel);
                EditorGUILayout.BeginVertical("box");

                SerializedProperty lineProp = leaderLinesProp.GetArrayElementAtIndex(selectedLineIndex);
                SerializedProperty nameProp = lineProp.FindPropertyRelative("name");
                SerializedProperty posProp = lineProp.FindPropertyRelative("startPosition");
                SerializedProperty lengthProp = lineProp.FindPropertyRelative("length");
                SerializedProperty rotProp = lineProp.FindPropertyRelative("rotation");
                SerializedProperty thicknessProp = lineProp.FindPropertyRelative("thickness");

                EditorGUILayout.PropertyField(nameProp, new GUIContent("Name der Linie"));
                EditorGUILayout.PropertyField(posProp, new GUIContent("Start-Koordinate (X/Y)"));
                
                lengthProp.floatValue = EditorGUILayout.Slider("Linien-Länge", lengthProp.floatValue, 0f, 0.5f);
                rotProp.floatValue = EditorGUILayout.Slider("Linien-Winkel (Grad)", rotProp.floatValue, 0f, 360f);
                thicknessProp.floatValue = EditorGUILayout.Slider("Linien-Breite (px)", thicknessProp.floatValue, 1f, 10f);

                EditorGUILayout.EndVertical();
            }
            else if (selectedAnchorIndex >= 0 && selectedAnchorIndex < anchorsProp.arraySize)
            {
                EditorGUILayout.Space(15);
                EditorGUILayout.LabelField($"Details für Tasten-Anker {data.anchors[selectedAnchorIndex].button}:", EditorStyles.boldLabel);
                EditorGUILayout.BeginVertical("box");

                SerializedProperty anchorProp = anchorsProp.GetArrayElementAtIndex(selectedAnchorIndex);
                SerializedProperty buttonProp = anchorProp.FindPropertyRelative("button");
                SerializedProperty posProp = anchorProp.FindPropertyRelative("normalizedPosition");

                EditorGUILayout.PropertyField(buttonProp, new GUIContent("Taste"));
                EditorGUILayout.PropertyField(posProp, new GUIContent("Text-Koordinate (X/Y)"));

                EditorGUILayout.EndVertical();
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
