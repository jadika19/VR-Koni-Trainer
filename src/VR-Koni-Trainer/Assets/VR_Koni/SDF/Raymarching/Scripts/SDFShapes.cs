using System;
using Unity.Mathematics;
using UnityEngine;

namespace VR_Koni.SDF.Raymarching.Scripts
{
    public interface ISDFShape
    { 
        public SDFShapes.ShapeType ShapeType { get; }
        public SDFShapes.AABB getAABB();
    }
    
    public class SDFShapes
    {
        [Serializable]
        public enum ShapeType
        {
            Sphere = 0,
            Box = 1,
            Sling = 2
        };
        
        [Serializable]
        public struct AABB
        {
            public float3 min;
            public float3 max;

            public AABB(float3 min, float3 max)
            {
                this.min = min;
                this.max = max;
            }
            
            public AABB Transform(quaternion rotation, float3 position)
            {
                // Get the 8 corners of the original AABB
                float3[] corners = new float3[8]
                {
                    new float3(min.x, min.y, min.z), // 000
                    new float3(min.x, min.y, max.z), // 001
                    new float3(min.x, max.y, min.z), // 010
                    new float3(min.x, max.y, max.z), // 011
                    new float3(max.x, min.y, min.z), // 100
                    new float3(max.x, min.y, max.z), // 101
                    new float3(max.x, max.y, min.z), // 110
                    new float3(max.x, max.y, max.z)  // 111
                };
    
                // Find new min and max values after transformation
                float3 newMin = new float3(float.MaxValue, float.MaxValue, float.MaxValue);
                float3 newMax = new float3(float.MinValue, float.MinValue, float.MinValue);
    
                for (int i = 0; i < 8; i++)
                {
                    // Apply rotation and then translation to each corner
                    float3 transformedCorner = math.rotate(rotation, corners[i]) + position;
        
                    // Update min and max values
                    newMin = math.min(newMin, transformedCorner);
                    newMax = math.max(newMax, transformedCorner);
                }
    
                // Create new AABB from min and max values
                return new AABB(newMin, newMax);
            }
        };
        
        [Serializable]
        public struct TransformData
        {
            public float timestamp;
            public Vector3 position;
            public Quaternion rotation;
            public float depth;
            public float mainDirectionCoordinate;
            public float velocity;

            public TransformData(Transform transform, float depth, float timestamp)
            {
                position = transform.position;
                rotation = transform.rotation;
                this.depth = depth;
                this.timestamp = timestamp;
                
                mainDirectionCoordinate = 0f;
                velocity = 0f;
            }
        }
        
        [Serializable]
        public struct SphereParams : ISDFShape
        {
            public ShapeType ShapeType => ShapeType.Sphere;
            public float radius;
            
            public SphereParams(float radius)
            {
                this.radius = radius;
            }
            
            public AABB getAABB()
            {
                float3 min = new float3(-radius, -radius, -radius);
                float3 max = new float3(radius, radius, radius);
                return new AABB(min, max);
            }
        };

        [Serializable]
        public struct BoxParams : ISDFShape
        {
            public ShapeType ShapeType => ShapeType.Box;
            public float3 halfDimensions;
            
            public BoxParams(float3 halfDimensions)
            {
                this.halfDimensions = halfDimensions;
            }
            
            public AABB getAABB()
            {
                return new AABB(-halfDimensions, halfDimensions);
            }
        };

        [Serializable]
        public struct SlingParams : ISDFShape
        {
            public ShapeType ShapeType => ShapeType.Sling;
            public float radius;
            public float xScale;
            public float boxHeight;
            public float extrusionHeight;

            public SlingParams(float radius, float xScale, float boxHeight, float extrusionHeight)
            {
                this.radius = radius;
                this.xScale = xScale;
                this.boxHeight = boxHeight;
                this.extrusionHeight = extrusionHeight;
            }
            
            public AABB getAABB()
            {
                float xMin = -radius * xScale;
                float xMax = radius * xScale;
                
                float yMin = -(boxHeight * 2);
                float yMax = radius;

                float zMin = -extrusionHeight;
                float zMax = extrusionHeight;
                
                return new AABB(new float3(xMin, yMin, zMin), new float3(xMax, yMax, zMax));
            }
        }
    }
}
