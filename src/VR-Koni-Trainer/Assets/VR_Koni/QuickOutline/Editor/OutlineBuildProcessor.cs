using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace VR_Koni.QuickOutline.Editor
{
    public class OutlineBuildProcessor : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        // Store original Read/Write states to restore after build
        private static Dictionary<string, bool> originalReadWriteStates = new Dictionary<string, bool>();

        public void OnPreprocessBuild(BuildReport report)
        {
            originalReadWriteStates.Clear();

            // Find all Outline components in the build scenes
            var meshesNeedingReadWrite = new HashSet<Mesh>();

            // Create a temporary empty scene so we can safely close build scenes
            // without hitting the "cannot unload last scene" error.
            var tempScene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                UnityEditor.SceneManagement.NewSceneMode.Additive);

            // Scan all scenes in build settings
            foreach (var scene in EditorBuildSettings. scenes)
            {
                if (! scene.enabled) continue;

                var sceneAsset = AssetDatabase. LoadAssetAtPath<SceneAsset>(scene.path);
                if (sceneAsset == null) continue;

                // We need to check prefabs and scene objects
                // For scene objects, we'll scan the scene
                var openScene = UnityEditor.SceneManagement.EditorSceneManager. OpenScene(
                                                                                          scene.path,
                                                                                          UnityEditor.SceneManagement.OpenSceneMode. Additive
                                                                                         );

                var outlines = Object.FindObjectsByType<Scripts.Outline>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var outline in outlines)
                {
                    CollectMeshesFromOutline(outline, meshesNeedingReadWrite);
                }

                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(openScene, true);
            }

            UnityEditor.SceneManagement.EditorSceneManager.CloseScene(tempScene, true);

            // Also scan all prefabs that have Outline components
            var prefabGuids = AssetDatabase.FindAssets("t: Prefab");
            foreach (var guid in prefabGuids)
            {
                var path = AssetDatabase. GUIDToAssetPath(guid);
                var prefab = AssetDatabase. LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                var outlines = prefab.GetComponentsInChildren<Scripts.Outline>(true);
                foreach (var outline in outlines)
                {
                    CollectMeshesFromOutline(outline, meshesNeedingReadWrite);
                }
            }

            // Enable Read/Write on collected meshes
            foreach (var mesh in meshesNeedingReadWrite)
            {
                var assetPath = AssetDatabase.GetAssetPath(mesh);
                if (string.IsNullOrEmpty(assetPath)) continue;

                var importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
                if (importer == null) continue;

                // Store original state
                if (!originalReadWriteStates.ContainsKey(assetPath))
                {
                    originalReadWriteStates[assetPath] = importer.isReadable;
                }

                // Enable Read/Write if not already enabled
                if (!importer. isReadable)
                {
                    Debug.Log($"[OutlineBuildProcessor] Enabling Read/Write on mesh: {assetPath}");
                    importer.isReadable = true;
                    importer.SaveAndReimport();
                }
            }
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            // Restore original Read/Write states after build
            foreach (var kvp in originalReadWriteStates)
            {
                var importer = AssetImporter.GetAtPath(kvp.Key) as ModelImporter;
                if (importer == null) continue;

                if (importer.isReadable != kvp.Value)
                {
                    Debug. Log($"[OutlineBuildProcessor] Restoring Read/Write state on mesh: {kvp.Key}");
                    importer.isReadable = kvp.Value;
                    importer.SaveAndReimport();
                }
            }

            originalReadWriteStates.Clear();
        }

        private void CollectMeshesFromOutline(Scripts.Outline outline, HashSet<Mesh> meshes)
        {
            var meshFilters = outline.GetComponentsInChildren<MeshFilter>(true);
            foreach (var mf in meshFilters)
            {
                if (mf.sharedMesh != null)
                {
                    meshes.Add(mf.sharedMesh);
                }
            }

            var skinnedRenderers = outline.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var smr in skinnedRenderers)
            {
                if (smr.sharedMesh != null)
                {
                    meshes.Add(smr.sharedMesh);
                }
            }
        }
    }
}
