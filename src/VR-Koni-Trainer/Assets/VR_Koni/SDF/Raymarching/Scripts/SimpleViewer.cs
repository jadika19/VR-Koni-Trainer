using UnityEngine;

namespace VR_Koni.SDF.Raymarching.Scripts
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
        
        private float rotX = -90f;
        private float rotY = 30f;
        private float distance = 0.08f;
        private const float ROT_X_DONUT = -90f;
        private const float ROT_Y_DONUT = 30f;
        private const float ROT_X_CUTOUT = -90f;
        private const float ROT_Y_CUTOUT = 30f;

        private void Start()
        {
            if (previewCamera == null) previewCamera = GetComponent<Camera>();
            
            ApplyTransform();
        }
        
        private void LateUpdate()
        {
            if (previewCamera == null || target == null) return;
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
        
        public void SetTarget(Transform newTarget, bool resetOrbit = true)
        {
            if (newTarget == null)
            {
                Debug.LogWarning("SimpleViewer: newTarget is null");
                return;
            }

            target = newTarget;

            if (resetOrbit)
            {
                if (newTarget.name == "Donut")
                {
                    rotX = ROT_X_DONUT;
                    rotY = ROT_Y_DONUT;
                }
                else if (newTarget.name == "Cutout")
                {
                    rotX = ROT_X_CUTOUT;
                    rotY = ROT_Y_CUTOUT;
                }
                distance = Mathf.Clamp(distance, minDistance, maxDistance);
            }

            ApplyTransform();
        }

    }
}
