using UnityEngine;
using VR_Koni.UserData;

[ExecuteInEditMode]
public class RayMarchHelper : MonoBehaviour {
    [SerializeField] private Material rayMarchMaterial;
    [SerializeField] private string positionUniformName;
    [SerializeField] private string rotationUniformName;
    [SerializeField] private Transform targetObject;

    private Texture lastTex;

    private void Start() {
        ApplyPatientTextureIfNeeded();
    }

    private void Update() {
        if (rayMarchMaterial != null && targetObject != null) {
            rayMarchMaterial.SetVector(positionUniformName, targetObject.position);
            rayMarchMaterial.SetVector(rotationUniformName, new Vector4(
                targetObject.rotation.x,
                targetObject.rotation.y,
                targetObject.rotation.z,
                targetObject.rotation.w));
        }
    }

    private void ApplyPatientTextureIfNeeded()
    {
        Texture2D tex = DataManager.Instance?.selectedPatient.CervixCancerTexture;
        if (tex != lastTex)
        {
            rayMarchMaterial.SetTexture("_CancerTex", tex);
            lastTex = tex;
        }
    }
}
