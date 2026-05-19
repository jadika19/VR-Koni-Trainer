//
//  Outline.cs
//  QuickOutline
//
//  Created by Chris Nolet on 3/30/18.
//  Copyright © 2018 Chris Nolet.  All rights reserved. 
//

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VR_Koni.QuickOutline.Scripts
{
    [DisallowMultipleComponent]
    public class Outline : MonoBehaviour
    {
        private static HashSet<Mesh> registeredMeshes = new();
        private static readonly int color = Shader.PropertyToID("_OutlineColor");
        private static readonly int zTest = Shader.PropertyToID("_ZTest");
        private static readonly int width = Shader.PropertyToID("_OutlineWidth");

        public enum Mode
        {
            OutlineAll,
            OutlineVisible,
            OutlineHidden,
            OutlineAndSilhouette,
            SilhouetteOnly
        }

        public Mode OutlineMode
        {
            get => outlineMode;
            set
            {
                outlineMode = value;
                needsUpdate = true;
            }
        }

        public Color OutlineColor
        {
            get => outlineColor;
            set
            {
                outlineColor = value;
                needsUpdate = true;
            }
        }

        public float OutlineWidth
        {
            get => outlineWidth;
            set
            {
                outlineWidth = value;
                needsUpdate = true;
            }
        }

        [Serializable]
        private class ListVector3
        {
            public List<Vector3> data;
        }

        [SerializeField] private Mode outlineMode;

        [SerializeField] private Color outlineColor = Color.white;

        [SerializeField] [Range(0f, 50f)] private float outlineWidth = 2f;

        [Header("Optional")]
        [SerializeField]
        [Tooltip("Precompute enabled:  Per-vertex calculations are performed in the editor and serialized with the object.  "
                 + "Precompute disabled: Per-vertex calculations are performed at runtime in Awake(). This may cause a pause for large meshes.")]
        private bool precomputeOutline = true;

        [SerializeField]
        [Tooltip("Upload mesh data to GPU and free CPU memory after outline is calculated.  " +
                 "This saves RAM but prevents further mesh modifications at runtime.")]
        private bool uploadMeshDataAfterCalculation = true;

        [SerializeField] [HideInInspector] private List<Mesh> bakeKeys = new();

        [SerializeField] [HideInInspector] private List<ListVector3> bakeValues = new();

        private Renderer[] renderers;
        private Material outlineMaskMaterial;
        private Material outlineFillMaterial;

        private bool needsUpdate;

        private void Awake()
        {
            // Cache renderers
            renderers = GetComponentsInChildren<Renderer>();

            // Instantiate outline materials
            outlineMaskMaterial = Instantiate(Resources.Load<Material>(@"Materials/OutlineMask"));
            outlineFillMaterial = Instantiate(Resources.Load<Material>(@"Materials/OutlineFill"));

            outlineMaskMaterial.name = "OutlineMask (Instance)";
            outlineFillMaterial.name = "OutlineFill (Instance)";

            // Retrieve or generate smooth normals
            LoadSmoothNormals();

            // Apply material properties immediately
            UpdateMaterialProperties();
        }

        private void OnEnable()
        {
            foreach (Renderer currentRenderer in renderers)
            {
                // Append outline shaders
                List<Material> materials = currentRenderer.sharedMaterials.ToList();

                materials.Add(outlineMaskMaterial);
                materials.Add(outlineFillMaterial);

                currentRenderer.materials = materials.ToArray();
            }
        }

        private void OnValidate()
        {
            // Update material properties
            needsUpdate = true;

            // Clear cache when baking is disabled or corrupted
            if ((!precomputeOutline && bakeKeys.Count != 0) || bakeKeys.Count != bakeValues.Count)
            {
                bakeKeys.Clear();
                bakeValues.Clear();
            }

            // Generate smooth normals when baking is enabled
            if (precomputeOutline && bakeKeys.Count == 0)
                Bake();
        }

        private void Update()
        {
            if (needsUpdate)
            {
                needsUpdate = false;

                UpdateMaterialProperties();
            }
        }

        private void OnDisable()
        {
            foreach (Renderer currentRenderer in renderers)
            {
                // Remove outline shaders
                List<Material> materials = currentRenderer.sharedMaterials.ToList();

                materials.Remove(outlineMaskMaterial);
                materials.Remove(outlineFillMaterial);

                currentRenderer.materials = materials.ToArray();
            }
        }

        private void OnDestroy()
        {
            // Destroy material instances
            Destroy(outlineMaskMaterial);
            Destroy(outlineFillMaterial);
            
            registeredMeshes.Clear(); //TODO: Investigate Behaviour, if missing
        }

        private void Bake()
        {
            // Generate smooth normals for each mesh
            HashSet<Mesh> bakedMeshes = new();

            foreach (MeshFilter meshFilter in GetComponentsInChildren<MeshFilter>())
            {
                // Skip duplicates
                if (!bakedMeshes.Add(meshFilter.sharedMesh))
                    continue;

                // Serialize smooth normals
                List<Vector3> smoothNormals = SmoothNormals(meshFilter.sharedMesh);

                bakeKeys.Add(meshFilter.sharedMesh);
                bakeValues.Add(new ListVector3
                {
                    data = smoothNormals
                });
            }
        }

        private void LoadSmoothNormals()
        {
            // Track meshes that need GPU upload after processing
            List<Mesh> meshesToUpload = new();

            // Retrieve or generate smooth normals
            foreach (MeshFilter meshFilter in GetComponentsInChildren<MeshFilter>())
            {
                // Skip if smooth normals have already been adopted
                if (!registeredMeshes.Add(meshFilter.sharedMesh))
                    continue;

                if (!meshFilter.sharedMesh.isReadable) //TODO: Investigate Behaviour, if missing
                    continue;
                
                // Retrieve or generate smooth normals
                int index = bakeKeys.IndexOf(meshFilter.sharedMesh);
                List<Vector3> smoothNormals =
                    index >= 0 ? bakeValues[index].data : SmoothNormals(meshFilter.sharedMesh);

                // Store smooth normals in UV3
                meshFilter.sharedMesh.SetUVs(3, smoothNormals);

                // Combine submeshes
                Renderer meshFilterRenderer = meshFilter.GetComponent<Renderer>();

                if (meshFilterRenderer != null)
                    CombineSubmeshes(meshFilter.sharedMesh, meshFilterRenderer.sharedMaterials);

                // Mark for GPU upload
                if (uploadMeshDataAfterCalculation)
                    meshesToUpload.Add(meshFilter.sharedMesh);
            }

            // Clear UV3 on skinned mesh renderers
            foreach (SkinnedMeshRenderer skinnedMeshRenderer in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                // Skip if UV3 has already been reset
                if (!registeredMeshes.Add(skinnedMeshRenderer.sharedMesh))
                    continue;

                // Clear UV3
                skinnedMeshRenderer.sharedMesh.uv4 = new Vector2[skinnedMeshRenderer.sharedMesh.vertexCount];

                // Combine submeshes
                CombineSubmeshes(skinnedMeshRenderer.sharedMesh, skinnedMeshRenderer.sharedMaterials);

                // Note: We don't upload skinned mesh data as it needs CPU access for skinning
            }

            // Upload mesh data to GPU and free CPU memory
            foreach (Mesh mesh in meshesToUpload)
            {
                mesh.UploadMeshData(true);
            }
        }

        /// <summary>
        /// Compute smoothed normals by averaging normals around points that have split normals. 
        /// </summary>
        /// <returns>List of normals indexed by vertex index</returns>
        private List<Vector3> SmoothNormals(Mesh mesh)
        {
            // Find matched vertices and assign them an ID.  To compute the matching we
            // need a dictionary but we can lose it immediately. 
            int[] ids = new int[mesh.vertexCount];
            int numIDs;
            {
                Dictionary<Vector3, int> idMap = new();
                Vector3[] vertices = mesh.vertices;
                for (int i = 0, n = mesh.vertexCount; i < n; ++i)
                {
                    // Performance note: the bulk of the time is here. With . NET 5 support
                    // we can do TryAdd first and TryGetValue only on duplicated vertices.
                    // Ideally we'd have a TryAdd that returns the actual value and do it all
                    // in just one lookup.
                    int id;
                    if (!idMap.TryGetValue(vertices[i], out id))
                    {
                        id = idMap.Count;
                        idMap.Add(vertices[i], id);
                    }

                    ids[i] = id;
                }

                numIDs = idMap.Count;
            }

            // Compute the normals for the shared IDs by adding them up. 
            Vector3[] normals = mesh.normals;
            Vector3[] averagedNormals = new Vector3[numIDs];
            int[] counts = new int[numIDs];
            for (int i = 0, n = mesh.vertexCount; i < n; ++i)
            {
                int id = ids[i];
                int count = counts[id];
                if (count == 0)
                {
                    counts[id] = 1;
                    averagedNormals[id] = normals[i];
                }
                else
                {
                    counts[id] = count + 1;
                    averagedNormals[id] += normals[i];
                }
            }

            // Convert from sums to averages. 
            for (int id = 0, n = averagedNormals.Length; id < n; ++id)
            {
                int count = counts[id];
                if (count != 1)
                    averagedNormals[id] /= (float)count;
            }

            // Now create a new list with the indexing of the original vertices.
            List<Vector3> smoothNormals = new(mesh.vertexCount);
            for (int i = 0, n = mesh.vertexCount; i < n; ++i)
            {
                smoothNormals.Add(averagedNormals[ids[i]]);
            }

            return smoothNormals;
        }

        private void CombineSubmeshes(Mesh mesh, Material[] materials)
        {
            // Skip meshes with a single submesh
            if (mesh.subMeshCount == 1)
                return;

            // Skip if submesh count exceeds material count
            if (mesh.subMeshCount > materials.Length)
                return;

            // Append combined submesh
            mesh.subMeshCount++;
            mesh.SetTriangles(mesh.triangles, mesh.subMeshCount - 1);
        }

        private void UpdateMaterialProperties()
        {
            // Apply properties according to mode
            outlineFillMaterial.SetColor(color, outlineColor);

            switch (outlineMode)
            {
                case Mode.OutlineAll:
                    outlineMaskMaterial.SetFloat(zTest, (float)UnityEngine.Rendering.CompareFunction.Always);
                    outlineFillMaterial.SetFloat(zTest, (float)UnityEngine.Rendering.CompareFunction.Always);
                    outlineFillMaterial.SetFloat(width, outlineWidth);
                    break;

                case Mode.OutlineVisible:
                    outlineMaskMaterial.SetFloat(zTest, (float)UnityEngine.Rendering.CompareFunction.Always);
                    outlineFillMaterial.SetFloat(zTest, (float)UnityEngine.Rendering.CompareFunction.LessEqual);
                    outlineFillMaterial.SetFloat(width, outlineWidth);
                    break;

                case Mode.OutlineHidden:
                    outlineMaskMaterial.SetFloat(zTest, (float)UnityEngine.Rendering.CompareFunction.Always);
                    outlineFillMaterial.SetFloat(zTest, (float)UnityEngine.Rendering.CompareFunction.Greater);
                    outlineFillMaterial.SetFloat(width, outlineWidth);
                    break;

                case Mode.OutlineAndSilhouette:
                    outlineMaskMaterial.SetFloat(zTest, (float)UnityEngine.Rendering.CompareFunction.LessEqual);
                    outlineFillMaterial.SetFloat(zTest, (float)UnityEngine.Rendering.CompareFunction.Always);
                    outlineFillMaterial.SetFloat(width, outlineWidth);
                    break;

                case Mode.SilhouetteOnly:
                    outlineMaskMaterial.SetFloat(zTest, (float)UnityEngine.Rendering.CompareFunction.LessEqual);
                    outlineFillMaterial.SetFloat(zTest, (float)UnityEngine.Rendering.CompareFunction.Greater);
                    outlineFillMaterial.SetFloat(width, 0f);
                    break;
            }
        }
    }
}
