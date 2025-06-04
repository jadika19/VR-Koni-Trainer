using System;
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
        [HideInInspector] public bool isInitialized = false;
        
        // Reference to the global SDF debug drawer
        [SerializeField] private SDFDebugDrawer debugDrawer;
    
        // Toggle for enabling/disabling this shape's debug visualization
        [SerializeField] private bool debugEnabled = true;
        [SerializeField] private bool showAABB = false;
    
        // Shape parameters
        private ISDFShape shape;
        private float matID;
    
        // Tracking ID assigned by the debug drawer
        private uint shapeID = uint.MaxValue;
    
        // Flag to track if this shape is currently registered with the drawer
        private bool isRegistered = false;
    
        /// <summary>
        /// Initialize the debugger with shape data
        /// </summary>
        public void Initialize()
        {
            isInitialized = true;
            RegisterShape();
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
                if (debugEnabled && !isRegistered)
                {
                    RegisterShape();
                }
                else if (!debugEnabled && isRegistered)
                {
                    UnregisterShape();
                }
            }
        }
    
        private void OnEnable()
        {
            if (isInitialized && debugEnabled && shape != null)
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
        
            // Re-register if needed
            if (wasRegistered && debugEnabled)
            {
                RegisterShape();
            }
        }
    
        private void RegisterShape()
        {
            if (debugDrawer == null || shape == null) return;
        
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
            if (!showAABB || shape == null)
            {
                return;
            }
            
            DrawAABBGizmo();
        }
        
        private void DrawAABBGizmo()
        {
            // Transform the AABB to world space with rotation and position
            SDFShapes.AABB AABB = shape.getAABB().Transform(transform.rotation, transform.position);
            
            // Calculate center and size for the gizmo
            Vector3 center = new Vector3(
                                         (AABB.min.x + AABB.max.x) * 0.5f,
                                         (AABB.min.y + AABB.max.y) * 0.5f,
                                         (AABB.min.z + AABB.max.z) * 0.5f
                                        );
            
            Vector3 size = new Vector3(
                                       AABB.max.x - AABB.min.x,
                                       AABB.max.y - AABB.min.y,
                                       AABB.max.z - AABB.min.z
                                      );
            
            // Set color and draw the AABB
            Gizmos.color = Color.green;
            Gizmos.DrawCube(center, size);
        }
    }
}
