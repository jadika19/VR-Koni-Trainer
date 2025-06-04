using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

[ExecuteInEditMode]
public sealed class SphereCluster : MonoBehaviour {
    // ───────────────────────────────────────────────────── data types
    [Serializable]
    [StructLayout(LayoutKind.Sequential)]
    public struct Sphere {
        public Vector3 centre;
        public float   radius;
    }

    // ───────────────────────────────────────────────────── inspector
    [Tooltip("Define the spheres you want punched out of the torus.")]
    public List<Sphere> spheres = new List<Sphere>();

    [Tooltip("Rebuild automatically in Edit mode whenever the list changes.")]
    public bool autoRebuild = true;

    // ───────────────────────────────────────────────────── runtime
    static readonly int _SpheresID         = Shader.PropertyToID("_Positions");
    static readonly int _CutOriginID       = Shader.PropertyToID("_CutOrigin");
    static readonly int _CutRadiusID       = Shader.PropertyToID("_CutRadius");
    static readonly int _CutPrimitiveLengthID = Shader.PropertyToID("_CutPrimitiveLength");

    ComputeBuffer sphereBuffer;

    void OnEnable()  => UpdateCluster();
    void OnDisable() => ReleaseBuffers();

    void Update() {
        if (!Application.isPlaying && autoRebuild)
            UpdateCluster();
    }

    void ReleaseBuffers() {
        if (sphereBuffer != null) {
            sphereBuffer.Release();
            sphereBuffer = null;
        }
    }

    /// <summary>
    /// Rebuilds the sphere list buffer, computes the bounding‐sphere,
    /// and uploads all globals to the shader.
    /// </summary>
    public void UpdateCluster()
    {
        // nothing to do if empty
        if (spheres == null || spheres.Count == 0)
            return;

        // 1) Compute AABB of all spheres (each inflated by its radius)
        Vector3 bmin = new Vector3(+Mathf.Infinity, +Mathf.Infinity, +Mathf.Infinity);
        Vector3 bmax = new Vector3(-Mathf.Infinity, -Mathf.Infinity, -Mathf.Infinity);
        foreach (var s in spheres)
        {
            Vector3 p0 = s.centre - Vector3.one * s.radius;
            Vector3 p1 = s.centre + Vector3.one * s.radius;
            bmin = Vector3.Min(bmin, p0);
            bmax = Vector3.Max(bmax, p1);
        }

        // 2) Fit a bounding sphere around that box
        Vector3 cutOrigin = (bmin + bmax) * 0.5f;
        float   cutRadius = 0f;
        foreach (var s in spheres)
        {
            float d = Vector3.Distance(s.centre, cutOrigin) + s.radius;
            cutRadius = Mathf.Max(cutRadius, d);
        }

        // 3) Upload the cluster globals
        //    _CutOrigin : float3
        //    _CutRadius : float
        //    _CutPrimitiveLength : int
        Shader.SetGlobalVector(_CutOriginID, cutOrigin);
        Shader.SetGlobalFloat (_CutRadiusID, cutRadius);
        Shader.SetGlobalInt   (_CutPrimitiveLengthID, spheres.Count);

        // 4) Build / update the sphere buffer
        ReleaseBuffers();
        int stride = Marshal.SizeOf(typeof(Sphere));
        sphereBuffer = new ComputeBuffer(spheres.Count, stride);
        sphereBuffer.SetData(spheres);
        Shader.SetGlobalBuffer(_SpheresID, sphereBuffer);
    }
}
