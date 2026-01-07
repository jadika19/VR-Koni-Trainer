using UnityEngine;

namespace VR_Koni
{
    public class SimpleViewer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera previewCamera;
        [SerializeField] private Transform target;
        [SerializeField] private MeshRenderer rayMarchingVolumeRenderer;

        [Header("Orbit")]
        [SerializeField] private float rotationSpeed = 0.2f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        [Header("Zoom")]
        [SerializeField] private float zoomSpeed = 0.001f;
        [SerializeField] private float minDistance = 0.02f;
        [SerializeField] private float maxDistance = 0.1f;
        
        private float rotX = 0f;
        private float rotY = 0f;
        private float distance = 0.05f; 

        private void Start()
        {
            if (previewCamera == null) previewCamera = GetComponent<Camera>();
            
            ApplyTransform();
        }

        public void OrbitCamera(Vector3 deltaPosition)
        {
            rotX += deltaPosition.x * rotationSpeed;
            rotY -= deltaPosition.y * rotationSpeed;
            
            rotY = Mathf.Clamp(rotY, minPitch, maxPitch);

            ApplyTransform();
        }

        public void ZoomCamera(float delta)
        {
            distance += delta * zoomSpeed; 
            distance = Mathf.Clamp(distance, minDistance, maxDistance);

            ApplyTransform();
        }

        private void ApplyTransform()
        {
            if (target == null || previewCamera == null) return;
            
            Quaternion rot = Quaternion.Euler(rotY, rotX, 0f);
            previewCamera.transform.position = target.position + rot * new Vector3(0f, 0f, -distance);
            previewCamera.transform.LookAt(target);
        }

        public void SetViewActive(bool isActive)
        {
            if (rayMarchingVolumeRenderer != null)
            {
                rayMarchingVolumeRenderer.enabled = isActive;
            }

            if (previewCamera != null)
            {
                previewCamera.gameObject.SetActive(isActive);
                if (isActive) ApplyTransform();
            }
        }
    }
}
