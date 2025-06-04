using UnityEngine;

[ExecuteInEditMode]
public class RayMarchHelper : MonoBehaviour {
    [SerializeField] private Material rayMarchMaterial;
    [SerializeField] private string positionUniformName;
    [SerializeField] private string rotationUniformName;
    [SerializeField] private Transform targetObject;

    void Update() {
        if (rayMarchMaterial != null && targetObject != null) {
            rayMarchMaterial.SetVector(positionUniformName, targetObject.position);
            rayMarchMaterial.SetVector(rotationUniformName, new Vector4(
                targetObject.rotation.x,
                targetObject.rotation.y,
                targetObject.rotation.z,
                targetObject.rotation.w));
        }
    }
}
