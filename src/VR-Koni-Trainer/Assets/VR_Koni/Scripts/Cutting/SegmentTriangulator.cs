using System.Collections.Generic;
using UnityEngine;

namespace VR_Koni.Cutting
{
    public static class SegmentTriangulator
    {
        /// <summary>
        ///     Triangulates the gap between two consecutive CutoutSegments.
        ///     This method creates a strip of triangles connecting the points
        ///     in segment1 to the points in segment2, respecting their original order.
        /// </summary>
        /// <param name="segment1">The first segment.</param>
        /// <param name="segment2">The second segment.</param>
        /// <returns>A List containing the generated triangles.</returns>
        public static List<Triangle> TriangulateSegments(CutoutSegment segment1, CutoutSegment segment2)
        {
            List<Triangle> result = new();
            bool direction = Vector3.Distance(segment1.Center + segment1.Normal, segment2.Center) <
                             Vector3.Distance(segment1.Center - segment1.Normal, segment2.Center);

            int vertexCount = segment1.SegmentedVertices.Count;
            for (int i = 0; i < vertexCount - 1; i++)
            {
                // Get the four points for the current strip (original indices i and i+1 in both segments).
                Vector3 p1_i = segment1.SegmentedVertices[i];
                Vector3 p1_i_plus_1 = segment1.SegmentedVertices[i + 1];
                Vector3 p2_i = segment2.SegmentedVertices[i];
                Vector3 p2_i_plus_1 = segment2.SegmentedVertices[i + 1];

                // Split the quad into two triangles.
                if (direction)
                {
                    result.Add(new Triangle(p1_i_plus_1, p1_i, p2_i_plus_1));
                    result.Add(new Triangle(p2_i_plus_1, p1_i, p2_i));
                }
                else
                {
                    result.Add(new Triangle(p1_i_plus_1, p2_i_plus_1, p1_i));
                    result.Add(new Triangle(p2_i_plus_1, p2_i, p1_i));
                }
            }

            if (direction)
            {
                result.Add(new Triangle(segment2.SegmentedVertices[0], segment1.SegmentedVertices[0],
                                        segment2.SegmentedVertices[vertexCount - 1]));
                result.Add(new Triangle(segment1.SegmentedVertices[vertexCount - 1],
                                        segment2.SegmentedVertices[vertexCount - 1], segment1.SegmentedVertices[0]));
            }
            else
            {
                result.Add(new Triangle(segment2.SegmentedVertices[0],
                                        segment2.SegmentedVertices[vertexCount - 1], segment1.SegmentedVertices[0]));
                result.Add(new Triangle(segment1.SegmentedVertices[vertexCount - 1], segment1.SegmentedVertices[0],
                                        segment2.SegmentedVertices[vertexCount - 1]));
            }

            return result;
        }

        public static List<Triangle> TriangulateSideSegment(CutoutSegment sideSegmentToTriangulate,
                                                            CutoutSegment neighbouringSegment)
        {
            List<Triangle> result = new();

            bool direction = CutoutSegment.MovedInNormalDirection(sideSegmentToTriangulate, neighbouringSegment);
            int numberOfVertices = sideSegmentToTriangulate.SegmentedVertices.Count;

            //Simply connect two consecutive vertices of the sling to the last vertex, the outline will be covered by triangles looking like a fan
            for (int i = 0; i < numberOfVertices / 2; i++)
            {
                Vector3 p1_i = sideSegmentToTriangulate.SegmentedVertices[i];
                Vector3 p2_i = sideSegmentToTriangulate.SegmentedVertices[i + 1];
                Vector3 p2_i_fromEnd = sideSegmentToTriangulate.SegmentedVertices[^(i + 2)];
                Vector3 p1_i_fromEnd = sideSegmentToTriangulate.SegmentedVertices[^(i + 1)];

                //only 3 vertices, because we reached the tip point
                if (p2_i == p2_i_fromEnd)
                {
                    if (direction)
                        result.Add(new Triangle(p1_i_fromEnd, p1_i, p2_i_fromEnd));
                    else
                        result.Add(new Triangle(p1_i, p1_i_fromEnd, p2_i_fromEnd));
                }
                else
                {
                    Triangle triangle1;
                    Triangle triangle2;
                    if (direction)
                    {
                        triangle1 = new Triangle(p1_i, p2_i, p2_i_fromEnd);
                        triangle2 = new Triangle(p1_i_fromEnd, p1_i, p2_i_fromEnd);
                    }
                    else
                    {
                        triangle1 = new Triangle(p2_i, p1_i, p2_i_fromEnd);
                        triangle2 = new Triangle(p1_i_fromEnd, p2_i_fromEnd, p1_i);
                    }

                    result.Add(triangle1);
                    result.Add(triangle2);
                }
            }

            return result;
        }
    }
}
