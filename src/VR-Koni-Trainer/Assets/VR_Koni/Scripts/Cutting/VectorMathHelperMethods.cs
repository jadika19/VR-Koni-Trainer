using System;
using System.Collections.Generic;
using System.Linq;
using Game.Utils.Math;
using Unity.Mathematics;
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
        /// <returns>true if the lines intersect, false if they just "touch" in an end point or are parallel, or do not intersect at all</returns>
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
        
        

        /// <summary>
        /// Creates a Mesh, consisting of the triangles.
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
        /// Calculates if any of the edges of the polygon intersect
        /// </summary>
        /// <param name="polygon"></param>
        /// <returns>true if at least two lines intersect, false if no lines intersect</returns>
        public static bool IsIntersecting(List<Vector2> polygon)
        {
            List<(int, int)> vertexPairs = new();

            // Iterate over pairs of vertices and store their indices

            for (int i = 0; i < polygon.Count; i++)
            {
                int nextIndex = (i + 1) % polygon.Count; // Circular iteration
                vertexPairs.Add((i, nextIndex));
            }

            // Iterate over the stored edge pairs
            foreach ((int, int) edgePair1 in vertexPairs)
            {
                int indexA1 = edgePair1.Item1;
                int indexB1 = edgePair1.Item2;

                Vector2 startA = polygon[indexA1];
                Vector2 endA = polygon[indexB1];

                foreach ((int, int) edgePair2 in vertexPairs)
                {
                    int indexA2 = edgePair2.Item1;
                    int indexB2 = edgePair2.Item2;

                    Vector2 startB = polygon[indexA2];
                    Vector2 endB = polygon[indexB2];

                    // Check for intersection

                    if (CalcIntersectionPoint(startA, endA, startB, endB,
                                                                      out Vector2 intersection))
                    {
                        if (Vector2.Distance(endA, intersection) < 0.00001 &&
                            Vector2.Distance(startB, intersection) < 0.00001)
                            return false;

                        return true;
                    }
                }
            }

            // No intersections found
            return false;
        }
        
        /// <summary>
        /// Paints the pixels of textureToColor at the positions of hull (containing UVs), and fills the area they represent with color, so a polygon will be the result
        /// </summary>
        /// <param name="hull">List of UV Coordinates</param>
        /// <param name="textureToColor">RanderTexture which will be painted during the process</param>
        public static void DrawPolygon(List<Vector2> hull, RenderTexture textureToColor)
        {
            int numThreadsX = Mathf.CeilToInt(textureToColor.width / 8.0f);
            int numThreadsY = Mathf.CeilToInt(textureToColor.height / 8.0f);


            // transform vector2 to float2
            List<float2> listToBuffer = new();
            foreach (Vector2 vector in hull)
            {
                float2 f = new(vector.x, vector.y);
                listToBuffer.Add(f);
            }

            // send listToBuffer to Shader and draw hull
            ComputeBuffer computeBuffer = new(listToBuffer.Count, sizeof(float) * 2); // Each float2 is 2 floats
            computeBuffer.SetData(listToBuffer
                                      .ToArray()); // Convert the List<float2> to an array and set it on the buffer
            // fill inside of polygon with color
            ComputeShader splittingShader = Resources.Load<ComputeShader>("ComputeShaders/InsidePolygon");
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
        ///     Iterate through hull, find ALL! intersections between hull edges and triangles. remember intersection with triangle
        ///     Indices
        /// </summary>
        /// <param name="renderTexture"></param>
        /// <param name="hull"></param>
        /// <param name="originalMesh"></param>
        /// <param name="additionalVertices"></param>
        /// <param name="updatedEdgeTriangleVertexIndicesPairList"></param>
        /// <param name="edgeSorting"></param>
        public static void InsertIntersectionInformation
        (
            RenderTexture renderTexture,
            List<Vector2> hull,
            ListMesh originalMesh,
            out List<int> additionalVertices,
            out List<(int, int)> updatedEdgeTriangleVertexIndicesPairList,
            out List<List<int>> edgeSorting
        )
        {
            // keep track of intended indices

            // Create HashSet for efficient duplicate checking
            HashSet<Vector3> tvertexSet = new(originalMesh.Vertices, new WilpertGeneration.Vector3EqualityComparer());

            // sample all found intersections along the two hullpoints
            // sort found intersections along the vector
            // only then insert vertices?

            List<int> hullMapping = new();
            for (int i = originalMesh.Vertices.Count - hull.Count(); i < originalMesh.Vertices.Count; i++)
            {
                hullMapping.Add(i);
            }

            List<int> edgeMapping = hullMapping;


            //List<List<Vector2>> edges = new List<List<Vector2>>();
            List<List<int>> indexEdges = new();

            // iterate every hull edge
            for (int hullIndex = 0; hullIndex < hull.Count; hullIndex++)
            {
                int startIndex = hullIndex;
                int endIndex = (hullIndex + 1) % hull.Count;

                int realStartIndex = hullMapping[startIndex];
                int realEndIndex = hullMapping[endIndex];

                int currentIndexToChoose = realEndIndex;

                if (realStartIndex >= realEndIndex)
                    currentIndexToChoose = realStartIndex + 1;

                int currentNewVertexIndex = currentIndexToChoose;


                // get hull edge in Pixel Coordinates
                Vector2 startPoint = hull[hullIndex];
                Vector2 endPoint = hull[(hullIndex + 1) % hull.Count];

                // convert to UV coordinates
                Vector2 startUV = new(startPoint.x / (renderTexture.width - 1),
                                      startPoint.y / (renderTexture.height - 1));
                Vector2 endUV = new(endPoint.x / (renderTexture.width - 1), endPoint.y / (renderTexture.height - 1));


                List<int> indexForTriangle = new();

                // iterate through every triangle edge
                // should always include two triangles
                for (int j = 0; j < originalMesh.Triangles.Count; j += 3)
                {
                    // find vertices of original triangle
                    int vertex0Index = originalMesh.Triangles[j];
                    int vertex1Index = originalMesh.Triangles[j + 1];
                    int vertex2Index = originalMesh.Triangles[j + 2];

                    // Get the UV coordinates of the vertices
                    Vector2 uv0 = originalMesh.UV[vertex0Index];
                    Vector2 uv1 = originalMesh.UV[vertex1Index];
                    Vector2 uv2 = originalMesh.UV[vertex2Index];

                    // get vertices
                    Vector3 v0 = originalMesh.Vertices[vertex0Index];
                    Vector3 v1 = originalMesh.Vertices[vertex1Index];
                    Vector3 v2 = originalMesh.Vertices[vertex2Index];

                    // get normals
                    Vector3 n0 = originalMesh.Normals[vertex0Index];
                    Vector3 n1 = originalMesh.Normals[vertex1Index];
                    Vector3 n2 = originalMesh.Normals[vertex2Index];

                    // find ALL intersections between hull edge and triangle edge. Between 1 - 3 intersections.
                    // remember which edge: 
                    // v0-v1, v0-v2, v1-2

                    // V0-V1
                    if (CalcIntersectionPoint(uv0, uv1, startUV, endUV, out Vector2 inP0))
                    {
                        (Vector3 newVertexToAdd0, Vector3 newNormalToAdd0) =
                            GenerateVertex(inP0, uv0, uv1, v0,
                                                                   v1,
                                                                   n0, n1);

                        // Check if the vertex is already in the Tvertices
                        if (!tvertexSet.Contains(newVertexToAdd0))
                        {
                            originalMesh.Vertices.Insert(currentNewVertexIndex, newVertexToAdd0);
                            originalMesh.Normals.Insert(currentNewVertexIndex, newNormalToAdd0);
                            originalMesh.UV.Insert(currentNewVertexIndex, inP0);

                            indexForTriangle.Add(currentNewVertexIndex);

                            tvertexSet.Add(newVertexToAdd0);

                            // adjust hullmappings
                            int index = edgeMapping.IndexOf(currentNewVertexIndex);

                            if (index != -1)
                            {
                                edgeMapping = edgeMapping.Select((value, i) => i >= index ? value + 1 : value).ToList();

                                // insert new 
                                edgeMapping.Insert(index, currentNewVertexIndex);
                            }
                            else
                                edgeMapping.Add(currentNewVertexIndex);

                            // change values of map:
                            hullMapping = hullMapping.Select((value, i) => i >= endIndex ? value + 1 : value).ToList();

                            currentNewVertexIndex++;
                        }
                    }

                    if (CalcIntersectionPoint(uv0, uv2, startUV, endUV, out Vector2 inP1))
                    {
                        Vector3 newVertexToAdd1;
                        Vector3 newNormalToAdd1;
                        (newVertexToAdd1, newNormalToAdd1) = GenerateVertex(inP1, uv0, uv2, v0,
                                                                                                    v2,
                                                                                                    n0, n2);

                        // Check if the vertex is already in the Tvertices with a small error margin
                        if (!tvertexSet.Contains(newVertexToAdd1))
                        {
                            originalMesh.Vertices.Insert(currentNewVertexIndex, newVertexToAdd1);
                            originalMesh.Normals.Insert(currentNewVertexIndex, newNormalToAdd1);
                            originalMesh.UV.Insert(currentNewVertexIndex, inP1);

                            indexForTriangle.Add(currentNewVertexIndex);

                            tvertexSet.Add(newVertexToAdd1);

                            // adjust hullmappings
                            int index = edgeMapping.IndexOf(currentNewVertexIndex);

                            if (index != -1)
                            {
                                edgeMapping = edgeMapping.Select((value, i) => i >= index ? value + 1 : value).ToList();

                                // insert new 
                                edgeMapping.Insert(index, currentNewVertexIndex);
                            }
                            else
                                edgeMapping.Add(currentNewVertexIndex);

                            // change values of map:
                            hullMapping = hullMapping.Select((value, i) => i >= endIndex ? value + 1 : value).ToList();

                            currentNewVertexIndex++;
                        }
                    }

                    if (VectorMathHelperMethods.CalcIntersectionPoint(uv1, uv2, startUV, endUV, out Vector2 inP2))
                    {
                        Vector3 newNormalToAdd2;
                        Vector3 newVertexToAdd2;
                        (newVertexToAdd2, newNormalToAdd2) = VectorMathHelperMethods.GenerateVertex(inP2, uv1, uv2, v1,
                                                                                                    v2,
                                                                                                    n1, n2);

                        // Check if the vertex is already in the Tvertices with a small error margin
                        if (!tvertexSet.Contains(newVertexToAdd2))
                        {
                            originalMesh.Vertices.Insert(currentNewVertexIndex, newVertexToAdd2);
                            originalMesh.Normals.Insert(currentNewVertexIndex, newNormalToAdd2);
                            originalMesh.UV.Insert(currentNewVertexIndex, inP2);

                            indexForTriangle.Add(currentNewVertexIndex);

                            tvertexSet.Add(newVertexToAdd2);

                            // adjust hull mappings
                            int index = edgeMapping.IndexOf(currentNewVertexIndex);

                            if (index != -1)
                            {
                                edgeMapping = edgeMapping.Select((value, i) => i >= index ? value + 1 : value).ToList();

                                // insert new 
                                edgeMapping.Insert(index, currentNewVertexIndex);
                            }
                            else
                                edgeMapping.Add(currentNewVertexIndex);

                            // change values of map:
                            //hullMapping[endIndex] = currentNewVertexIndex + 1;
                            hullMapping = hullMapping.Select((value, i) => i >= endIndex ? value + 1 : value).ToList();

                            currentNewVertexIndex++;
                        }
                    }
                }


                if (realStartIndex >= realEndIndex)
                {
                    indexForTriangle.Insert(0, realStartIndex);
                    indexForTriangle.Add(realEndIndex);
                }
                else
                {
                    indexForTriangle.Insert(0, realStartIndex);
                    indexForTriangle.Add(currentNewVertexIndex);
                }

                indexEdges.Add(indexForTriangle);
            }

            // make copy to sort
            List<List<int>> indexEdgesCopy = indexEdges;

            List<Vector3> verticesC = new(originalMesh.Vertices);
            List<Vector3> normalsC = new(originalMesh.Normals);
            List<Vector2> uvsC = new(originalMesh.UV);


            // till here everything looks ok. Edges has every vertex in vertices but is not sorted

            List<List<int>> indexEdgesCopy2 = new();
            // what to do: sort edge after uv order to start
            foreach (List<int> indexEdge in indexEdgesCopy)
            {
                // get uvs of edge
                List<Vector2> uvsToSort = indexEdge.Select(index => uvsC[index]).ToList();

                // sort uvs
                int firstIndex = 0;

                // Get the sorting order based on the distance to the first element
                List<int> sortingOrder = Enumerable.Range(0, uvsToSort.Count)
                                                   .OrderBy(index => Vector2.Distance(uvsToSort[index],
                                                                                      uvsToSort[firstIndex]))
                                                   .ToList();

                // Apply the same sorting order to indexEdge
                List<int> indexEdgeC = sortingOrder.Select(index => indexEdge[index]).ToList();

                indexEdgesCopy2.Add(indexEdgeC);
            }

            // indexEdgesCopy2 now has ALL hull vertices in the correct order
            // replace values with values of indexEdgesCopy2 in correct order
            // delete at vertices.Count -hull.Count, then just iterate and add

            HashSet<int> uniqueIndices = new();
            List<int> newIndices = new();

            foreach (List<int> listE in indexEdgesCopy2)
            {
                foreach (int index in listE)
                {
                    if (uniqueIndices.Add(index)) // If the index is added to the HashSet (i.e., it's unique)
                        newIndices.Add(index); // Add it to the list
                }
            }


            List<int> updatedAdditionalVertices = new();
            int indexCounter = verticesC.Count - newIndices.Count;
            foreach (int index in newIndices)
            {
                updatedAdditionalVertices.Add(indexCounter);

                originalMesh.Vertices[indexCounter] = verticesC[index];
                originalMesh.Normals[indexCounter] = normalsC[index];
                originalMesh.UV[indexCounter] = uvsC[index];
                indexCounter++;
            }

            // now, the values are updated to the sorted way.
            // create additional vertices
            // and triangle pairing
            updatedEdgeTriangleVertexIndicesPairList = new List<(int, int)>();

            // iterate over all triangles, find out of completeAdditionalVertices the 
            for (int j = 0; j < originalMesh.Triangles.Count; j += 3)
            {
                // get triangleIndex based on startingVertex. 
                int currentTriangleIndex = j / 3;

                // find vertices of original triangle
                int vertex0Index = originalMesh.Triangles[j];
                int vertex1Index = originalMesh.Triangles[j + 1];
                int vertex2Index = originalMesh.Triangles[j + 2];

                // Get the UV coordinates of the vertices
                Vector2 uv0 = originalMesh.UV[vertex0Index];
                Vector2 uv1 = originalMesh.UV[vertex1Index];
                Vector2 uv2 = originalMesh.UV[vertex2Index];

                foreach (int additionalIndex in updatedAdditionalVertices)
                {
                    Vector2 additionalUV = originalMesh.UV[additionalIndex];

                    // if additionalUV is On the edges/inside the triangle, add currentTriangleIndex to list
                    // Check if additionalUV is inside the current triangle
                    if (VectorMathHelperMethods.IsPointInsideTriangle(additionalUV, uv0, uv1, uv2))
                    {
                        // additionalUV is inside the current triangle, add currentTriangleIndex to the list
                        updatedEdgeTriangleVertexIndicesPairList.Add((currentTriangleIndex, additionalIndex));
                    }
                }
            }

            additionalVertices = updatedAdditionalVertices;
            edgeSorting = indexEdgesCopy2;
        }
    }
}
