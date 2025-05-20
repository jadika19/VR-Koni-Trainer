using System.Collections.Generic;
using UnityEngine;

namespace VR_Koni.Cutting
{
    public class CutoutSegment
    {
        public List<RaycastHit> LeftHits;
        public List<RaycastHit> RightHits;
        public List<Vector3> SegmentedVertices;
        public List<Vector2> LeftUVs;
        public List<Vector2> RightUVs;

        public CutoutSegment(List<Vector3> segmentedVertices, List<RaycastHit> leftHits, List<RaycastHit> rightHits)
        {
            LeftHits = new List<RaycastHit>(leftHits);
            RightHits = new List<RaycastHit>(rightHits);
            SegmentedVertices = new List<Vector3>(segmentedVertices);
            LeftUVs = new List<Vector2>();
            RightUVs = new List<Vector2>();
        }
        
        public CutoutSegment(List<Vector3> segmentedVertices, List<RaycastHit> leftHits, List<RaycastHit> rightHits, List<Vector2> leftUVs, List<Vector2> rightUVs)
        {
            LeftHits = new List<RaycastHit>(leftHits);
            RightHits = new List<RaycastHit>(rightHits);
            SegmentedVertices = new List<Vector3>(segmentedVertices);
            LeftUVs = new List<Vector2>(leftUVs);
            RightUVs = new List<Vector2>(rightUVs);
        }

        public CutoutSegment(List<Vector3> segmentedVertices)
        {
            LeftHits = new List<RaycastHit>();
            RightHits = new List<RaycastHit>();
            SegmentedVertices = new List<Vector3>(segmentedVertices);
            LeftUVs = new List<Vector2>();
            RightUVs = new List<Vector2>();
        }

        public Vector3 Center => CalculateCenter();
        public Vector3 Normal => CalculateNormal();

        private Vector3 CalculateNormal()
        {
            Vector3 tip = SegmentedVertices[SegmentedVertices.Count / 2 + 1];
            Vector3 first = SegmentedVertices[0];
            Vector3 last = SegmentedVertices[^1];
            Vector3 direction = Vector3.Cross(last - first, tip - first);
            Vector3 normal = direction.normalized;
            return normal;
        }

        public static bool MovedInNormalDirection(CutoutSegment segment1, CutoutSegment segment2)
        {
            return Vector3.Distance(segment1.Center + segment1.Normal, segment2.Center) <
                   Vector3.Distance(segment1.Center - segment1.Normal, segment2.Center);
        }

        private Vector3 CalculateCenter()
        {
            Vector3 tip = SegmentedVertices[SegmentedVertices.Count / 2 + 1];
            Vector3 first = SegmentedVertices[0];
            Vector3 last = SegmentedVertices[^1];
            float area = Vector3.Cross(tip - first, tip - last).magnitude;
            float b = (tip - first).magnitude;
            float height = area / b / 2;
            Vector3 direction = (first + last) / 2 - tip;
            Vector3 center = tip + direction * height / 2;
            return center;
        }
        
        public void DebugDrawVertices()
        {
            foreach (Vector3 segmentedVertex in SegmentedVertices)
            {
                DebugDrawVertex(segmentedVertex);
            }
        }

        private void DebugDrawVertex(Vector3 vertex, float size = 0.001f)
        {
            Debug.DrawRay(vertex, Vector3.up*size, Color.green, 1000);
            Debug.DrawRay(vertex, Vector3.down*size, Color.green, 1000);
            Debug.DrawRay(vertex, Vector3.left*size, Color.green, 1000);
            Debug.DrawRay(vertex, Vector3.right*size, Color.green, 1000);
            Debug.DrawRay(vertex, Vector3.forward*size, Color.green, 1000);
            Debug.DrawRay(vertex, Vector3.back*size, Color.green, 1000);
        }
    }
}
