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

                // Always move the sling's own prefab instance root, never the raw selection —
                // a broad selection (e.g. a room object) must not drag the koni along
                GameObject instanceRoot = PrefabUtility.GetNearestPrefabInstanceRoot(sling.gameObject);
                Transform root = instanceRoot != null ? instanceRoot.transform : sling.transform;

                if (sling.KoniTransform.IsChildOf(root))
                {
                    Debug.LogWarning($"Abbruch bei '{go.name}': Die Koni hängt unter dem zu bewegenden Objekt.");
                    continue;
                }

                Undo.RecordObject(root, "Schlinge zur Koni bewegen");
                // Target just above the koni dome (dome top ≈ 2.1 cm above its origin),
                // so the loop dips into the dome without burying the koni in the instrument
                Vector3 target = sling.KoniTransform.position + (sling.KoniTransform.up * 0.02f);
                root.position += target - sling.transform.position;
                Debug.Log($"'{root.name}' zur Koni bewegt. Rückgängig mit Strg+Z.");
            }
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateMoveSelectedSlingToKoni()
        {
            return Selection.gameObjects.Length > 0;
        }

        [MenuItem("VR_Koni/SDF-Debug/Debug-Overlay zurücksetzen (Material-Reset)")]
        private static void ResetDebugOverlay()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/VR_Koni/SDF/Raymarching/Materials/RayMarcherMat.mat");
            if (mat == null)
            {
                Debug.LogError("RayMarcherMat.mat nicht gefunden.");
                return;
            }

            mat.SetInt("_DebugEnabled", 0);
            Debug.Log("Debug-Overlay deaktiviert (_DebugEnabled=0). Die Koni sollte wieder normal rendern. " +
                      "Zum erneuten Aktivieren: Debug Enabled an einer Schlinge aus- und wieder anhaken.");
        }
    }
}
