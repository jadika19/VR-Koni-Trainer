using UnityEngine;
using VContainer;
using VR_Koni.Core.Services;

namespace VR_Koni.SDF.Raymarching.Scripts
{
    [ExecuteInEditMode]
    public class RayMarchHelper : MonoBehaviour
    {
        [SerializeField] private Material rayMarchMaterial;

        [Header("Koni")]
        [SerializeField] public Transform object1;
        [SerializeField] private string obj1PosUniform = "_ObjectOnePos";
        [SerializeField] private string obj1RotUniform = "_ObjectOneRotQuat";

        [Header("Cutout")]
        [SerializeField] private Transform object2;
        [SerializeField] private string obj2PosUniform = "_ObjectTwoPos";
        [SerializeField] private string obj2RotUniform = "_ObjectTwoRotQuat";

        [Header("Render Selection")]
        // x: use individual flags (0 = render both), y: render object 1, z: render object 2
        [SerializeField] private Vector3 renderFlags = new Vector3(0f, 1f, 1f);
        [SerializeField] private string renderFlagsUniform = "_RenderFlags";

        private Texture lastTex;
        private IPatientSelectionService patientService;

        [Inject]
        public void Construct(IPatientSelectionService patientService)
        {
            this.patientService = patientService;
        }

        private void Start()
        {
            ApplyPatientTextureIfNeeded();

            if (rayMarchMaterial == null)
            {
                Debug.LogError("[RayMarchHelper] Kein rayMarchMaterial zugewiesen – Koni kann nicht gerendert werden.", this);
            }
            if (object1 == null)
            {
                Debug.LogWarning("[RayMarchHelper] object1 (Koni-Transform) fehlt – _ObjectOnePos wird nie aktualisiert.", this);
            }
            if (object2 == null)
            {
                Debug.LogWarning("[RayMarchHelper] object2 (Cutout-Transform) fehlt – _ObjectTwoPos wird nie aktualisiert.", this);
            }
        }

        private void Update()
        {
            if (rayMarchMaterial == null) return;

            if (object1 != null)
            {
                rayMarchMaterial.SetVector(obj1PosUniform, object1.position);
                rayMarchMaterial.SetVector(obj1RotUniform, new Vector4(
                                                                       object1.rotation.x, object1.rotation.y, object1.rotation.z, object1.rotation.w));
            }

            if (object2 != null)
            {
                rayMarchMaterial.SetVector(obj2PosUniform, object2.position);
                rayMarchMaterial.SetVector(obj2RotUniform, new Vector4(
                                                                       object2.rotation.x, object2.rotation.y, object2.rotation.z, object2.rotation.w));
            }

            rayMarchMaterial.SetVector(renderFlagsUniform, renderFlags);

            ApplyPatientTextureIfNeeded();

            // Throttled diagnostics while the SDF debug overlay is active: koni position
            // and camera distance (the raymarcher culls everything beyond 3 m).
            // Editor-only and only while debug shapes are registered
#if UNITY_EDITOR
            if (Application.isPlaying && SDFDebugDrawer.DebugRenderingActive && Time.frameCount % 300 == 0)
            {
                Camera cam = Camera.main;
                string camInfo = "Kamera: unbekannt (Camera.main fehlt)";
                if (cam != null && object1 != null)
                {
                    float camDist = Vector3.Distance(cam.transform.position, object1.position);
                    camInfo = $"Kamera-Abstand zur Koni: {camDist:F2} m";
                    if (camDist > 3f)
                    {
                        camInfo += "  (>3 m: Raymarcher rendert hier NICHTS!)";
                    }
                }
                Debug.Log($"[RayMarchHelper] Koni-Pos: {(object1 != null ? object1.position.ToString() : "n/a")}, {camInfo}", this);
            }
#endif
        }

        public void ApplyPatientTextureIfNeeded()
        {
            if (patientService == null) return;

            Texture2D tex = patientService?.SelectedPatient?.CervixCancerTexture;
            if (tex != lastTex)
            {
                rayMarchMaterial.SetTexture("_CancerTex", tex);
                lastTex = tex;
            }
        }

        public void SetTexture(Texture2D texture)
        {
            lastTex = null;
            if (rayMarchMaterial == null) return;

            rayMarchMaterial.SetTexture("_CancerTex", texture);
            lastTex = texture;
        }

        public void RenderBoth() => renderFlags = new Vector3(0f, 1f, 1f);
        public void RenderOnlyObject1() => renderFlags = new Vector3(1f, 1f, 0f);
        public void RenderOnlyObject2() => renderFlags = new Vector3(1f, 0f, 1f);
    }
}
