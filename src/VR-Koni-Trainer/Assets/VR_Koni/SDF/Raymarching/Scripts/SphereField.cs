#if UNITY_EDITOR
using UnityEngine;
using Random = System.Random;

[ExecuteInEditMode]
[RequireComponent(typeof(SphereCluster))]
public sealed class SphereField : MonoBehaviour
{
    [Header("Distribution")]
    [Min(1)] public int count = 1_000;

    /// <summary>
    /// The half-size of the box in *local* space.
    /// A value of (4, 2, 4) means X spans −4 ... +4, Y −2 ... +2, Z −4 ... +4.
    /// </summary>
    public Vector3 halfExtents = new(.25f, .25f, .25f);

    [Header("Sphere size")]
    [Min(0.0001f)] public float radius = 0.02f;

    /// <summary>
    /// If true, each sphere’s radius varies randomly +/-radiusJitter.
    /// </summary>
    public bool jitterRadius = false;
    [Range(0, 1)] public float radiusJitter = 0.15f;

    // ------------------------------------------------------------------
    void OnEnable   () => Populate();
    void OnValidate () => Populate();

    void Populate() {
        var cluster = GetComponent<SphereCluster>();
        cluster.spheres.Clear();

        // shrunk box so that a sphere of 'radius' still fits completely
        Vector3 inner = halfExtents - Vector3.one * radius;
        if (inner.x < 0 || inner.y < 0 || inner.z < 0) {
            Debug.LogWarning(
                $"Sphere radius ({radius}) is larger than the box half-extent ({halfExtents}); " +
                "no spheres generated."
            );
            return;
        }

        var rnd = new Random(550359);
        for (int i = 0; i < count; ++i) {
            // random point inside the shrunk box
            Vector3 p = new(
                Mathf.Lerp(-inner.x,  inner.x, (float)rnd.NextDouble()),
                Mathf.Lerp(-inner.y,  inner.y, (float)rnd.NextDouble()),
                Mathf.Lerp(-inner.z,  inner.z, (float)rnd.NextDouble())
            );

            // optional per‑sphere radius variation
            float r = radius;
            if (jitterRadius) {
                float f = 1 + (float)(rnd.NextDouble() * 2 - 1) * radiusJitter;
                r *= f;
            }

            cluster.spheres.Add(new SphereCluster.Sphere {
                centre = p,
                radius = r
            });
        }
        cluster.UpdateCluster();
    }
}
#endif
