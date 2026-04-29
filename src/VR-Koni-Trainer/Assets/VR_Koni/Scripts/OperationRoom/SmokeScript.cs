using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(ParticleSystem))]
public class ParticleVacuum : MonoBehaviour
{
    [Header("Vacuum Settings")]
    public Transform vacuumTarget;
    [Range(0.01f, 1f)] public float attractionStrength = 5f;
    [Range(0.01f, 1f)] public float stopDistance = 0.1f;
    public bool killAtTarget = true;

    [Range(0f, 1f)] public float minSizeMultiplier = 0.1f;

    private ParticleSystem ps;
    private ParticleSystem.Particle[] particles;
    private float baseStartSize;
    private float dynamicMaxDistance;

    void OnEnable()
    {
        ps = GetComponent<ParticleSystem>();
        baseStartSize = ps.main.startSize.constant;
    }

    void LateUpdate()
    {
        if (vacuumTarget == null || ps == null)
            return;
        dynamicMaxDistance = Vector3.Distance(transform.position, vacuumTarget.position) * 0.5f;
        if (dynamicMaxDistance < 0.01f)
            dynamicMaxDistance = 0.01f; // prevent division by zero

        if (particles == null || particles.Length < ps.main.maxParticles)
            particles = new ParticleSystem.Particle[ps.main.maxParticles];

        int aliveCount = ps.GetParticles(particles);
        Vector3 targetPos = vacuumTarget.position;

        for (int i = 0; i < aliveCount; i++)
        {
            Vector3 dir = targetPos - particles[i].position;
            float dist = dir.magnitude;

            if (dist < stopDistance)
            {
                if (killAtTarget)
                    particles[i].remainingLifetime = 0;
                continue;
            }

            Vector3 move = dir.normalized * attractionStrength * Time.deltaTime;
            particles[i].position += move;

            float t = Mathf.Clamp01(dist / dynamicMaxDistance);
            float newSize = Mathf.Lerp(baseStartSize * minSizeMultiplier, baseStartSize, t);
            particles[i].startSize = newSize;
        }

        ps.SetParticles(particles, aliveCount);
    }
}
