using UnityEngine;
using VR_Koni.UserData;

[ExecuteInEditMode]
public class RayMarchHelper : MonoBehaviour
{
    [SerializeField] private Material rayMarchMaterial;

    [Header("Koni")]
    [SerializeField] public Transform object1;
    [SerializeField] private string obj1PosUniform = "_ObjectOnePos";
    [SerializeField] private string obj1RotUniform = "_ObjectOneRotQuat";
    [SerializeField] private string obj1WorldToBakeUniform = "_WorldToBakeObj1";

    [Header("Cutout")]
    [SerializeField] private Transform object2;
    [SerializeField] private string obj2PosUniform = "_ObjectTwoPos";
    [SerializeField] private string obj2RotUniform = "_ObjectTwoRotQuat";
    [SerializeField] private string obj2WorldToBakeUniform = "_WorldToBakeObj2";

    private Matrix4x4 bake1LocalToWorld;
    private bool bakeCaptured1;
    private bool bakeCaptured2;

    private Texture lastTex;

    private void Start()
    {
        ApplyPatientTextureIfNeeded();
        CaptureBakeTransforms();
    }

    public void CaptureBakeTransforms()
    {
        if (object1 != null)
        {
            bake1LocalToWorld = object1.localToWorldMatrix;
            bakeCaptured1 = true;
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

            if (bakeCaptured1)
            {
                Matrix4x4 worldToBake1 = bake1LocalToWorld * object1.worldToLocalMatrix;
                rayMarchMaterial.SetMatrix(obj1WorldToBakeUniform, worldToBake1);
            }
        }

        if (object2 != null)
        {
            rayMarchMaterial.SetVector(obj2PosUniform, object2.position);
            rayMarchMaterial.SetVector(obj2RotUniform, new Vector4(
                object2.rotation.x, object2.rotation.y, object2.rotation.z, object2.rotation.w));
        }

        ApplyPatientTextureIfNeeded();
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
