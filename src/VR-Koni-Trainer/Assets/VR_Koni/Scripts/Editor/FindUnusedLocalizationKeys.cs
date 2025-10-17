using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using Object = UnityEngine.Object;

public class FindUnusedLocalizationKeys : EditorWindow
{
    private const string TARGET_FOLDER_PATH = "Assets/VR_Koni";
    
    private HashSet<(string collectionName, long entryId)> m_UsedEntries;
    private Dictionary<(string collectionName, long entryId), List<string>> m_UsageLocations;
    private Vector2 scrollPosition;
    private Dictionary<(string collectionName, string key), bool> m_EntriesForDeletion;
    private bool showUsedEntries = false;
    private bool showUsageLocations = false;
    private string scanStatus = "";

    [MenuItem("Window/Localization/Find Unused Keys")]
    static void ShowWindow()
    {
        var window = GetWindow<FindUnusedLocalizationKeys>("Localization Cleanup");
        window.minSize = new Vector2(600, 500);
    }

    void OnEnable()
    {
        m_UsedEntries = new HashSet<(string collectionName, long entryId)>();
        m_UsageLocations = new Dictionary<(string collectionName, long entryId), List<string>>();
        m_EntriesForDeletion = new Dictionary<(string collectionName, string key), bool>();
    }

    void OnGUI()
    {
        GUILayout.Space(10);
        EditorGUILayout.HelpBox($"Scanning folder: {TARGET_FOLDER_PATH}", MessageType.Info);
        
        if (!string.IsNullOrEmpty(scanStatus))
        {
            EditorGUILayout.HelpBox(scanStatus, MessageType.Info);
        }
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Scan Project", GUILayout.Height(30)))
        {
            ScanProject();
        }

        if (GUILayout.Button("Delete Selected", GUILayout.Height(30)))
        {
            DeleteSelectedEntries();
        }
        
        if (GUILayout.Button("Select All Unused", GUILayout.Height(30)))
        {
            SelectAllUnusedEntries();
        }
        
        EditorGUILayout.EndHorizontal();

        showUsedEntries = EditorGUILayout.Toggle("Show Used Entries", showUsedEntries);
        showUsageLocations = EditorGUILayout.Toggle("Show Usage Locations", showUsageLocations);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Localization Entries:", EditorStyles.boldLabel);

        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        
        foreach(var collection in LocalizationEditorSettings.GetStringTableCollections())
        {
            EditorGUILayout.Space();
            
            int unusedCount = 0;
            foreach(var entry in collection.SharedData.Entries)
            {
                bool isUsed = m_UsedEntries.Contains((collection.TableCollectionName, entry.Id));
                if (!isUsed) unusedCount++;
            }
            
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Collection: {collection.TableCollectionName}", EditorStyles.boldLabel, GUILayout.ExpandWidth(true));
            EditorGUILayout.LabelField($"Unused: {unusedCount}", EditorStyles.boldLabel, GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();
            
            foreach(var entry in collection.SharedData.Entries)
            {
                bool isUsed = m_UsedEntries.Contains((collection.TableCollectionName, entry.Id));
                
                if (!isUsed || (isUsed && showUsedEntries))
                {
                    var key = (collection.TableCollectionName, entry.Key);
                    
                    if (!m_EntriesForDeletion.ContainsKey(key))
                    {
                        m_EntriesForDeletion[key] = false;
                    }

                    EditorGUILayout.BeginHorizontal();
                    
                    m_EntriesForDeletion[key] = EditorGUILayout.Toggle(m_EntriesForDeletion[key], GUILayout.Width(20));
                    
                    GUI.enabled = false;
                    EditorGUILayout.TextField($"{(isUsed ? "✓" : "✗")} {entry.Key}");
                    GUI.enabled = true;
                    
                    EditorGUILayout.EndHorizontal();
                    
                    if (showUsageLocations && isUsed)
                    {
                        var entryId = (collection.TableCollectionName, entry.Id);
                        if (m_UsageLocations.TryGetValue(entryId, out var locations))
                        {
                            EditorGUI.indentLevel++;
                            foreach (var location in locations)
                            {
                                EditorGUILayout.LabelField($"Used in: {location}", EditorStyles.miniLabel);
                            }
                            EditorGUI.indentLevel--;
                        }
                    }
                }
            }
        }
        
        EditorGUILayout.EndScrollView();
    }

    void SelectAllUnusedEntries()
    {
        foreach (var collection in LocalizationEditorSettings.GetStringTableCollections())
        {
            foreach (var entry in collection.SharedData.Entries)
            {
                bool isUsed = m_UsedEntries.Contains((collection.TableCollectionName, entry.Id));
                
                if (!isUsed)
                {
                    var key = (collection.TableCollectionName, entry.Key);
                    m_EntriesForDeletion[key] = true;
                }
            }
        }
        
        Repaint();
    }

    void ScanProject()
    {
        try
        {
            m_UsedEntries.Clear();
            m_UsageLocations.Clear();
            scanStatus = "Scanning in progress...";
            Repaint();
            
            var keyToEntryMap = new Dictionary<string, List<(string collectionName, long entryId)>>(StringComparer.OrdinalIgnoreCase);
            var tableRefMap = new Dictionary<string, (string collectionName, Guid collectionGuid)>();
            
            foreach (var collection in LocalizationEditorSettings.GetStringTableCollections())
            {
                var collectionName = collection.TableCollectionName;
                var collectionGuid = collection.SharedData.TableCollectionNameGuid;
                
                tableRefMap[collectionName] = (collectionName, collectionGuid);
                tableRefMap[$"GUID:{collectionGuid}"] = (collectionName, collectionGuid);
                
                foreach (var entry in collection.SharedData.Entries)
                {
                    AddToKeyMap(keyToEntryMap, entry.Key, collectionName, entry.Id);
                    AddToKeyMap(keyToEntryMap, entry.Id.ToString(), collectionName, entry.Id);
                }
            }
            
            ScanTextAssets(keyToEntryMap, tableRefMap);
            
            ScanGameObjectAssets(keyToEntryMap, tableRefMap);
            
            ScanScriptableObjects(keyToEntryMap, tableRefMap);
            
            scanStatus = $"Scan completed. Found {m_UsedEntries.Count} used entries.";
            Debug.Log($"Localization scan completed. Found {m_UsedEntries.Count} used entries.");
        }
        catch (Exception ex)
        {
            scanStatus = $"Error during scan: {ex.Message}";
            Debug.LogError($"Error during localization scan: {ex.Message}\n{ex.StackTrace}");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            Repaint();
        }
    }
    
    void AddToKeyMap(Dictionary<string, List<(string collectionName, long entryId)>> map, string key, string collectionName, long entryId)
    {
        if (string.IsNullOrEmpty(key)) return;
        
        if (!map.TryGetValue(key, out var list))
        {
            list = new List<(string, long)>();
            map[key] = list;
        }
        
        list.Add((collectionName, entryId));
    }

    void ScanGameObjectAssets(Dictionary<string, List<(string collectionName, long entryId)>> keyToEntryMap, 
                              Dictionary<string, (string collectionName, Guid collectionGuid)> tableRefMap)
    {
        var scenePaths = GetAllFilesInFolder(TARGET_FOLDER_PATH, "*.unity");
        string originalScene = null;

        try
        {
            if (EditorSceneManager.sceneCount > 0)
            {
                originalScene = EditorSceneManager.GetActiveScene().path;
            }
            
            EditorUtility.DisplayProgressBar("Scanning Project", "Scanning scenes...", 0f);
            
            for (int i = 0; i < scenePaths.Count; i++)
            {
                var scenePath = scenePaths[i];
                
                if (scenePath.StartsWith("Packages/") || scenePath.Contains("/Tests/"))
                {
                    continue;
                }
                
                try
                {
                    EditorUtility.DisplayProgressBar("Scanning Project", 
                        $"Scanning scene: {Path.GetFileNameWithoutExtension(scenePath)}", 
                        (float)i / scenePaths.Count);
                    
                    var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    
                    foreach (var rootObj in scene.GetRootGameObjects())
                    {
                        ScanGameObject(rootObj, keyToEntryMap, tableRefMap, scenePath);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"Could not scan scene {scenePath}: {ex.Message}");
                }
            }
            
            var prefabPaths = GetAllFilesInFolder(TARGET_FOLDER_PATH, "*.prefab");
            for (int i = 0; i < prefabPaths.Count; i++)
            {
                var prefabPath = prefabPaths[i];
                try
                {
                    EditorUtility.DisplayProgressBar("Scanning Project", 
                        $"Scanning prefab: {Path.GetFileNameWithoutExtension(prefabPath)}", 
                        (float)i / prefabPaths.Count);
                    
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    if (prefab != null)
                        ScanGameObject(prefab, keyToEntryMap, tableRefMap, prefabPath);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"Could not scan prefab {prefabPath}: {ex.Message}");
                }
            }
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalScene))
            {
                try
                {
                    EditorSceneManager.OpenScene(originalScene);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"Could not restore original scene: {ex.Message}");
                }
            }
        }
    }

    void ScanGameObject(GameObject go, Dictionary<string, List<(string collectionName, long entryId)>> keyToEntryMap, 
                       Dictionary<string, (string collectionName, Guid collectionGuid)> tableRefMap, string assetPath)
    {
        foreach (var component in go.GetComponentsInChildren<Component>(true))
        {
            if (component != null)
            {
                ExtractTableReferences(component, keyToEntryMap, tableRefMap, assetPath);
            }
        }
    }

    void ExtractTableReferences(Object unityObject, Dictionary<string, List<(string collectionName, long entryId)>> keyToEntryMap, 
                               Dictionary<string, (string collectionName, Guid collectionGuid)> tableRefMap, string assetPath)
    {
        if (unityObject == null)
            return;

        var so = new SerializedObject(unityObject);
        var itr = so.GetIterator();
        
        while (itr.Next(true))
        {
            if (itr.type == "LocalizedString")
            {
                var collectionNameProperty = itr.FindPropertyRelative("m_TableReference.m_TableCollectionName");
                if (collectionNameProperty == null) continue;
                
                var collectionName = collectionNameProperty.stringValue;
                if (string.IsNullOrEmpty(collectionName)) continue;
                
                if (!tableRefMap.TryGetValue(collectionName, out var tableRef))
                {
                    continue;
                }

                var key = itr.FindPropertyRelative("m_TableEntryReference.m_Key");
                var keyId = itr.FindPropertyRelative("m_TableEntryReference.m_KeyId");
                
                if (key == null || keyId == null) continue;

                string entryKey;
                if (keyId.longValue == 0)
                    entryKey = key.stringValue;
                else
                    entryKey = keyId.longValue.ToString();
                
                if (string.IsNullOrEmpty(entryKey)) continue;

                if (keyToEntryMap.TryGetValue(entryKey, out var entries))
                {
                    foreach (var entry in entries)
                    {
                        if (entry.collectionName == tableRef.collectionName)
                        {
                            var entryId = (tableRef.collectionName, entry.entryId);
                            
                            m_UsedEntries.Add(entryId);

                            if (!m_UsageLocations.TryGetValue(entryId, out var locations))
                            {
                                locations = new List<string>();
                                m_UsageLocations[entryId] = locations;
                            }
                            
                            locations.Add($"{assetPath} ({unityObject.GetType().Name})");
                            break;
                        }
                    }
                }
            }
        }
    }

    void ScanTextAssets(Dictionary<string, List<(string collectionName, long entryId)>> keyToEntryMap, 
                        Dictionary<string, (string collectionName, Guid collectionGuid)> tableRefMap)
    {
        Regex tableEntryRegex = new Regex(
            @"(?:table\s*=\s*[""'](?<table>[^""']+)[""'].*?entry\s*=\s*[""'](?<entry>[^""']+)[""'])|" +
            @"(?:entry\s*=\s*[""'](?<entry2>[^""']+)[""'].*?table\s*=\s*[""'](?<table2>[^""']+)[""'])",
            RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.Singleline);
        
        var extensions = new[] { "*.uxml", "*.uss", "*.cs", "*.json", "*.txt", "*.xml" };
        List<string> filePaths = new List<string>();
        
        foreach (var extension in extensions)
        {
            filePaths.AddRange(GetAllFilesInFolder(TARGET_FOLDER_PATH, extension));
        }
        
        for (int i = 0; i < filePaths.Count; i++)
        {
            var path = filePaths[i];
            EditorUtility.DisplayProgressBar("Scanning Project", 
                $"Scanning file: {Path.GetFileName(path)}", 
                (float)i / filePaths.Count);
                
            try
            {
                string content = File.ReadAllText(path);
                
                foreach (Match match in tableEntryRegex.Matches(content))
                {
                    string tableName = match.Groups["table"].Success ? match.Groups["table"].Value : match.Groups["table2"].Value;
                    string entryKey = match.Groups["entry"].Success ? match.Groups["entry"].Value : match.Groups["entry2"].Value;
                    
                    if (string.IsNullOrEmpty(tableName) || string.IsNullOrEmpty(entryKey))
                        continue;
                    
                    if (!tableRefMap.TryGetValue(tableName, out var tableRef))
                        continue;
                    
                    if (keyToEntryMap.TryGetValue(entryKey, out var entries))
                    {
                        foreach (var entry in entries)
                        {
                            if (entry.collectionName == tableRef.collectionName)
                            {
                                var entryId = (tableRef.collectionName, entry.entryId);
                                
                                m_UsedEntries.Add(entryId);
                                
                                if (!m_UsageLocations.TryGetValue(entryId, out var locations))
                                {
                                    locations = new List<string>();
                                    m_UsageLocations[entryId] = locations;
                                }
                                
                                int lineNumber = 1;
                                int pos = 0;
                                while (pos < match.Index && pos < content.Length)
                                {
                                    if (content[pos] == '\n')
                                        lineNumber++;
                                    pos++;
                                }
                                
                                locations.Add($"{path} (line {lineNumber})");
                                break;
                            }
                        }
                    }
                }
                
                foreach (var kvp in keyToEntryMap)
                {
                    string key = kvp.Key;
                    
                    if (key.Length < 3)
                        continue;
                        
                    if (content.Contains(key))
                    {
                        foreach (var entry in kvp.Value)
                        {
                            var entryId = (entry.collectionName, entry.entryId);
                            
                            m_UsedEntries.Add(entryId);
                            
                            if (!m_UsageLocations.TryGetValue(entryId, out var locations))
                            {
                                locations = new List<string>();
                                m_UsageLocations[entryId] = locations;
                            }
                            
                            locations.Add($"{path} (key match: {key})");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Error scanning file {path}: {ex.Message}");
            }
        }
    }

    void ScanScriptableObjects(Dictionary<string, List<(string collectionName, long entryId)>> keyToEntryMap, 
                               Dictionary<string, (string collectionName, Guid collectionGuid)> tableRefMap)
    {
        string[] guids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { TARGET_FOLDER_PATH });
        
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            
            EditorUtility.DisplayProgressBar("Scanning Project", 
                $"Scanning ScriptableObject: {Path.GetFileName(path)}", 
                (float)i / guids.Length);
                
            try
            {
                ScriptableObject so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (so != null)
                {
                    ExtractTableReferences(so, keyToEntryMap, tableRefMap, path);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Error scanning ScriptableObject {path}: {ex.Message}");
            }
        }
    }

    List<string> GetAllFilesInFolder(string folderPath, string searchPattern)
    {
        List<string> results = new List<string>();
        
        try
        {
            string fullFolderPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", folderPath));
            if (!Directory.Exists(fullFolderPath))
            {
                Debug.LogWarning($"Folder not found: {folderPath}");
                return results;
            }
            
            string[] files = Directory.GetFiles(fullFolderPath, searchPattern, SearchOption.AllDirectories);
            
            string projectPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..")) + Path.DirectorySeparatorChar;
            foreach (string file in files)
            {
                string relativePath = file.Replace(projectPath, "").Replace('\\', '/');
                results.Add(relativePath);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error searching for files: {ex.Message}");
        }
        
        return results;
    }

    void DeleteSelectedEntries()
    {
        var entriesToDelete = new List<(string collectionName, string key)>();
        
        foreach (var kvp in m_EntriesForDeletion)
        {
            if (kvp.Value)
            {
                entriesToDelete.Add(kvp.Key);
            }
        }
        
        if (entriesToDelete.Count == 0)
        {
            EditorUtility.DisplayDialog("No Entries Selected", "No entries were selected for deletion.", "OK");
            return;
        }

        if (!EditorUtility.DisplayDialog("Delete Entries",
            $"Are you sure you want to delete {entriesToDelete.Count} selected entries? This action cannot be undone.",
            "Yes", "No"))
        {
            return;
        }

        foreach (var collection in LocalizationEditorSettings.GetStringTableCollections())
        {
            var entriesToRemove = new List<SharedTableData.SharedTableEntry>();
            
            foreach (var entry in collection.SharedData.Entries)
            {
                var key = (collection.TableCollectionName, entry.Key);
                if (entriesToDelete.Contains(key))
                {
                    entriesToRemove.Add(entry);
                }
            }

            foreach (var entry in entriesToRemove)
            {
                collection.SharedData.RemoveKey(entry.Key);
                
                foreach (var locale in LocalizationEditorSettings.GetLocales())
                {
                    var table = collection.GetTable(locale.Identifier) as StringTable;
                    if (table != null)
                    {
                        table.RemoveEntry(entry.Key);
                        EditorUtility.SetDirty(table);
                    }
                }

                EditorUtility.SetDirty(collection.SharedData);
            }
        }

        AssetDatabase.SaveAssets();
        
        foreach (var key in entriesToDelete)
        {
            m_EntriesForDeletion.Remove(key);
        }
        
        EditorUtility.DisplayDialog("Success", $"{entriesToDelete.Count} entries were deleted successfully.", "OK");
        Repaint();
    }
}
