using System;
using System.Collections.Generic;
using System.Linq;
using Game.Utils.Math;
using Unity.Mathematics;
using UnityEngine;

namespace VR_Koni.Cutting
{
    /// <summary>
    ///     Vector2EqualityComparer class to handle comparisons with tolerance
    /// </summary>
    public class Vector2EqualityComparer : IEqualityComparer<Vector2>
    {
        public bool Equals(Vector2 v1, Vector2 v2)
        {
            // Compare each component with tolerance
            return Mathf.Approximately(v1.x, v2.x) &&
                   Mathf.Approximately(v1.y, v2.y);
        }

        public int GetHashCode(Vector2 v)
        {
            return v.GetHashCode();
        }
    }

    /// <summary>
    ///     Vector3EqualityComparer class to handle comparisons with tolerance
    /// </summary>
    public class Vector3EqualityComparer : IEqualityComparer<Vector3>
    {
        public bool Equals(Vector3 v1, Vector3 v2)
        {
            // Compare each component with tolerance
            return Mathf.Approximately(v1.x, v2.x) &&
                   Mathf.Approximately(v1.y, v2.y) &&
                   Mathf.Approximately(v1.z, v2.z);
        }

        public int GetHashCode(Vector3 v)
        {
            return v.GetHashCode();
        }
    }

    public static class VectorMathHelperMethods
    {
        /// <summary>
        ///     Checks if the three Vectors are Clockwise, Counterclockwise or collinear for a left-handed coordinate system
        ///     (Unity)
        /// </summary>
        /// <returns>
        ///     0 -&gt; collinear ;
        ///     1 -&gt; clockwise ;
        ///     2 -&gt; counterclockwise
        /// </returns>
        public static int IsCcw(Vector2 p0, Vector2 p1, Vector2 p2)
        {
            //Calculate Cross Product
            float crossProduct = CrossProduct(p0, p1, p2);

            // collinear 
            if (crossProduct == 0)
                return 0;

            // clock or counter-clock wise 
            return crossProduct < 0 ? 1 : 2;
        }

        /// <summary>
        ///     Giftwrapping algorithm, starting from the deepest point (lowest y value).
        ///     OLD, OVERLY DETAILED SUMMARY:
        ///     Initialize p as lowermost point.
        ///     Do following while we don’t come back to the first (or leftmost) point.
        ///     The next point q is the point, such that the triplet (p, q, r) is counter clockwise for any other point r.
        ///     To find this, we simply initialize q as next point, then we traverse through all points.
        ///     For any point i, if i is more counter clockwise, i.e., orientation(p, i, q) is counter clockwise, then we update q
        ///     as i.
        ///     Our final value of q is going to be the most counter clockwise point.
        ///     next[p] = q (Store q as next of p in the output convex hull).
        ///     p = q (Set p as q for next iteration).
        /// </summary>
        /// <returns>A list with all points that make up the outer hull of the point cloud</returns>
        /// <param name="points"></param>
        public static List<Vector2> GiftwrappingAlgorithm(List<Vector2> points)
        {
            int numberOfPoints = points.Count;
            if (numberOfPoints < 3) return null;

            points.Sort(CompareByYCoordinate);

            // hull list
            List<Vector2> hull = new();

            // lowest y
            int startingPointIndex = 0;

            // lowest point on y (p in literature)
            int p = startingPointIndex;

            do
            {
                // add current to hulls
                hull.Add(points[p]);

                // init next point
                int q = (p + 1) % numberOfPoints;

                // go through all points
                for (int i = 0; i < numberOfPoints; i++)
                {
                    if (IsCcw(points[p], points[q], points[i]) == 2)
                        q = i;
                }

                // set q as next point for p
                p = q;
            } while (p != startingPointIndex);

            return hull;
        }


        /// <summary>
        ///     Sort vectors counter-clockwise
        /// </summary>
        /// <param name="vertices">List of 2d Vectors representing vertices</param>
        /// <returns>A new List with the vectors being sorted counter-clockwise</returns>
        public static List<Vector2> SortCcw(List<Vector2> vertices)
        {
            List<Vector2> verticesCopy = new(vertices);

            // Find the centroid of the points
            Vector2 centroid = Vector2.zero;
            foreach (Vector2 vertex in verticesCopy)
            {
                centroid += vertex;
            }

            centroid /= verticesCopy.Count;

            // Sort the vertices based on polar angle
            verticesCopy.Sort((a, b) =>
            {
                float angleA = Mathf.Atan2(a.y - centroid.y, a.x - centroid.x);
                float angleB = Mathf.Atan2(b.y - centroid.y, b.x - centroid.x);
                if (angleA < angleB)
                    return -1;
                if (angleA > angleB)
                    return 1;
                return 0;
            });

            return verticesCopy;
        }


        /// <summary>
        ///     Evaluates if a given polygon made of a list of Vector2 is convex or not
        /// </summary>
        /// <param name="polygon">Vertices that make up the polygon</param>
        /// <returns>true if polygon is convex; false if concave or less than 3 vertices are provided</returns>
        public static bool IsConvex(List<Vector2> polygon)
        {
            const float EPSILON = 1e-5f;

            int n = polygon.Count;

            if (n < 3)
            {
                // A polygon with less than 3 vertices is not considered convex or concave
                return false;
            }

            bool gotNegative = false;
            bool gotPositive = false;

            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = polygon[i];
                Vector2 p1 = polygon[(i + 1) % n];
                Vector2 p2 = polygon[(i + 2) % n];

                float crossProduct = CrossProduct(p0, p1, p2);

                if (crossProduct < -EPSILON)
                    gotNegative = true;
                else if (crossProduct > EPSILON)
                    gotPositive = true;

                if (gotNegative && gotPositive)
                {
                    // The polygon is concave if both negative and positive cross products are encountered
                    return false;
                }
            }

            // If both negative and positive cross products are not encountered, the polygon is convex
            return true;
        }


        /// <summary>
        ///     Calculate the cross product of the vectors (p1 - p0) and (p2 - p0)
        /// </summary>
        /// <returns>Cross Product</returns>
        public static float CrossProduct(Vector2 p0, Vector2 p1, Vector2 p2)
        {
            // Calculate the cross product of the vectors (p1 - p0) and (p2 - p0)
            return (p1.x - p0.x) * (p2.y - p0.y) - (p1.y - p0.y) * (p2.x - p0.x);
        }


        /// <summary>
        ///     Comparator function to Sort Vectors by their y value
        /// </summary>
        /// <returns>-1 if a.y is smaller than b.y, 1 if a.y is greater than b.y, 0 if they are equal</returns>
        public static int CompareByYCoordinate(Vector2 a, Vector2 b)
        {
            if (a.y < b.y)
                return -1;
            if (a.y > b.y)
                return 1;

            return 0;
        }


        /// <summary>
        ///     Takes UV values which range from 0 to 1 and maps them to their corresponding pixel coordinates
        /// </summary>
        /// <param name="uv">UV Coordinates</param>
        /// <param name="textureWidth">Width of texture</param>
        /// <param name="textureHeight">Height of texture</param>
        /// <returns>Pixel Coordinates</returns>
        public static (int, int) UVToPixel(Vector2 uv, int textureWidth, int textureHeight)
        {
            float pixelX = Mathf.Clamp01(uv.x) * (textureWidth - 1);
            float pixelY = Mathf.Clamp01(uv.y) * (textureHeight - 1);

            pixelX = Mathf.RoundToInt(pixelX);
            pixelY = Mathf.RoundToInt(pixelY);

            return new ValueTuple<int, int>((int)pixelX, (int)pixelY);
        }


        /// <summary>
        ///     Checks if at least one combination of 3 Vectors in the List are able to produce a triangle with an area > 0
        /// </summary>
        /// <param name="toTriangulate">List of Vertices</param>
        /// <returns>true if at least one combination forms a triangle with an area larger than 0, otherwise false</returns>
        public static bool CouldFormTriangle(List<Vector2> toTriangulate)
        {
            if (toTriangulate.Count < 3)
                return false;

            // check if any vector combination could form a triangle with an area < 0
            int count = toTriangulate.Count;

            for (int i = 0; i < count - 2; i++)
            {
                for (int j = i + 1; j < count - 1; j++)
                {
                    for (int k = j + 1; k < count; k++)
                    {
                        float area = TriangleArea(toTriangulate[i], toTriangulate[j], toTriangulate[k]);

                        if (area > 0)
                            return true; // At least one combination forms a triangle with an area larger than 0
                    }
                }
            }

            return false; // No combination forms a triangle with an area larger than 0
        }


        /// <summary>
        ///     Calculates the area of the Triangle formed by the input vertices
        /// </summary>
        /// <returns>Area of the Triangle formed by the input Vertices</returns>
        public static float TriangleArea(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            // Calculate the area of the triangle formed by three points
            return Mathf.Abs((p1.x * (p2.y - p3.y) + p2.x * (p3.y - p1.y) + p3.x * (p1.y - p2.y)) / 2f);
        }


        /// <summary>
        ///     Takes a List of Triangle indices and reverses the order of each triangle's indices in the list
        /// </summary>
        /// <param name="ccwTriangles">Triangle Indices List</param>
        /// <returns>Triangles List in reversed order, for example (1;2;3;4;5;6) will be (3;2;1;6;5;4)</returns>
        public static List<int> ConvertToCwOrder(List<int> ccwTriangles)
        {
            if (ccwTriangles.Count % 3 != 0)
                throw new ArgumentException("ccwTriangles must be divisible by 3");

            List<int> cwTriangles = new();

            for (int i = 0; i < ccwTriangles.Count; i += 3)
            {
                // Reverse the order of vertices in each triangle
                cwTriangles.Add(ccwTriangles[i + 2]);
                cwTriangles.Add(ccwTriangles[i + 1]);
                cwTriangles.Add(ccwTriangles[i]);
            }

            return cwTriangles;
        }

        /// <summary>
        ///     Checks if a point p is on the line formed by the points a and b
        /// </summary>
        /// <returns>returns true if the value of the cross product is very close to 0</returns>
        public static bool IsOnSegment2D(Vector2 a, Vector2 b, Vector2 p)
        {
            float crossProduct = CrossProduct(a, b, p);

            // Check if the cross product is very close to 0 (considering floating-point precision)
            return Mathf.Approximately(crossProduct, 0f);
        }

        /// <summary>
        ///     Checks if a point p is on the line formed by the points a and b
        /// </summary>
        /// <returns>returns true if the value of the cross product is very close to 0</returns>
        public static bool IsOnSegment3D(Vector3 a, Vector3 b, Vector3 p, float epsilon = 0.001f)
        {
            float tx = float.NaN, ty = float.NaN, tz = float.NaN;

            // Calculate t values only if (B[i] - A[i]) is not zero to avoid division by zero
            if (b[0] - a[0] != 0) tx = (p[0] - a[0]) / (b[0] - a[0]);
            if (b[1] - a[1] != 0) ty = (p[1] - a[1]) / (b[1] - a[1]);
            if (b[2] - a[2] != 0) tz = (p[2] - a[2]) / (b[2] - a[2]);

            // Ensure all valid (non-NaN) t values are equal
            float t = !float.IsNaN(tx) ? tx : !float.IsNaN(ty) ? ty : tz;

            bool isCollinear =
                (float.IsNaN(tx) || Math.Abs(tx - t) < epsilon) &&
                (float.IsNaN(ty) || Math.Abs(ty - t) < epsilon) &&
                (float.IsNaN(tz) || Math.Abs(tz - t) < epsilon);

            // Check if t is within the valid range [0,1]
            bool isWithinSegment = (t >= 0 && t <= 1) || float.IsNaN(t);

            return isCollinear && isWithinSegment;
        }

        /// <summary>
        ///     Checks if a point is inside the bounds of a triangle in 2D space
        /// </summary>
        /// <param name="point"></param>
        /// <param name="p0"></param>
        /// <param name="p1"></param>
        /// <param name="p2"></param>
        /// <returns>true if point is inside of the triangle, including on the Edges</returns>
        public static bool IsPointInsideTriangle(Vector2 point, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            const float EPSILON = 0.0001f;

            //Catch the case where the "triangle" is just a point. If "point" has the same value it is considered inside, else it must be outside. Without this check we will divide by zero in the next step...


            // Calculate barycentric coordinates
            float denominator = (p1.y - p2.y) * (p0.x - p2.x) + (p2.x - p1.x) * (p0.y - p2.y);

            //This is the normal case
            if (!Mathf.Approximately(denominator, 0))
            {
                float alpha = ((p1.y - p2.y) * (point.x - p2.x) + (p2.x - p1.x) * (point.y - p2.y)) / denominator;
                float beta = ((p2.y - p0.y) * (point.x - p2.x) + (p0.x - p2.x) * (point.y - p2.y)) / denominator;
                float gamma = 1 - alpha - beta;
                return alpha >= -EPSILON && beta >= -EPSILON && gamma >= -EPSILON;
            }

            //Collinear or degnerate Triangle
            if (Mathf.Approximately(p0.x, p1.x) && Mathf.Approximately(p1.x, p2.x) &&
                Mathf.Approximately(p0.y, p1.y) && Mathf.Approximately(p1.y, p2.y))
            {
                //Degenerate triangle, if point is the same as all others, return true
                if (Mathf.Approximately(point.x, p0.x) && Mathf.Approximately(point.y, p0.y))
                    return true;

                return false;
            }

            //Collinear triangle, find out if point is on the line
            if (Mathf.Min(p0.x, p1.x, p2.x) <= point.x && Mathf.Max(p0.x, p1.x, p2.x) >= point.x &&
                Mathf.Min(p0.y, p1.y, p2.y) <= point.y && Mathf.Max(p0.y, p1.y, p2.y) >= point.y)
                return true;

            return false;
        }

        // Checks if a 3D point lies inside (or on the boundary of) a 3D triangle.
        // Assumes the point is coplanar with the triangle (which should be true for intersections).
        public static bool IsPointInsideTriangle3D(Vector3 point, Vector3 v0, Vector3 v1, Vector3 v2,
                                                   float tolerance = 1e-5f)
        {
            // Use Barycentric coordinates:
            Vector3 u = v1 - v0;
            Vector3 v = v2 - v0;
            Vector3 w = point - v0;

            float dotUU = Vector3.Dot(u, u);
            float dotUV = Vector3.Dot(u, v);
            float dotVV = Vector3.Dot(v, v);
            float dotWU = Vector3.Dot(w, u);
            float dotWV = Vector3.Dot(w, v);
            float denom = dotUU * dotVV - dotUV * dotUV;

            if (Mathf.Abs(denom) < tolerance) return false; // Degenerate triangle

            float baryV = (dotVV * dotWU - dotUV * dotWV) / denom;
            float baryW = (dotUU * dotWV - dotUV * dotWU) / denom;
            float baryU = 1.0f - baryV - baryW;

            return baryU >= -tolerance && baryV >= -tolerance &&
                   baryW >= -tolerance; // Check within bounds (allowing tolerance)
        }

        /// <summary>
        ///     Checks if number is a multiple of three
        /// </summary>
        /// <param name="number"></param>
        /// <returns>true if number is multiple of three</returns>
        public static bool IsMultipleOfThree(int number)
        {
            return number % 3 == 0;
        }

        /// <summary>
        ///     calculates the intersection point between two lines in 2D
        /// </summary>
        /// <param name="s1">point 1 of Line 1</param>
        /// <param name="e1">point 2 of Line 1</param>
        /// <param name="s2">point 1 of Line 2</param>
        /// <param name="e2">point 2 of Line 2</param>
        /// <param name="intersectionPoint">The point where the two lines intersect</param>
        /// <returns>
        ///     true if the lines intersect, false if they just "touch" in an end point or are parallel, or do not intersect
        ///     at all
        /// </returns>
        public static bool CalcIntersectionPoint2D(Vector2 s1, Vector2 e1, Vector2 s2, Vector2 e2,
                                                   out Vector2 intersectionPoint)
        {
            // direction vectors
            Vector2 dir1 = e1 - s1;
            Vector2 dir2 = e2 - s2;

            // determinante
            float det = dir1.x * dir2.y - dir1.y * dir2.x;

            // if lines are parallel (0)
            if (Mathf.Approximately(det, 0f))
            {
                // no intersection
                intersectionPoint = new Vector2();
                return false;
            }

            // Calculate t values for each line segment
            float t1 = ((s2.x - s1.x) * dir2.y - (s2.y - s1.y) * dir2.x) / det;
            float t2 = ((s2.x - s1.x) * dir1.y - (s2.y - s1.y) * dir1.x) / det;

            // Check if the intersection point is within both line segments with a small epsilon
            float epsilon = 0.00000000001f;
            if (t1 >= -epsilon && t1 <= 1f + epsilon && t2 >= -epsilon && t2 <= 1f + epsilon)
            {
                // Calculate and return the intersection point
                intersectionPoint = s1 + t1 * dir1;
                if (intersectionPoint.Equals(s1) || intersectionPoint.Equals(e1) || intersectionPoint.Equals(s2) ||
                    intersectionPoint.Equals(e2))
                    return false;
                return true;
            }

            // no intersection
            intersectionPoint = new Vector2();
            return false;
        }

        /// <summary>
        ///     Calculates the intersection line segment between 2 lines (not segments).
        ///     Returns false if no solution can be found.
        ///     Source: https://paulbourke.net/geometry/pointlineplane/calclineline.cs
        /// </summary>
        /// <returns></returns>
        public static bool CalculateLineLineIntersection(Vector3 line1Point1, Vector3 line1Point2,
                                                         Vector3 line2Point1, Vector3 line2Point2,
                                                         out Vector3 resultSegmentPoint1,
                                                         out Vector3 resultSegmentPoint2)
        {
            // Algorithm is ported from the C algorithm of 
            // Paul Bourke at http://local.wasp.uwa.edu.au/~pbourke/geometry/lineline3d/
            resultSegmentPoint1 = Vector3.zero;
            resultSegmentPoint2 = Vector3.zero;

            Vector3 p1 = line1Point1;
            Vector3 p2 = line1Point2;
            Vector3 p3 = line2Point1;
            Vector3 p4 = line2Point2;
            Vector3 p13 = p1 - p3;
            Vector3 p43 = p4 - p3;

            if (p43.sqrMagnitude < Mathf.Epsilon)
                return false;
            Vector3 p21 = p2 - p1;
            if (p21.sqrMagnitude < Mathf.Epsilon)
                return false;

            double d1343 = p13.x * (double)p43.x + (double)p13.y * p43.y + (double)p13.z * p43.z;
            double d4321 = p43.x * (double)p21.x + (double)p43.y * p21.y + (double)p43.z * p21.z;
            double d1321 = p13.x * (double)p21.x + (double)p13.y * p21.y + (double)p13.z * p21.z;
            double d4343 = p43.x * (double)p43.x + (double)p43.y * p43.y + (double)p43.z * p43.z;
            double d2121 = p21.x * (double)p21.x + (double)p21.y * p21.y + (double)p21.z * p21.z;

            double denom = d2121 * d4343 - d4321 * d4321;
            if (Math.Abs(denom) < Mathf.Epsilon)
                return false;
            double numer = d1343 * d4321 - d1321 * d4343;

            double mua = numer / denom;
            double mub = (d1343 + d4321 * mua) / d4343;

            resultSegmentPoint1.x = (float)(p1.x + mua * p21.x);
            resultSegmentPoint1.y = (float)(p1.y + mua * p21.y);
            resultSegmentPoint1.z = (float)(p1.z + mua * p21.z);
            resultSegmentPoint2.x = (float)(p3.x + mub * p43.x);
            resultSegmentPoint2.y = (float)(p3.y + mub * p43.y);
            resultSegmentPoint2.z = (float)(p3.z + mub * p43.z);

            return true;
        }


        /// <summary>
        ///     Find the index of the closest UV coordinate within a tolerance
        /// </summary>
        /// <param name="targetUV"></param>
        /// <param name="uvList"></param>
        /// <param name="tolerance"></param>
        /// <returns>Index of the closest UV Vector inside uvList ,-1 if no uv was found inside tolerance range</returns>
        public static int FindClosestUVIndex(Vector2 targetUV, List<Vector2> uvList, float tolerance)
        {
            float closest = tolerance;
            int closestIndex = -1;
            for (int i = 0; i < uvList.Count; i++)
            {
                if (Vector2.Distance(targetUV, uvList[i]) < closest)
                {
                    closest = Vector2.Distance(targetUV, uvList[i]);
                    closestIndex = i;
                }
            }

            return closestIndex; // If no close match is found within the tolerance
        }

        /// <summary>
        ///     Generates a new 3D Vertex at a given point (in UV space) using interpolation between the reference points
        /// </summary>
        /// <param name="uvPosition">2D UV coordinate where we want to compute the new vertex</param>
        /// <param name="uvp1">first UV reference point to compute interpolation factor</param>
        /// <param name="uvp2">second UV reference point to compute interpolation factor</param>
        /// <param name="vertex1">3D position corresponding to uvp1</param>
        /// <param name="vertex2">3D position corresponding to uvp2</param>
        /// <param name="normal1">3D normal vector at vertex1</param>
        /// <param name="normal2">3D normal vector at vertex2</param>
        /// <returns>A new Vertex and corresponding normal, whose properties are interpolated from the reference points</returns>
        public static (Vector3 vertex, Vector3 normal) GenerateVertex(Vector2 uvPosition, Vector2 uvp1,
                                                                      Vector2 uvp2, Vector3 vertex1, Vector3 vertex2,
                                                                      Vector3 normal1, Vector3 normal2)
        {
            // Calculate the direction vector in UV space
            Vector2 uvDirection = uvp2 - uvp1;

            // Calculate the parameter t based on UV space
            float t = Vector2.Dot(uvPosition - uvp1, uvDirection) / Vector2.Dot(uvDirection, uvDirection);

            // Interpolate the 3D vertex using the parameter t
            Vector3 intersection3D = Vector3.Lerp(vertex1, vertex2, t);
            Vector3 normal = Vector3.Slerp(normal1, normal2, t).normalized;

            return (intersection3D, normal);
        }

        /// <summary>
        ///     Calculates the average distance of each point in A to its counterpart in B. Example: Distance of a[0] to b[0] +
        ///     Distance of a[1] to a[1] + Distance of a[2] to b[2], etc...
        /// </summary>
        /// <param name="pointsA"></param>
        /// <param name="pointsB"></param>
        /// <returns>Summed distance of points of a to points of b</returns>
        /// <exception cref="ArgumentException"></exception>
        public static float AverageDistanceElementwise(List<Vector3> pointsA, List<Vector3> pointsB)
        {
            if (pointsA.Count != pointsB.Count) throw new ArgumentException("Both Lists have to be of the same size!");

            float distance = 0;
            for (int i = 0; i < pointsA.Count; i++)
            {
                distance += Vector3.Distance(pointsA[i], pointsB[i]);
            }

            return distance / pointsA.Count;
        }


        /// <summary>
        ///     Creates a Mesh, consisting of the triangles.
        /// </summary>
        /// <param name="triangles"></param>
        /// <returns>A Unity Mesh</returns>
        public static Mesh CreateMeshFromTriangles(List<Triangle2D> triangles)
        {
            List<Vector3> vertices = new(triangles.Count * 3);
            List<int> indices = new(triangles.Count * 3);

            for (int i = 0; i < triangles.Count; ++i)
            {
                vertices.Add(triangles[i].p0);
                vertices.Add(triangles[i].p1);
                vertices.Add(triangles[i].p2);
                indices.Add(i * 3 + 2); // Changes order
                indices.Add(i * 3 + 1);
                indices.Add(i * 3);
            }

            Mesh mesh = new()
            {
                subMeshCount = 1
            };
            mesh.SetVertices(vertices);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0);
            return mesh;
        }

        /// <summary>
        ///     Calculates if any of the edges of the polygon intersect
        /// </summary>
        /// <param name="polygon"></param>
        /// <returns>true if at least two lines intersect, false if no lines intersect</returns>
        public static bool PolygonIntersectsItself(List<Vector2> polygon)
        {
            return PolygonIntersectsItself(polygon, out List<Vector2> _,
                                           out List<(int, int)> _, true);
        }

        /// <summary>
        ///     Finds all the Intersectionpoints and corresponding Indices of the polygon. If there is more than one intersection
        ///     on an edge, the <paramref name="indicesOfIntersectingEdges" /> is not guaranteed to have them in the correct order
        ///     for this edge
        /// </summary>
        /// <param name="polygon">The ordered List of Vector2 which will be checked for intersections</param>
        /// <param name="intersectionPoints">All found intersection Points</param>
        /// <param name="indicesOfIntersectingEdges">The Indices of the Edges that contain the intersectionpoints</param>
        /// <param name="quickMode">If true, the method returns as soon as the first intersection is found.</param>
        /// <returns>true if at least two lines intersect, false if no lines intersect</returns>
        public static bool PolygonIntersectsItself(List<Vector2> polygon, out List<Vector2> intersectionPoints,
                                                   out List<(int edge1, int edge2)> indicesOfIntersectingEdges,
                                                   bool quickMode = false)
        {
            bool intersects = false;
            List<(int, int)> vertexPairs = new();
            intersectionPoints = new List<Vector2>();
            indicesOfIntersectingEdges = new List<(int edge1, int edge2)>();

            // Iterate over pairs of vertices and store their indices

            for (int i = 0; i < polygon.Count; i++)
            {
                int nextIndex = (i + 1) % polygon.Count; // Circular iteration
                vertexPairs.Add((i, nextIndex));
            }

            // Iterate over the stored edge pairs
            for (int index = 0; index < vertexPairs.Count; index++)
            {
                (int, int) edgePair1 = vertexPairs[index];
                int indexA1 = edgePair1.Item1;
                int indexB1 = edgePair1.Item2;

                Vector2 startA = polygon[indexA1];
                Vector2 endA = polygon[indexB1];

                for (int i = index + 1; i < vertexPairs.Count; i++)
                {
                    (int, int) edgePair2 = vertexPairs[i];
                    int indexA2 = edgePair2.Item1;
                    int indexB2 = edgePair2.Item2;

                    Vector2 startB = polygon[indexA2];
                    Vector2 endB = polygon[indexB2];

                    if (startB == endA || startB == startA || endB == startA || endB == endA)
                        continue; //Skip adjacent (and identical) segments

                    // Check for intersection

                    if (CalcIntersectionPoint2D(startA, endA, startB, endB,
                                                out Vector2 intersectionPoint))
                    {
                        indicesOfIntersectingEdges.Add((indexA1, indexA2));
                        intersectionPoints.Add(intersectionPoint);
                        intersects = true;
                        //Return once the first intersection is found if quickMode is enabled to not waste time
                        if (quickMode) return true;
                    }
                }
            }

            return intersects;
        }

        /// <summary>
        ///     Paints the pixels of textureToColor at the positions of hull (containing UVs), and fills the area they represent
        ///     with color, so a polygon will be the result
        /// </summary>
        /// <param name="pixelCoordinates">List of UV Coordinates</param>
        /// <param name="textureToColor">RanderTexture which will be painted during the process</param>
        /// <param name="color">The color of the polygon to draw</param>
        public static void DrawPolygon(List<(int xCoord, int yCoord)> pixelCoordinates, RenderTexture textureToColor,
                                       Color color)
        {
            int numThreadsX = Mathf.CeilToInt(textureToColor.width / 8.0f);
            int numThreadsY = Mathf.CeilToInt(textureToColor.height / 8.0f);


            // transform vector2 to float2
            List<float2> listToBuffer = new();
            foreach ((int xCoord, int yCoord) coordinates in pixelCoordinates)
            {
                float2 f = new(coordinates.xCoord, coordinates.yCoord);
                listToBuffer.Add(f);
            }

            // send listToBuffer to Shader and draw hull
            ComputeBuffer computeBuffer = new(listToBuffer.Count, sizeof(float) * 2); // Each float2 is 2 floats
            computeBuffer.SetData(listToBuffer
                                      .ToArray()); // Convert the List<float2> to an array and set it on the buffer
            // fill inside of polygon with color
            ComputeShader splittingShader = Resources.Load<ComputeShader>("ComputeShaders/InsidePolygon");
            splittingShader.SetFloats(Shader.PropertyToID("color"), color.r, color.g, color.b, color.a);
            splittingShader.SetInt(Shader.PropertyToID("texWidth"), textureToColor.width);
            splittingShader.SetInt(Shader.PropertyToID("texHeight"), textureToColor.height);
            splittingShader.SetInt(Shader.PropertyToID("pixelBufferLength"), listToBuffer.Count);
            splittingShader.SetBuffer(splittingShader.FindKernel("CSMain"), Shader.PropertyToID("PixelBuffer"),
                                      computeBuffer);
            splittingShader.SetTexture(splittingShader.FindKernel("CSMain"), Shader.PropertyToID("Result"),
                                       textureToColor);
            splittingShader.Dispatch(splittingShader.FindKernel("CSMain"), numThreadsX, numThreadsY, 1);
            computeBuffer.Release();
        }


        /// <summary>
        ///     Processes an input texture using the provided compute shader.
        ///     Applies a faint polygon drawing and draws UV triangle outlines.
        ///     This method is for debugging purposes only, to see which triangles are intersected by the polygon
        /// </summary>
        /// <param name="uvs">List of unique UV coordinates (Vector2, range 0-1).</param>
        /// <param name="triangles">List of indices referencing the 'uvs' list, defining triangles.</param>
        /// <param name="drawingPolygonNormalized">Vertices defining the drawing polygon (normalized 0-1 coords).</param>
        /// <param name="uvLineWidth">Thickness of the UV lines in pixels.</param>
        /// <returns>A new RenderTexture containing the processed image. The caller is responsible for Releasing this texture.</returns>
        public static RenderTexture GenerateProcessedTexture(
            List<Vector2> uvs,
            List<int> triangles,
            List<Vector2> drawingPolygonNormalized,
            float uvLineWidth = 1.0f)
        {
            Color drawingColor = new(0.2f, 0.8f, 1.0f, 0.3f);
            Color uvLineColor = Color.yellow;
            ComputeShader computeShader = Resources.Load<ComputeShader>("ComputeShaders/DebugTriangulation");
            Texture baseTexture = Resources.Load<Texture>("ComputeShaders/DebugTriangulationTexture");

            // Flatten UVs according to triangle indices
            List<Vector2> flattenedUVs = new();
            if (uvs != null && triangles != null && triangles.Count > 0)
            {
                flattenedUVs.Capacity = triangles.Count; // Pre-allocate memory
                for (int i = 0; i < triangles.Count; i++)
                {
                    int uvIndex = triangles[i];
                    flattenedUVs.Add(uvs[uvIndex]);
                }
            }

            int numUVTriangles = flattenedUVs.Count / 3;

            // Convert normalized drawing polygon vertices to pixel coordinates
            List<Vector2> preparedDrawingVertices = new();
            if (drawingPolygonNormalized != null && drawingPolygonNormalized.Count >= 3)
            {
                float texWidth = baseTexture.width;
                float texHeight = baseTexture.height;
                preparedDrawingVertices.Capacity = drawingPolygonNormalized.Count;
                foreach (Vector2 normCoord in drawingPolygonNormalized)
                {
                    preparedDrawingVertices.Add(new Vector2(normCoord.x * texWidth, normCoord.y * texHeight));
                }
            }

            int numDrawingVertices = preparedDrawingVertices.Count;


            //Create Output RenderTexture
            RenderTexture resultTexture = new(baseTexture.width, baseTexture.height, 0, RenderTextureFormat.Default);
            resultTexture.enableRandomWrite = true;
            resultTexture.Create();

            //Create Compute Buffers
            ComputeBuffer uvBuffer = null;
            ComputeBuffer drawingVerticesBuffer = null;

            // Use try/finally to ensure buffers are released even if errors occur
            try
            {
                if (flattenedUVs.Count > 0)
                {
                    uvBuffer = new ComputeBuffer(flattenedUVs.Count, sizeof(float) * 2, ComputeBufferType.Structured);
                    uvBuffer.SetData(flattenedUVs);
                }

                if (preparedDrawingVertices.Count > 0)
                {
                    drawingVerticesBuffer =
                        new ComputeBuffer(preparedDrawingVertices.Count, sizeof(float) * 2,
                                          ComputeBufferType.Structured);
                    drawingVerticesBuffer.SetData(preparedDrawingVertices);
                }

                int kernel = computeShader.FindKernel("CSMain");

                computeShader.SetTexture(kernel, "BaseTexture", baseTexture);
                computeShader.SetTexture(kernel, "Result", resultTexture);

                if (uvBuffer != null)
                    computeShader.SetBuffer(kernel, "UVVertices", uvBuffer);

                if (drawingVerticesBuffer != null)
                    computeShader.SetBuffer(kernel, "DrawingVertices", drawingVerticesBuffer);

                computeShader.SetInt("texWidth", baseTexture.width);
                computeShader.SetInt("texHeight", baseTexture.height);
                computeShader.SetInt("numDrawingVertices", numDrawingVertices);
                computeShader.SetInt("numUVTriangles", numUVTriangles);
                computeShader.SetVector("DrawingColor", drawingColor);
                computeShader.SetVector("UVTriangleLineColor", uvLineColor);
                computeShader.SetFloat("LineWidth", uvLineWidth);

                // Dispatch
                int threadGroupsX = Mathf.CeilToInt(baseTexture.width / 8.0f);
                int threadGroupsY = Mathf.CeilToInt(baseTexture.height / 8.0f);
                computeShader.Dispatch(kernel, threadGroupsX, threadGroupsY, 1);

                Debug.Log($"Dispatched Compute Shader. UV Tris: {numUVTriangles}, Draw Verts: {numDrawingVertices}");
                return resultTexture;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error during compute shader execution: {ex.Message}\n{ex.StackTrace}");
                // Release the render texture if an error occurred before returning it
                if (resultTexture != null)
                    resultTexture.Release();
                return null;
            }
            finally
            {
                uvBuffer?.Release();
                drawingVerticesBuffer?.Release();
            }
        }

        /// <summary>
        ///     Interpolates Vertex attributes (Normal, UV) based on a 3D intersection point
        ///     lying on the segment defined by (vertexA, vertexB).
        ///     Assumes intersectionPoint lies on the line segment AB.
        /// </summary>
        /// <param name="intersectionPoint"></param>
        /// <param name="vertexA"></param>
        /// <param name="vertexB"></param>
        /// <param name="normalA"></param>
        /// <param name="normalB"></param>
        /// <param name="uvA"></param>
        /// <param name="uvB"></param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public static (Vector3 normal, Vector2 uv) InterpolateAttributes(
            Vector3 intersectionPoint,
            Vector3 vertexA, Vector3 vertexB,
            Vector3 normalA, Vector3 normalB,
            Vector2 uvA, Vector2 uvB)
        {
            float segmentLength = Vector3.Distance(vertexA, vertexB);
            if (segmentLength < 1e-6f) // Avoid division by zero / handle degenerate case
                throw new Exception("Segment length too small!");
            // Calculate interpolation factor 't' based on 3D distance
            float t = Vector3.Distance(intersectionPoint, vertexA) / segmentLength;
            t = Mathf.Clamp01(t); // Ensure t is within [0, 1]

            Vector3 interpolatedNormal =
                Vector3.Slerp(normalA, normalB, t).normalized; // Ensure normal stays normalized
            Vector2 interpolatedUV = Vector2.Lerp(uvA, uvB, t);

            return (interpolatedNormal, interpolatedUV);
        }

        /// <summary>
        ///     Calculates if a line intersects a triangle in 3D space.
        /// </summary>
        /// <param name="origin"></param>
        /// <param name="pointB"></param>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <param name="c"></param>
        /// <param name="intersection"></param>
        /// <returns>True if line intersects Triangle, False if not (or if the line is coplanar)</returns>
        public static bool IntersectsTriangle3D(
            Vector3 origin,
            Vector3 pointB,
            Vector3 a,
            Vector3 b,
            Vector3 c,
            out Vector3 intersection
        )
        {
            intersection = Vector3.zero;
            Vector3 direction = pointB - origin;
            Vector3 normalizedDirection = direction.normalized;

            Vector3 edge1 = b - a;
            Vector3 edge2 = c - a;
            Vector3 normal = Vector3.Cross(normalizedDirection, edge2);

            float dotProduct = Vector3.Dot(edge1, normal);

            if (dotProduct > -float.Epsilon && dotProduct < float.Epsilon)
                return false; // Parallel

            float inverseDotProduct = 1f / dotProduct;
            Vector3 toStart = origin - a;
            float triangleParam = inverseDotProduct * Vector3.Dot(toStart, normal);

            if (triangleParam is < 0f or > 1f) return false;
            Vector3 edgeCross = Vector3.Cross(toStart, edge1);
            float raycastParam = inverseDotProduct * Vector3.Dot(normalizedDirection, edgeCross);

            if (raycastParam < 0f || triangleParam + raycastParam > 1f) return false;

            float distance = inverseDotProduct * Vector3.Dot(edge2, edgeCross);
            if (distance > float.Epsilon && distance < direction.magnitude)
            {
                intersection = origin + normalizedDirection * distance;
                return true;
            }

            return false;
        }

        public static Vector2 GetLowestPoint(List<Vector2> points)
        {
            Vector2 lowestPoint = Vector2.positiveInfinity;
            foreach (Vector2 point in points)
            {
                if (point.y < lowestPoint.y)
                    lowestPoint = point;
            }

            return lowestPoint;
        }

        public static List<Vector2> GetBoundaryVerticesInCorrectOrder(ListMesh listMesh, List<Vector2> vertices)
        {
            // Create a set of the input vertices for efficient lookup
            HashSet<Vector2> inputVerticesSet = new(vertices);

            Dictionary<int, Vector2> relevantIndexToOriginalUV = new();

            // Iterate through mesh UVs to find matches with input vertices
            for (int i = 0; i < listMesh.UV.Count; i++)
            {
                Vector2 meshUV = listMesh.UV[i];
                if (inputVerticesSet.Contains(meshUV))
                    relevantIndexToOriginalUV.TryAdd(i, meshUV);
            }

            // Get the set of relevant mesh vertex indices
            HashSet<int> relevantIndices = new(relevantIndexToOriginalUV.Keys);

            if (relevantIndices.Count == 0)
                return new List<Vector2>();


            // Identify Boundary Edges and Build Adjacency List for relevant vertices
            // We need to find edges where both endpoints are relevant AND the edge is a boundary edge.

            // First, count how many triangles each edge belongs to.
            // Use a dictionary with a tuple (sorted vertex indices) as the key to represent an edge uniquely.
            Dictionary<(int, int), int> edgeTriangleCounts = new();

            for (int i = 0; i < listMesh.Triangles.Count; i += 3)
            {
                int indexV1 = listMesh.Triangles[i];
                int indexV2 = listMesh.Triangles[i + 1];
                int indexV3 = listMesh.Triangles[i + 2];

                // Define the three edges of the triangle, ensuring consistent order for the key
                (int, int) edge1 = (Mathf.Min(indexV1, indexV2), Mathf.Max(indexV1, indexV2));
                (int, int) edge2 = (Mathf.Min(indexV2, indexV3), Mathf.Max(indexV2, indexV3));
                (int, int) edge3 = (Mathf.Min(indexV3, indexV1), Mathf.Max(indexV3, indexV1));

                // Increment count for each edge
                if (!edgeTriangleCounts.TryAdd(edge1, 1)) edgeTriangleCounts[edge1]++;

                if (!edgeTriangleCounts.TryAdd(edge2, 1)) edgeTriangleCounts[edge2]++;

                if (!edgeTriangleCounts.TryAdd(edge3, 1)) edgeTriangleCounts[edge3]++;
            }

            // Now, build the adjacency list using only boundary edges and only between relevant vertices.
            Dictionary<int, List<int>> adjacency = new();

            // Initialize adjacency lists only for relevant indices
            foreach (int index in relevantIndices)
            {
                adjacency[index] = new List<int>();
            }

            // Iterate through counted edges and add boundary connections if both endpoints are relevant
            foreach (KeyValuePair<(int, int), int> pair in edgeTriangleCounts)
            {
                (int indexV1, int indexV2) edge = pair.Key;
                int count = pair.Value;

                // If the edge is a boundary edge (appears in only one triangle)
                if (count == 1)
                {
                    int vA = edge.indexV1;
                    int vB = edge.indexV2;

                    // Check if both endpoints of this boundary edge are relevant vertices
                    if (relevantIndices.Contains(vA) && relevantIndices.Contains(vB))
                    {
                        // Add bidirectional connection if not already present
                        if (!adjacency[vA].Contains(vB)) adjacency[vA].Add(vB);
                        if (!adjacency[vB].Contains(vA)) adjacency[vB].Add(vA);
                    }
                }
            }

            // Check if any connections were found between relevant boundary vertices
            if (adjacency.Values.All(list => list.Count == 0))
            {
                Debug.LogWarning("Relevant vertices found, but none are connected by boundary edges.");
                // Return the original relevant points unsorted, or empty if none were relevant
                return relevantIndexToOriginalUV.Values.ToList();
            }


            //Traverse the graph to find a path through the relevant indices on the boundary
            List<int> sortedIndices = new();
            HashSet<int> visitedIndices = new();

            int startIndex =
                relevantIndices.FirstOrDefault(index => adjacency.ContainsKey(index) && adjacency[index].Count > 0);

            if (startIndex == 0 && adjacency.ContainsKey(0) && adjacency[0].Count == 0)
            {
                // Handle case where index 0 is relevant but has no connections, and no other relevant point has connections
                startIndex = relevantIndices.FirstOrDefault();
                if (startIndex == 0 && adjacency.ContainsKey(0) && adjacency[0].Count == 0)
                {
                    // Still no valid start found, all relevant points are isolated or have no boundary connections
                    Debug.LogError("Could not find a starting point with boundary connections among relevant vertices.");
                    return relevantIndexToOriginalUV.Values.ToList(); // Return relevant points unsorted
                }
            }


            sortedIndices.Add(startIndex);
            visitedIndices.Add(startIndex);

            int current = startIndex;
            bool stuck = false;

            // Traverse until all relevant indices with boundary connections are visited or we get stuck
            // We only sort points that are part of the connected component starting from startIndex.
            // If input points are on multiple boundary loops, only one will be sorted.
            while (sortedIndices.Count < relevantIndices.Count && !stuck)
            {
                int next = -1;

                // Find an unvisited neighbor of the current index that is connected via a boundary edge
                if (adjacency.TryGetValue(current, out List<int> neighbors))
                {
                    foreach (int neighbor in neighbors)
                    {
                        // The neighbor must be a relevant index (already filtered by how adjacency was built)
                        // and must not have been visited yet in THIS traversal sequence.
                        if (!visitedIndices.Contains(neighbor))
                        {
                            next = neighbor;
                            break; // Found the next vertex in the sequence
                        }
                    }
                }

                if (next != -1)
                {
                    current = next;
                    sortedIndices.Add(current);
                    visitedIndices.Add(current);
                }
                else
                {
                    stuck = true;
                    if (sortedIndices.Count < relevantIndices.Count)
                        Debug.LogWarning($"Traversal stuck. Found a path through {sortedIndices.Count} relevant boundary vertices, but {relevantIndices.Count - sortedIndices.Count} others were unreachable via boundary connections from the starting point.");
                }
            }

            //Construct the final output list using the sorted indices and original UVs
            List<Vector2> sortedList = new();
            foreach (int index in sortedIndices)
            {
                if (relevantIndexToOriginalUV.TryGetValue(index, out Vector2 originalUV))
                    sortedList.Add(originalUV);
                else
                    Debug.LogError($"Relevant index {index} not found in relevantIndexToOriginalUV map during final list creation.");
            }

            return sortedList;
        }

        /// <summary>
        /// Calculates which side of a plane the point to test is
        /// </summary>
        /// <param name="planePoint">a point on that plane</param>
        /// <param name="planeNormal">the normal of the plane</param>
        /// <param name="pointToTest">the point to test</param>
        /// <param name="tolerance"></param>
        /// <returns>1 or -1 if the point is on one or the other side, 0 if it is within the tolerance</returns>
        public static int GetSideOfPlane(Vector3 planePoint, Vector3 planeNormal, Vector3 pointToTest, float tolerance = 1e-6f)
        {
            Vector3 vectorToPoint = pointToTest-planePoint;
            float dotProduct = Vector3.Dot(vectorToPoint, planeNormal);
            if (dotProduct > tolerance)
            {
                return 1;
            }
            else if (dotProduct < -tolerance)
            {
                return -1;
            }
            else return 0;
        }

        /// <summary>
        /// Calculates the normal of the plane, created by three vectors
        /// </summary>
        /// <param name="p1"></param>
        /// <param name="p2"></param>
        /// <param name="p3"></param>
        /// <returns>normal of the plane</returns>
        public static Vector3 CalculatePlaneNormal(Vector3 p1, Vector3 p2, Vector3 p3)
        {
            Vector3 v1 = p2 - p1;
            Vector3 v2 = p3 - p1;
            Vector3 normal = Vector3.Cross(v1, v2).normalized; // Normalize to get a unit normal
            return normal;
        }

        /// <summary>
        /// Determines if all the points of a list are on the same side of a plane
        /// </summary>
        /// <param name="points">the points to test</param>
        /// <param name="plane">the list of points on the plane (exactly the first three elements will be used)</param>
        /// <param name="tolerance"></param>
        /// <returns>true if all points are on the sime side of the plane, or false if not. If a point is within the tolerance, it will also return false</returns>
        public static bool ArePointsOnSameSideOfPlane(List<Vector3> points, List<Vector3> plane, float tolerance = 1e-6f)
        {
            Vector3 planeNormal = CalculatePlaneNormal(plane[0], plane[1], plane[2]);
            if (planeNormal == Vector3.zero)
            {
                Debug.LogWarning("Plane points are collinear, cannot determine result reliably.");
                return false;
            }

            int firstSide = GetSideOfPlane(plane[0], planeNormal, points[0], tolerance);
            if (firstSide == 0) return false;
            for (int i = 1; i < points.Count; i++)
            {
                int currentSide = GetSideOfPlane(plane[0], planeNormal, points[i], tolerance);
                if (currentSide == 0 || currentSide != firstSide)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
