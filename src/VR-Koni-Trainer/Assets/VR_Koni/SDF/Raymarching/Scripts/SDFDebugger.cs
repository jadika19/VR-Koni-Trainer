using Unity.Mathematics;
using UnityEngine;

namespace VR_Koni.SDF.Raymarching.Scripts
{
    /// <summary>
    /// Component that manages a single SDF shape's debug visualization.
    /// Attach this to any GameObject to visualize its SDF shape in the shader.
    /// </summary>
    [ExecuteInEditMode]
    public class SDFDebugger : MonoBehaviour
    {
        [HideInInspector] public bool isInitialized;
        
        // Reference to the global SDF debug drawer
        [SerializeField] private SDFDebugDrawer debugDrawer;
    
        // Toggle for enabling/disabling this shape's debug visualization
        [SerializeField] private bool debugEnabled;
        [SerializeField] private bool showAABB;
    
        // Shape parameters
        private ISDFShape shape;
        private float matID;
    
        // Tracking ID assigned by the debug drawer
        private uint shapeID = uint.MaxValue;
    
        // Flag to track if this shape is currently registered with the drawer
        private bool isRegistered;
    
        /// <summary>
        /// Initialize the debugger with shape data
        /// </summary>
        public void Initialize()
        {
            isInitialized = true;
            if (enabled && debugEnabled)
            {
                RegisterShape();
            }
        }

        private void Awake()
        {
            if(debugDrawer == null)
            {
                enabled = false;
                return;
            }

            if (debugDrawer.isInitialized)
            {
                isInitialized = true;
            }
            else
            {
                debugDrawer.OnInitialize += Initialize;
            }
        }
        
        private void OnValidate()
        {
            if (isInitialized && shape != null)
            {
                if (enabled && debugEnabled && !isRegistered)
                {
                    RegisterShape();
                }
                else if ((!enabled || !debugEnabled) && isRegistered)
                {
                    UnregisterShape();
                }
            }
            else if (enabled && debugEnabled)
            {
                Debug.LogWarning($"[SDFDebugger] '{name}': debug enabled but not ready – " +
                                 $"initialized={isInitialized}, shape={(shape != null ? "ok" : "MISSING")}, " +
                                 $"drawer={(debugDrawer != null ? "ok" : "MISSING")}.", this);
            }
        }
    
        private void OnEnable()
        {
            // isRegistered check prevents duplicate registrations (each one would add
            // a stale shape to the drawer that can never be removed again)
            if (isInitialized && debugEnabled && shape != null && !isRegistered)
            {
                RegisterShape();
            }
        }
    
        private void OnDisable()
        {
            if (isRegistered)
            {
                UnregisterShape();
            }
        }
    
        private void OnDestroy()
        {
            if (isRegistered)
            {
                UnregisterShape();
            }
        }
    
        private void Update()
        {
            if (isInitialized && isRegistered)
            {
                debugDrawer.UpdatePosition(shapeID, transform.position, GetRotationAsFloat4());

                // Throttled diagnostics: correlate this shape's world position with the
                // koni so a missing overlay can be attributed (wrong position vs. shader).
                // Editor-only and only while a shape is registered (= Debug Enabled)
#if UNITY_EDITOR
                if (Application.isPlaying && Time.frameCount % 300 == 0)
                {
                    string koniInfo = "";
                    if (TryGetComponent(out SDFSling sling) && sling.KoniTransform != null)
                    {
                        float cm = Vector3.Distance(transform.position, sling.KoniTransform.position) * 100f;
                        koniInfo = $", distance to koni: {cm:F1} cm";
                    }
                    Debug.Log($"[SDFDebugger] '{name}' registered (ID {shapeID}), " +
                              $"world pos: {transform.position}{koniInfo}", this);
                }
#endif
            }
        }
    
        /// <summary>
        /// Updates the shape parameters
        /// </summary>
        public void UpdateShape(ISDFShape newShape, float materialID)
        {
            bool wasRegistered = isRegistered;
        
            // Unregister old shape if needed
            if (wasRegistered)
            {
                UnregisterShape();
            }
        
            // Update shape data
            shape = newShape;
            matID = materialID;

            // Register (again). Also handles the first assignment arriving after this
            // debugger was already initialized — the normal order during scene load
            if (enabled && debugEnabled && (wasRegistered || isInitialized))
            {
                RegisterShape();
            }
        }
    
        private void RegisterShape()
        {
            if (debugDrawer == null || shape == null)
            {
                Debug.LogWarning($"[SDFDebugger] '{name}': registration failed – " +
                                 $"drawer={(debugDrawer != null ? "ok" : "MISSING (set the reference in the inspector!)")}, " +
                                 $"shape={(shape != null ? "ok" : "MISSING")}.", this);
                return;
            }

            shapeID = debugDrawer.AddDebugShape(shape, transform.position, GetRotationAsFloat4(), matID);
            isRegistered = true;
        }
    
        private void UnregisterShape()
        {
            if (debugDrawer == null || !isRegistered || shapeID == uint.MaxValue) return;
        
            debugDrawer.RemoveDebugShape(shapeID);
            isRegistered = false;
            shapeID = uint.MaxValue;
        }
    
        private float4 GetRotationAsFloat4()
        {
            Quaternion q = transform.rotation;
            return new float4(q.x, q.y, q.z, q.w);
        }
        
        private void OnDrawGizmos()
        {
            if (!enabled || !showAABB || shape == null)
            {
                return;
            }
            
            DrawAABBGizmo();
        }
        
        private void DrawAABBGizmo()
        {
            // Transform the AABB to world space with Rotation and Position
            SDFShapes.AABB aabb = shape.GetAABB().Transform(transform.rotation, transform.position);
            
            // Calculate center and size for the gizmo
            Vector3 center = new Vector3(
                                         (aabb.min.x + aabb.max.x) * 0.5f,
                                         (aabb.min.y + aabb.max.y) * 0.5f,
                                         (aabb.min.z + aabb.max.z) * 0.5f
                                        );
            
            Vector3 size = new Vector3(
                                       aabb.max.x - aabb.min.x,
                                       aabb.max.y - aabb.min.y,
                                       aabb.max.z - aabb.min.z
                                      );
            
            // Set color and draw the AABB
            Gizmos.color = Color.green;
            Gizmos.DrawCube(center, size);
        }
    }
}
