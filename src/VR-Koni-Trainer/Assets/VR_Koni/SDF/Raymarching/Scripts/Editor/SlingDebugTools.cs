using UnityEditor;
using UnityEngine;

namespace VR_Koni.SDF.Raymarching.Scripts.Editor
{
    /// <summary>
    /// Editor helpers for testing the sling SDF debug overlay (see test-sling.md).
    /// </summary>
    public static class SlingDebugTools
    {
        private const string MenuPath = "VR_Koni/SDF-Debug/Schlinge zur Koni bewegen";

        [MenuItem(MenuPath)]
        private static void MoveSelectedSlingToKoni()
        {
            foreach (GameObject go in Selection.gameObjects)
            {
                SDFSling sling = go.GetComponentInChildren<SDFSling>(true);
                if (sling == null || sling.KoniTransform == null)
                {
                    Debug.LogWarning($"'{go.name}' hat keine SDFSling-Komponente mit Koni-Referenz unter sich. " +
                                     "Bitte die Wurzel einer Schlingen-Instanz auswählen (z. B. Snare_15w15h).");
                    continue;
                }

                Transform root = go.transform;
                Vector3 offset = sling.KoniTransform.position - sling.transform.position;
                Undo.RecordObject(root, "Schlinge zur Koni bewegen");
                root.position += offset;
                Debug.Log($"'{go.name}' verschoben: SDF-Ursprung der Schlinge liegt jetzt auf der Koni " +
                          $"('{sling.KoniTransform.name}'). Rückgängig mit Strg+Z.");
            }
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateMoveSelectedSlingToKoni()
        {
            return Selection.gameObjects.Length > 0;
        }
    }
}
