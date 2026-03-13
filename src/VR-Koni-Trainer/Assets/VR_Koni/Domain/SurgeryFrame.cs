using UnityEngine;

namespace VR_Koni.Domain
{
    /// <summary>
    /// Per-frame recording snapshot of the surgical tool.
    /// Domain equivalent of SDFShapes.TransformData; has no dependency on the SDF rendering assembly.
    /// </summary>
    public struct SurgeryFrame
    {
        public float Timestamp;
        public Vector3 Position;
        public Quaternion Rotation;
        public float Depth;
        public float MainDirectionCoordinate;
        public float Velocity;
        
        public SurgeryFrame(Transform transform, float depth, float timestamp)
        {
            Position = transform.position;
            Rotation = transform.rotation;
            Depth = depth;
            Timestamp = timestamp;
                
            MainDirectionCoordinate = 0f;
            Velocity = 0f;
        }
    }
}
