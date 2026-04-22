using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using VContainer;
using VR_Koni.Domain;

namespace VR_Koni.SDF.Raymarching.Scripts
{
    public class SDFTextureGenerator : MonoBehaviour
    {
        [Header("Texture Settings")]
        [SerializeField] private int _longestDimensionResolution = 256; // Resolution for the longest dimension
        
        [Header("Visualization")]
        [SerializeField] private Color _boundsColor = new Color(0.2f, 0.8f, 0.2f, 0.5f);
        [SerializeField] private bool _showBoundsWhenSelected = true;
        [SerializeField] private bool _alwaysShowBounds = false;
        [SerializeField] private Transform koniTransform;
        
        [Header("References")]
        public ComputeShader sdfCompute;
        public Material rayMarchingMaterial;
        
        private RenderTexture sdfTexture;
        private ComputeBuffer volumeBuffer;
        private Vector3 _volumeMin;
        private Vector3 _volumeMax;
        private Vector3Int _textureResolution;
        private ComputeBuffer sphereParamsBuffer;
        private ComputeBuffer boxParamsBuffer;
        private ComputeBuffer slingParamsBuffer;
        private ComputeBuffer positionsBuffer;
        private ComputeBuffer rotationsBuffer;
        private bool isDirty = true;
        private bool write = true;
        
        // Data to be set from external script
        private List<SurgeryFrame> _recordedFrames = new List<SurgeryFrame>();
        private ISDFShape _sdfShape;
        private GameManager gameManager;

        [Inject]
        public void Construct(GameManager gameManager)
        {
            this.gameManager = gameManager;
        }
        
        // Properties with change detection
        public int longestDimensionResolution 
        { 
            get => _longestDimensionResolution; 
            set { _longestDimensionResolution = Mathf.Clamp(value, 32, 512); MarkDirty(); } 
        }

        public float Volume { get; private set; }
        
        private void OnValidate()
        {
            // Validate values
            _longestDimensionResolution = Mathf.Clamp(_longestDimensionResolution, 32, 512);

            // Mark as dirty when inspector values change during play mode
            if (Application.isPlaying)
            {
                MarkDirty();
            }
        }

        // Draw the bounds of the SDF volume in the Scene view
        private void OnDrawGizmos()
        {
            if (_alwaysShowBounds)
            {
                DrawVolumeBounds();
            }
        }

        // Draw bounds only when the object is selected
        private void OnDrawGizmosSelected()
        {
            if (_showBoundsWhenSelected)
            {
                DrawVolumeBounds();
            }
        }

        // Helper method to draw the volume bounds using debug lines
        private void DrawVolumeBounds()
        {
            if (_volumeMin == Vector3.zero && _volumeMax == Vector3.zero)
                return;

            // Since positions are already in world space, use them directly
            Vector3 min = _volumeMin;
            Vector3 max = _volumeMax;
    
            // Calculate the 8 corners of the bounding box in world space
            Vector3[] corners = new Vector3[8]
            {
                new Vector3(min.x, min.y, min.z), // 0: min corner
                new Vector3(max.x, min.y, min.z), // 1: +X
                new Vector3(max.x, max.y, min.z), // 2: +X +Y
                new Vector3(min.x, max.y, min.z), // 3: +Y
                new Vector3(min.x, min.y, max.z), // 4: +Z
                new Vector3(max.x, min.y, max.z), // 5: +X +Z
                new Vector3(max.x, max.y, max.z), // 6: max corner
                new Vector3(min.x, max.y, max.z)  // 7: +Y +Z
            };
    
            // Set line color
            Color originalColor = Gizmos.color;
            Gizmos.color = _boundsColor;
    
            // Draw the 12 edges of the bounding box
            // Bottom face (Z = min.z)
            Gizmos.DrawLine(corners[0], corners[1]); // min to +X
            Gizmos.DrawLine(corners[1], corners[2]); // +X to +X+Y
            Gizmos.DrawLine(corners[2], corners[3]); // +X+Y to +Y
            Gizmos.DrawLine(corners[3], corners[0]); // +Y to min
    
            // Top face (Z = max.z)
            Gizmos.DrawLine(corners[4], corners[5]); // +Z to +X+Z
            Gizmos.DrawLine(corners[5], corners[6]); // +X+Z to max
            Gizmos.DrawLine(corners[6], corners[7]); // max to +Y+Z
            Gizmos.DrawLine(corners[7], corners[4]); // +Y+Z to +Z
    
            // Vertical edges connecting bottom and top faces
            Gizmos.DrawLine(corners[0], corners[4]); // min to +Z
            Gizmos.DrawLine(corners[1], corners[5]); // +X to +X+Z
            Gizmos.DrawLine(corners[2], corners[6]); // +X+Y to max
            Gizmos.DrawLine(corners[3], corners[7]); // +Y to +Y+Z
    
            // Restore original color
            Gizmos.color = originalColor;
        }
        
        private void MarkDirty()
        {
            isDirty = true;
        }

        private void MarkNonWrite()
        {
            write = false;
        }

        private void MarkWrite()
        {
            write = true;
        }
        
        private void Update()
        {
            // Check if we need to regenerate the texture
            if (isDirty && Application.isPlaying && _recordedFrames.Count > 0 && _sdfShape != null)
            {
                CleanupResources();
                RegenerateSDFTexture();
                isDirty = false;
            }
        }
        
        private void OnEnable()
        {
            rayMarchingMaterial.SetVector("_SDFVolumeMin", Vector4.zero);
            rayMarchingMaterial.SetVector("_SDFVolumeMax", Vector4.zero);
            rayMarchingMaterial.SetTexture("_SDFTexture", null);
            
            // Mark dirty when enabled to ensure generation on enable
            MarkDirty();
        }
        
        private void OnDisable()
        {
            // Clean up resources when disabled
            CleanupResources();
        }
        
        private void OnDestroy()
        {
            // Clean up resources when destroyed
            CleanupResources();
        }
        
        // Called when leaving play mode as well
        private void OnApplicationQuit()
        {
            CleanupResources();
        }
        
        private void CleanupResources()
        {
            rayMarchingMaterial.SetFloat("_SDFVolumeEnabled", 0.0f);
            
            CleanupBuffers();
            
            if (sdfTexture != null)
            {
                sdfTexture.Release();
                sdfTexture = null;
            }
        }
        
        // Public method to set the transform data and SDF shape from external script
        public void SetSDFData(List<SurgeryFrame> transformData, ISDFShape sdfShape)
        {
            _recordedFrames = new List<SurgeryFrame>(transformData);
            _sdfShape = sdfShape;
            MarkWrite();
            MarkDirty();
        }

        // public method to set the transform data and SDF shape from external script with reference to koni Position used in operation room
        public void SetSDFDataRebased(List<SurgeryFrame> transformData, ISDFShape sdfShape, Transform origin, Vector3 refPos, Quaternion refRot, Vector3 refScale)
        {
            // //! IMPORTANT ... if you ever move the koni in the operation room, this solution will be completely f*cked ... to fix this, write the transform offset to DB as well
            // Vector3 refPos = new Vector3(0.7816359f, 0.79655f, 0f);
            // Quaternion refRot = new Quaternion(0.3535534f, -0.6123724f, 0.3535534f, 0.6123724f);
            // Vector3 refScale = new Vector3(5f, 5f, 5f);

            Matrix4x4 R = Matrix4x4.TRS(refPos, refRot, refScale);
            Matrix4x4 Rinv = R.inverse;
            Matrix4x4 O = Matrix4x4.TRS(origin.position, origin.rotation, origin.lossyScale);
            Matrix4x4 D = O * Rinv;
            Quaternion deltaRot = origin.rotation * Quaternion.Inverse(refRot);

            List<SurgeryFrame> rebased = new (transformData.Count);

            for (int i = 0; i < transformData.Count; i++)
            {
                SurgeryFrame f = transformData[i];

                f.Position = D.MultiplyPoint3x4(f.Position);
                f.Rotation = deltaRot * f.Rotation;

                rebased.Add(f);
            }

            _recordedFrames = rebased;
            _sdfShape = sdfShape;
            MarkNonWrite();
            MarkDirty();
        }
        
        private void CalculateVolumeBounds()
        {
            if (_recordedFrames.Count == 0 || _sdfShape == null)
            {
                _volumeMin = Vector3.zero;
                _volumeMax = Vector3.one;
                return;
            }
            
            // Get the local AABB of the shape
            SDFShapes.AABB localAABB = _sdfShape.getAABB();
            
            // Initialize bounds with the first transformed AABB
            SurgeryFrame firstFrame = _recordedFrames[0];
            quaternion firstRotation = new quaternion(firstFrame.Rotation.x, firstFrame.Rotation.y, 
                                                     firstFrame.Rotation.z, firstFrame.Rotation.w);
            float3 firstPosition = new float3(firstFrame.Position.x, firstFrame.Position.y, firstFrame.Position.z);
            
            SDFShapes.AABB transformedAABB = localAABB.Transform(firstRotation, firstPosition);
            float3 globalMin = transformedAABB.min;
            float3 globalMax = transformedAABB.max;
            
            // Expand bounds for all other transforms
            for (int i = 1; i < _recordedFrames.Count; i++)
            {
                var transformData = _recordedFrames[i];
                quaternion rotation = new quaternion(transformData.Rotation.x, transformData.Rotation.y, 
                                                   transformData.Rotation.z, transformData.Rotation.w);
                float3 position = new float3(transformData.Position.x, transformData.Position.y, transformData.Position.z);
                
                transformedAABB = localAABB.Transform(rotation, position);
                
                globalMin = math.min(globalMin, transformedAABB.min);
                globalMax = math.max(globalMax, transformedAABB.max);
            }
            
            _volumeMin = new Vector3(globalMin.x - 0.0004f, globalMin.y - 0.0004f, globalMin.z - 0.0004f);
            _volumeMax = new Vector3(globalMax.x + 0.0004f, globalMax.y + 0.0004f, globalMax.z + 0.0004f);
        }
        
        private void CalculateTextureResolution()
        {
            Vector3 volumeSize = _volumeMax - _volumeMin;
            
            // Find the longest dimension
            float longestDimension = Mathf.Max(volumeSize.x, volumeSize.y, volumeSize.z);
            
            // Calculate proportional resolutions
            int resX = Mathf.RoundToInt((volumeSize.x / longestDimension) * _longestDimensionResolution);
            int resY = Mathf.RoundToInt((volumeSize.y / longestDimension) * _longestDimensionResolution);
            int resZ = Mathf.RoundToInt((volumeSize.z / longestDimension) * _longestDimensionResolution);
            
            // Ensure minimum resolution of 8 for each dimension
            resX = Mathf.Max(8, resX);
            resY = Mathf.Max(8, resY);
            resZ = Mathf.Max(8, resZ);
            
            _textureResolution = new Vector3Int(resX, resY, resZ);
        }
        
        public void RegenerateSDFTexture()
        {
            if (_recordedFrames.Count == 0 || _sdfShape == null)
            {
                Debug.LogWarning("Cannot regenerate SDF texture: No transform data or SDF shape provided!");
                return;
            }
            
            // Calculate volume bounds and texture resolution
            CalculateVolumeBounds();
            CalculateTextureResolution();
            
            // Generate the texture
            GenerateSDFTexture();
        }
        
        private void GenerateSDFTexture()
        {
            // Skip if references are missing
            if (sdfCompute == null)
            {
                Debug.LogError("Compute shader reference is missing!");
                return;
            }
            
            // Create 3D texture with calculated resolution
            sdfTexture = new RenderTexture(_textureResolution.x, _textureResolution.y, 0, RenderTextureFormat.RFloat);
            sdfTexture.dimension = TextureDimension.Tex3D;
            sdfTexture.volumeDepth = _textureResolution.z;
            sdfTexture.enableRandomWrite = true;
            sdfTexture.wrapMode = TextureWrapMode.Clamp;
            sdfTexture.filterMode = FilterMode.Bilinear;
            sdfTexture.Create();
            
            // Prepare Position and Rotation data
            Vector3[] positions = new Vector3[_recordedFrames.Count];
            Vector4[] rotations = new Vector4[_recordedFrames.Count];
            
            for (int i = 0; i < _recordedFrames.Count; i++)
            {
                SurgeryFrame frame = _recordedFrames[i];
                positions[i] = new Vector3(frame.Position.x, frame.Position.y, frame.Position.z);
                rotations[i] = new Vector4(frame.Rotation.x, frame.Rotation.y, frame.Rotation.z, frame.Rotation.w);
            }
            
            // Create compute buffers
            volumeBuffer = new ComputeBuffer(1, sizeof(uint));
            volumeBuffer.SetData(new uint[] { 0 }); // Initialize with zero
            
            positionsBuffer = new ComputeBuffer(_recordedFrames.Count, sizeof(float) * 3);
            rotationsBuffer = new ComputeBuffer(_recordedFrames.Count, sizeof(float) * 4);
            
            positionsBuffer.SetData(positions);
            rotationsBuffer.SetData(rotations);
            
            // Set compute shader parameters
            int kernelIndex = sdfCompute.FindKernel("CSMain");
            sdfCompute.SetTexture(kernelIndex, "Result", sdfTexture);
            sdfCompute.SetBuffer(kernelIndex, "VolumeResult", volumeBuffer);
            sdfCompute.SetBuffer(kernelIndex, "Positions", positionsBuffer);
            sdfCompute.SetBuffer(kernelIndex, "Rotations", rotationsBuffer);
            sdfCompute.SetInt("NumSDFs", _recordedFrames.Count);
            sdfCompute.SetVector("TextureDimensions", new Vector3(_textureResolution.x, _textureResolution.y, _textureResolution.z));
            sdfCompute.SetVector("VolumeMin", _volumeMin);
            sdfCompute.SetVector("VolumeMax", _volumeMax);
            sdfCompute.SetInt("ShapeTypeID", (int)_sdfShape.ShapeType);
            
            // Set shape-specific parameters
            switch (_sdfShape.ShapeType)
            {
                case SDFShapes.ShapeType.Sphere:
                    SDFShapes.SphereParams sphereParams = (SDFShapes.SphereParams)_sdfShape;
                    sphereParamsBuffer = new ComputeBuffer(1, Marshal.SizeOf<SDFShapes.SphereParams>());
                    sphereParamsBuffer.SetData(new SDFShapes.SphereParams[] { sphereParams });
                    sdfCompute.SetBuffer(kernelIndex, "_SphereParams", sphereParamsBuffer);
                    break;
                    
                case SDFShapes.ShapeType.Box:
                    SDFShapes.BoxParams boxParams = (SDFShapes.BoxParams)_sdfShape;
                    boxParamsBuffer = new ComputeBuffer(1, Marshal.SizeOf<SDFShapes.BoxParams>());
                    boxParamsBuffer.SetData(new SDFShapes.BoxParams[] { boxParams });
                    sdfCompute.SetBuffer(kernelIndex, "_BoxParams", boxParamsBuffer);
                    break;
                    
                case SDFShapes.ShapeType.Sling:
                    SDFShapes.SlingParams slingParams = (SDFShapes.SlingParams)_sdfShape;
                    slingParamsBuffer = new ComputeBuffer(1, Marshal.SizeOf<SDFShapes.SlingParams>());
                    slingParamsBuffer.SetData(new SDFShapes.SlingParams[] { slingParams });
                    sdfCompute.SetBuffer(kernelIndex, "_SlingParams", slingParamsBuffer);
                    break;
            }
            
            // Dispatch compute shader
            int threadGroupsX = Mathf.CeilToInt(_textureResolution.x / 8.0f);
            int threadGroupsY = Mathf.CeilToInt(_textureResolution.y / 8.0f);
            int threadGroupsZ = Mathf.CeilToInt(_textureResolution.z / 8.0f);
            
            sdfCompute.Dispatch(kernelIndex, threadGroupsX, threadGroupsY, threadGroupsZ);
            
            uint[] volumeResult = new uint[1];
            volumeBuffer.GetData(volumeResult);
            uint volumeSize = volumeResult[0];
            
            Vector3 AABBsize = _volumeMax - _volumeMin;
            float AABBvolume = AABBsize.x * AABBsize.y * AABBsize.z;
            float voxelCount = _textureResolution.x * _textureResolution.y * _textureResolution.z;
            float singleVoxelVolume = AABBvolume / voxelCount;
            float completeVoxelVolume = singleVoxelVolume * volumeSize * 1000000;
            // Debug.Log($"Cutout Volume: {completeVoxelVolume}cm³");

            Volume = completeVoxelVolume;

            // Set the texture and bounds for the raymarching shader
            if (rayMarchingMaterial != null)
            {
                rayMarchingMaterial.SetTexture("_SDFTexture", sdfTexture);
                rayMarchingMaterial.SetVector("_SDFVolumeMin", _volumeMin);
                rayMarchingMaterial.SetVector("_SDFVolumeMax", _volumeMax);
                rayMarchingMaterial.SetFloat("_SDFVolumeEnabled", 1.0f);
                rayMarchingMaterial.SetVector("_SDFCapturePos", koniTransform.transform.position);
                rayMarchingMaterial.SetVector("_SDFCaptureRotQuat", QuaternionToVector4(koniTransform.transform.rotation));
                
                if (write) gameManager?.PostSurgery(_recordedFrames, completeVoxelVolume, koniTransform);
            }
            else
            {
                Debug.LogWarning("Raymarching material reference is missing!");
            }
        }
        
        Vector4 QuaternionToVector4(Quaternion q) {
            return new Vector4(q.x, q.y, q.z, q.w);
        }
        
        private void CleanupBuffers()
        {
            if (positionsBuffer != null)
            {
                positionsBuffer.Release();
                positionsBuffer = null;
            }
            
            if (rotationsBuffer != null)
            {
                rotationsBuffer.Release();
                rotationsBuffer = null;
            }
            
            if (sphereParamsBuffer != null)
            {
                sphereParamsBuffer.Release();
                sphereParamsBuffer = null;
            }
            
            if (boxParamsBuffer != null)
            {
                boxParamsBuffer.Release();
                boxParamsBuffer = null;
            }
            
            if (slingParamsBuffer != null)
            {
                slingParamsBuffer.Release();
                slingParamsBuffer = null;
            }
        }
        
        // Public method to manually force regeneration (useful for editor buttons or other scripts)
        public void ForceRegenerate()
        {
            if (_recordedFrames.Count > 0 && _sdfShape != null)
            {
                RegenerateSDFTexture();
            }
        }
    }
}
