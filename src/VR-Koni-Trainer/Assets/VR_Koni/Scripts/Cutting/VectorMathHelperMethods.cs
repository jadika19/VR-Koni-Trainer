using System;
using System.Collections.Generic;
using UnityEngine;

namespace VR_Koni.Cutting
{
    public static class VectorMathHelperMethods
    {
        /// <summary>
        /// Checks if the three Vectors are Clockwise, Counterclockwise or collinear for a left-handed coordinate system (Unity)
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
            int q;

            do
            {
                // add current to hulls
                hull.Add(points[p]);

                // init next point
                q = (p + 1) % numberOfPoints;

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
        public static Vector2 UVToPixel(Vector2 uv, int textureWidth, int textureHeight)
        {
            float pixelX = Mathf.Clamp01(uv.x) * (textureWidth - 1);
            float pixelY = Mathf.Clamp01(uv.y) * (textureHeight - 1);

            pixelX = Mathf.RoundToInt(pixelX);
            pixelY = Mathf.RoundToInt(pixelY);

            return new Vector2(pixelX, pixelY);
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
            {
                throw new ArgumentException("ccwTriangles must be divisible by 3");
            }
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
        public static bool IsOnLine(Vector2 a, Vector2 b, Vector2 p)
        {
            float crossProduct = CrossProduct(a, b, p);

            // Check if the cross product is very close to 0 (considering floating-point precision)
            return Mathf.Approximately(crossProduct, 0f);
        }

        /// <summary>
        /// Checks if a point is inside the bounds of a triangle in 2D space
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
            if (!Mathf.Approximately(denominator,0))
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
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Checks if number is a multiple of three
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
        /// <returns>true if the lines intersect, false if not</returns>
        public static bool CalcIntersectionPoint(Vector2 s1, Vector2 e1, Vector2 s2, Vector2 e2, out Vector2 intersectionPoint)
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
            float epsilon = 0.0001f;
            if (t1 >= -epsilon && t1 <= 1f + epsilon && t2 >= -epsilon && t2 <= 1f + epsilon)
            {
                // Calculate and return the intersection point
                intersectionPoint = s1 + t1 * dir1;
                return true;
            }

            // no intersection
            intersectionPoint = new Vector2();
            return false;
        }
        
        /// <summary>
        /// Find the index of the closest UV coordinate within a tolerance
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
        /// Generates a new 3D Vertex at a given point (in UV space) using interpolation between the reference points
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
        /// Calculates the average distance of each point in A to its counterpart in B. Example: Distance of a[0] to b[0] + Distance of a[1] to a[1] + Distance of a[2] to b[2], etc...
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

            return distance/pointsA.Count;
        }
    }
}
