using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;

namespace VR_Koni.SDF.Raymarching.Scripts
{
    [ExecuteInEditMode]
    public class SDFDebugDrawer : MonoBehaviour
    {
        [HideInInspector] public bool isInitialized;
        public event Action OnInitialize;
        
        private struct DebugShape
        {
            public uint ID;
            public ISDFShape Shape;
            public float3 Position;
            public float4 Rotation;
            public float MatID;

            public DebugShape(uint id, ISDFShape shape, float3 position, float4 rotation, float matID)
            {
                ID = id;
                Shape = shape;
                Position = position;
                Rotation = rotation;
                MatID = matID;
            }
        }
        
        private uint nextId;
        private List<DebugShape> debugShapes = new List<DebugShape>();

        /// <summary>
        /// True while debug shapes are being rendered. Other components (e.g.
        /// RayMarchHelper) use this to gate their diagnostic logging.
        /// </summary>
        public static bool DebugRenderingActive { get; private set; }
        
        [Header("References")]
        [SerializeField] private Material rayMarchingMaterial;
        
        private ComputeBuffer debugShapeTypeIDsAmountBuffer;
        private ComputeBuffer debugPositionsBuffer;
        private ComputeBuffer debugRotationsBuffer;
        private ComputeBuffer debugMatIDsBuffer;
        private ComputeBuffer debugSphereParamsBuffer;
        private ComputeBuffer debugBoxParamsBuffer;
        private ComputeBuffer debugSlingParamsBuffer;
        
        public uint AddDebugShape(ISDFShape shape, float3 position, float4 rotation, float matID)
        {
            DebugShape debugShape = new DebugShape(nextId, shape, position, rotation, matID);
            debugShapes.Add(debugShape);
            RegenerateDebugSDFs();
            return nextId++;
        }

        public void RemoveDebugShape(uint id)
        {
            debugShapes.RemoveAll(s => s.ID == id);
            RegenerateDebugSDFs();
        }

        private void Awake()
        {
            // Bind valid placeholder buffers before the first frame is drawn — see
            // BindDummyDebugBuffers for why this must never be left unbound on Vulkan
            BindDummyDebugBuffers();

            if (isInitialized == false)
            {
                isInitialized = true;
                OnInitialize?.Invoke();
            }
        }

        private void Start()
        {
            RegenerateDebugSDFs();
        }

        private void OnDisable()
        {
            // Never leave the material with released/unbound debug buffers: on Vulkan,
            // EVERY StructuredBuffer declared in the shader must have something bound or
            // the entire draw call for that material is skipped — including the koni's
            // normal rendering and the cutout pass, which share this material
            SetDebugRenderingEnabled(false);
            CleanupDebugBuffers();
            BindDummyDebugBuffers();
        }

        private void OnDestroy()
        {
            // Do NOT rebind dummy buffers here (unlike OnDisable): the object is being
            // destroyed for good, so any buffer created now would never be released again
            // — a guaranteed GPU memory leak. If the renderer sharing this material lives
            // on the same GameObject (the normal setup), it is destroyed together with us
            // and stops drawing, so no dangling binding is ever observed.
            SetDebugRenderingEnabled(false);
            CleanupDebugBuffers();
        }

        private void SetDebugRenderingEnabled(bool enable)
        {
            // Scoped to this drawer's own material. A global (Shader.SetGlobalFloat)
            // was tried during investigation but leaks into every other material using
            // this shader (e.g. the 2D surgery-result preview in the statistics view)
            // and Unity never auto-resets globals when exiting play mode — the overlay
            // got stuck on and bled into unrelated views
            DebugRenderingActive = enable;
            if (rayMarchingMaterial != null)
            {
                rayMarchingMaterial.SetFloat("_SDFDebugActive", enable ? 1f : 0f);
            }
        }

        private void RegenerateDebugSDFs()
        {
            // Clear previous buffers
            CleanupDebugBuffers();

            if (rayMarchingMaterial == null)
            {
                return;
            }

            if (debugShapes.Count == 0 || !isActiveAndEnabled)
            {
                // No shapes to render: keep the material's buffer bindings valid (dummy
                // 1-element buffers) and just flip the flag off — see BindDummyDebugBuffers
                SetDebugRenderingEnabled(false);
                BindDummyDebugBuffers();
                return;
            }

            // Count shapes of each type
            uint[] shapeTypeAmounts = new uint[3]; // One count for each shape type (sphere, box, sling)
            
            foreach (DebugShape shape in debugShapes)
            {
                int typeIndex = (int)shape.Shape.ShapeType;
                shapeTypeAmounts[typeIndex]++;
            }

            // Create arrays for each type of shape parameters
            SDFShapes.SphereParams[] sphereParams = new SDFShapes.SphereParams[shapeTypeAmounts[(int)SDFShapes.ShapeType.Sphere]];
            SDFShapes.BoxParams[] boxParams = new SDFShapes.BoxParams[shapeTypeAmounts[(int)SDFShapes.ShapeType.Box]];
            SDFShapes.SlingParams[] slingParams = new SDFShapes.SlingParams[shapeTypeAmounts[(int)SDFShapes.ShapeType.Sling]];

            // Create arrays for positions, rotations, and material IDs (all shapes combined)
            int totalShapes = debugShapes.Count;
            float3[] positions = new float3[totalShapes];
            float4[] rotations = new float4[totalShapes];
            float[] matIDs = new float[totalShapes];

            // Fill parameter arrays by shape type
            // This must follow the SAME ORDER as in the shader: Sphere -> Box -> CutDisk -> Ring -> Sling
            int sphereIndex = 0, boxIndex = 0, slingIndex = 0;
            int globalIndex = 0;

            // First, add all spheres
            foreach (DebugShape shape in debugShapes.Where(s => s.Shape.ShapeType == SDFShapes.ShapeType.Sphere))
            {
                sphereParams[sphereIndex++] = (SDFShapes.SphereParams)shape.Shape;
                positions[globalIndex] = shape.Position;
                rotations[globalIndex] = shape.Rotation;
                matIDs[globalIndex] = shape.MatID;
                globalIndex++;
            }

            // Then add all boxes
            foreach (DebugShape shape in debugShapes.Where(s => s.Shape.ShapeType == SDFShapes.ShapeType.Box))
            {
                boxParams[boxIndex++] = (SDFShapes.BoxParams)shape.Shape;
                positions[globalIndex] = shape.Position;
                rotations[globalIndex] = shape.Rotation;
                matIDs[globalIndex] = shape.MatID;
                globalIndex++;
            }

            // Finally add all slings
            foreach (DebugShape shape in debugShapes.Where(s => s.Shape.ShapeType == SDFShapes.ShapeType.Sling))
            {
                slingParams[slingIndex++] = (SDFShapes.SlingParams)shape.Shape;
                positions[globalIndex] = shape.Position;
                rotations[globalIndex] = shape.Rotation;
                matIDs[globalIndex] = shape.MatID;
                globalIndex++;
            }

            // Create and set compute buffers
            debugShapeTypeIDsAmountBuffer = new ComputeBuffer(shapeTypeAmounts.Length, sizeof(uint));
            debugShapeTypeIDsAmountBuffer.SetData(shapeTypeAmounts);
            
            debugPositionsBuffer = new ComputeBuffer(positions.Length, sizeof(float) * 3);
            debugPositionsBuffer.SetData(positions);
            
            debugRotationsBuffer = new ComputeBuffer(rotations.Length, sizeof(float) * 4);
            debugRotationsBuffer.SetData(rotations);
            
            debugMatIDsBuffer = new ComputeBuffer(matIDs.Length, sizeof(float));
            debugMatIDsBuffer.SetData(matIDs);

            // Create type-specific parameter buffers. Always create and bind all of them —
            // Metal fails the whole draw call when a declared buffer is left unbound
            // (D3D11 tolerates it), so empty types get a 1-element dummy buffer
            debugSphereParamsBuffer = new ComputeBuffer(Mathf.Max(1, sphereParams.Length), sizeof(float)); // Only contains radius
            if (sphereParams.Length > 0)
            {
                debugSphereParamsBuffer.SetData(sphereParams);
            }

            debugBoxParamsBuffer = new ComputeBuffer(Mathf.Max(1, boxParams.Length), sizeof(float) * 3); // Contains halfDimensions (float3)
            if (boxParams.Length > 0)
            {
                debugBoxParamsBuffer.SetData(boxParams);
            }

            debugSlingParamsBuffer = new ComputeBuffer(Mathf.Max(1, slingParams.Length), sizeof(float) * 4); // Contains radius, xScale, boxHeight, extrusionHeight
            if (slingParams.Length > 0)
            {
                debugSlingParamsBuffer.SetData(slingParams);
            }

            // Bind buffers to this drawer's own material only (see SetDebugRenderingEnabled)
            rayMarchingMaterial.SetBuffer("_DebugShapeTypeIDsAmount", debugShapeTypeIDsAmountBuffer);
            rayMarchingMaterial.SetBuffer("_DebugPositions", debugPositionsBuffer);
            rayMarchingMaterial.SetBuffer("_DebugRotations", debugRotationsBuffer);
            rayMarchingMaterial.SetBuffer("_DebugMatIDs", debugMatIDsBuffer);
            rayMarchingMaterial.SetBuffer("_DebugSphereParams", debugSphereParamsBuffer);
            rayMarchingMaterial.SetBuffer("_DebugBoxParams", debugBoxParamsBuffer);
            rayMarchingMaterial.SetBuffer("_DebugSlingParams", debugSlingParamsBuffer);

            // Enable debug rendering
            SetDebugRenderingEnabled(true);
#if UNITY_EDITOR
            Debug.Log($"[SDFDebugDrawer] Debug-Rendering AN – {totalShapes} Shape(s) " +
                      $"(Sphere: {shapeTypeAmounts[0]}, Box: {shapeTypeAmounts[1]}, Sling: {shapeTypeAmounts[2]}) " +
                      $"auf Material '{rayMarchingMaterial.name}'.", this);
#endif
        }
        
        public void UpdatePosition(uint id, float3 position, float4 rotation)
        {
            // Find the shape with the given ID
            int listIndex = debugShapes.FindIndex(s => s.ID == id);
            if (listIndex == -1)
            {
                Debug.LogWarning($"No debug shape found with ID: {id}");
                return;
            }

            // Update the shape data in our list
            DebugShape shape = debugShapes[listIndex];
            shape.Position = position;
            shape.Rotation = rotation;
            debugShapes[listIndex] = shape;

            // If buffers aren't initialized, run full regeneration
            if (debugPositionsBuffer == null || debugRotationsBuffer == null)
            {
                RegenerateDebugSDFs();
                return;
            }

            // Calculate the correct buffer index based on shape type and order in shader
            // This must match the same ordering used in RegenerateDebugSDFs
            int bufferIndex = 0;
    
            // For each shape type that comes before this shape's type in the shader order,
            // add the count of shapes of that type
            for (int i = 0; i < (int)shape.Shape.ShapeType; i++)
            {
                bufferIndex += debugShapes.Count(s => s.Shape.ShapeType == (SDFShapes.ShapeType)i);
            }
    
            // Add the index within shapes of its type
            bufferIndex += debugShapes
                           .Where(s => s.Shape.ShapeType == shape.Shape.ShapeType)
                           .TakeWhile(s => s.ID != id)
                           .Count();

            // Create temporary arrays for the data update
            float3[] positionData = { position };
            float4[] rotationData = { rotation };

            // Update just the specific Position in the buffers
            debugPositionsBuffer.SetData(positionData, 0, bufferIndex, 1);
            debugRotationsBuffer.SetData(rotationData, 0, bufferIndex, 1);
        }
    
        /// <summary>
        /// Binds minimal (1-element) placeholder buffers to the material for all 7 debug
        /// slots. Vulkan requires every StructuredBuffer declared in the shader to have a
        /// valid binding at all times, regardless of whether the debug branch is actually
        /// taken at runtime (unlike D3D11, which tolerates an unbound SRV read). Without
        /// this, disabling the last debug shape leaves the material's declared buffers
        /// unbound and Vulkan silently skips every draw call using it — including the
        /// koni's normal rendering and the cutout pass, which share this material.
        /// </summary>
        private void BindDummyDebugBuffers()
        {
            if (rayMarchingMaterial == null) return;

            debugShapeTypeIDsAmountBuffer = new ComputeBuffer(3, sizeof(uint));
            debugShapeTypeIDsAmountBuffer.SetData(new uint[3]);

            debugPositionsBuffer = new ComputeBuffer(1, sizeof(float) * 3);
            debugRotationsBuffer = new ComputeBuffer(1, sizeof(float) * 4);
            debugMatIDsBuffer = new ComputeBuffer(1, sizeof(float));
            debugSphereParamsBuffer = new ComputeBuffer(1, sizeof(float));
            debugBoxParamsBuffer = new ComputeBuffer(1, sizeof(float) * 3);
            debugSlingParamsBuffer = new ComputeBuffer(1, sizeof(float) * 4);

            rayMarchingMaterial.SetBuffer("_DebugShapeTypeIDsAmount", debugShapeTypeIDsAmountBuffer);
            rayMarchingMaterial.SetBuffer("_DebugPositions", debugPositionsBuffer);
            rayMarchingMaterial.SetBuffer("_DebugRotations", debugRotationsBuffer);
            rayMarchingMaterial.SetBuffer("_DebugMatIDs", debugMatIDsBuffer);
            rayMarchingMaterial.SetBuffer("_DebugSphereParams", debugSphereParamsBuffer);
            rayMarchingMaterial.SetBuffer("_DebugBoxParams", debugBoxParamsBuffer);
            rayMarchingMaterial.SetBuffer("_DebugSlingParams", debugSlingParamsBuffer);
        }

        private void CleanupDebugBuffers()
        {
            if (debugShapeTypeIDsAmountBuffer != null)
            {
                debugShapeTypeIDsAmountBuffer.Release();
                debugShapeTypeIDsAmountBuffer = null;
            }
    
            if (debugPositionsBuffer != null)
            {
                debugPositionsBuffer.Release();
                debugPositionsBuffer = null;
            }
    
            if (debugRotationsBuffer != null)
            {
                debugRotationsBuffer.Release();
                debugRotationsBuffer = null;
            }
    
            if (debugMatIDsBuffer != null)
            {
                debugMatIDsBuffer.Release();
                debugMatIDsBuffer = null;
            }
    
            if (debugSphereParamsBuffer != null)
            {
                debugSphereParamsBuffer.Release();
                debugSphereParamsBuffer = null;
            }
    
            if (debugBoxParamsBuffer != null)
            {
                debugBoxParamsBuffer.Release();
                debugBoxParamsBuffer = null;
            }

            if (debugSlingParamsBuffer != null)
            {
                debugSlingParamsBuffer.Release();
                debugSlingParamsBuffer = null;
            }
        }
    }
}
