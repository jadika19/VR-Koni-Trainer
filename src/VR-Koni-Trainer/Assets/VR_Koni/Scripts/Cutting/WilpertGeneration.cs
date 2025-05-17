using System;
using System.Collections.Generic;
using System.Linq;
using andywiecko.BurstTriangulator;
using Game.Utils.Math;
using Game.Utils.Triangulation;
using Unity.Collections;
using UnityEngine;
using VR_Koni.OperationRoom;
using Color = UnityEngine.Color;

namespace VR_Koni.Cutting
{
    /// <summary>
    ///     This script is used to cut the cervix and generate two new objects.
    ///     The current procedure works like this:
    ///     TODO:
    /// </summary>
    public static class WilpertGeneration
    {
        /// <summary>
        ///     Defines the Accuracy of the cuts. The higher it is, the more surgeryFrames will be kept. If the Distance
        ///     between the cutPoints of a surgeryFrame and its previous surgeryFrame is smaller than 1 divided by CUT_ACCURACY,
        ///     the frame will not be used for the calculations. This is really effective in speeding up calculation times.
        ///     Before, we just threw out every n-th frame which had the downside of quick and fast movements having really
        ///     bad precision because in those cases every frame would be needed and really slow and long cuts would result
        ///     in a huge amount of frames which would be so close to each other that the triangulation have trouble
        ///     generating triangles in such a small space. Values greater than 1000 seem to be accurate enough, but
        ///     using 10000 is still fast and more precise. When the accuracy is too high, unity can freeze
        ///     (point of failure not yet known)
        /// </summary>
        private const int CUT_ACCURACY = 10000;

        /// <summary>
        ///     These constants define the width and height of the renderTexture which is used to draw the surface cut
        ///     internally using the splittingShader and do calculations with it. They do not have to have the same values
        ///     but since the Cervix has 2048x2048 we will use it as well so the pixels match exactly. It will work with any
        ///     Texture Resolution though, higher than 2048 is better, lower is worse. You will see the effect of changing
        ///     this value in the Meshes that will be created from the original objects mesh data. The newly generated Seam
        ///     will not be affected.
        /// </summary>
        private const int RENDERTEXTURE_WIDTH = 2048, RENDERTEXTURE_HEIGHT = 2048;

        /// <summary>
        ///     Set to true if you want to see the debug information of the algorithm (triangles, vertices, etc. drawn into the
        ///     scene)
        /// </summary>
        private static readonly bool debugMode = false;

        /// <summary>
        ///     Generates a List of valid CutoutSegments starting with the first frame where the tool has contact with the Object
        ///     to cut
        /// </summary>
        /// <param name="surgeryRecording">The Recorded Data of a past Surgery</param>
        /// <returns>A List of valid CutoutSegments starting with the first frame where the tool has contact with the Object to cut</returns>
        private static List<CutoutSegment> GenerateWilpertSegmentsFromSurgeryRecording(
            SurgeryRecording surgeryRecording)
        {
            List<CutoutSegment> cutoutSegments = new();
            bool firstFound = false;
            List<Vector3> lastCutPointsPositions = surgeryRecording.FrameData[0].CutPoints;
            int skippedFrames = 0;
            int convertedFrames = 0;

            SurgeryFrameData lastFrame = surgeryRecording.FrameData[0];
            bool lastFrameSkipped = false;

            foreach (SurgeryFrameData frame in surgeryRecording.FrameData)
            {
                CutoutSegment cutoutSegment;
                if (frame is null) continue;
                if (frame.Inside && !firstFound)
                {
                    //Always Add first inside frame
                    cutoutSegment = ConvertSurgeryFrameToCutoutSegment(frame);
                    lastFrameSkipped = false;
                    convertedFrames++;
                    cutoutSegments.Add(cutoutSegment);
                    firstFound = true;
                    continue;
                }

                //until the first relevant frame was found, we can just skip the frames because they do not yet interact with the object
                if (!firstFound)
                    continue;

                //Exclude frames where not both sides of the wire enter the cervix because this case is not handled (yet?)
                if (frame.LowerEntryPoints.Count == 0 || frame.UpperEntryPoints.Count == 0)
                    continue;

                //We can only have one continuous cut, so if no points are inside, we already added the last frame and can ignore the rest
                if (!frame.Inside) break;

                lastFrame = frame;

                //Check if the movement distance between the frames was sufficiently high, to discard some frames in an attempt to optimize runtime
                float distance =
                    VectorMathHelperMethods.AverageDistanceElementwise(lastCutPointsPositions, frame.CutPoints);
                if (distance < 1f / CUT_ACCURACY)
                {
                    if (debugMode)
                        Debug.Log($"{nameof(GenerateWilpertSegmentsFromSurgeryRecording)}: Skipped conversion of SurgeryFrame because Distance to previous Frame was: {distance:F8}");

                    lastFrameSkipped = true;
                    skippedFrames++;
                    continue;
                }

                lastCutPointsPositions = frame.CutPoints;

                //========== Convert frameData to CutOutSegment =========//

                cutoutSegment = ConvertSurgeryFrameToCutoutSegment(frame);
                lastFrameSkipped = false;
                convertedFrames++;
                cutoutSegments.Add(cutoutSegment);
            }

            //Remember to always add last Frame to get best possible entry point geometry
            if (lastFrameSkipped)
            {
                CutoutSegment cutoutSegment = ConvertSurgeryFrameToCutoutSegment(lastFrame);
                convertedFrames++;
                cutoutSegments.Add(cutoutSegment);
            }

            float conversionRate = (float)skippedFrames / (skippedFrames + convertedFrames) * 100f;

            if (debugMode)
                Debug.Log($"{nameof(GenerateWilpertSegmentsFromSurgeryRecording)}: {conversionRate}% of SurgeryFrames were discarded during Conversion to CutoutSegment");

            cutoutSegments.RemoveAll(item => item == null);
            return cutoutSegments;
        }

        /// <summary>
        ///     Turns a surgery data frame collected during surgery into usable data for this class
        /// </summary>
        /// <param name="frame">Data collected at a specific point in time during the cutting process</param>
        /// <returns>A CutoutSegment which contains the necessary data from the frame that is needed for generating the cut</returns>
        private static CutoutSegment ConvertSurgeryFrameToCutoutSegment(SurgeryFrameData frame)
        {
            CutoutSegment cutoutSegment = new(new List<Vector3>(), frame.LowerEntryPoints, frame.UpperEntryPoints,
                                              frame.LowerEntryPointUVs, frame.UpperEntryPointUVs);

            if (cutoutSegment.LeftHits.Count != cutoutSegment.RightHits.Count) return null;

            bool previousInside = false;

            for (int i = 0; i < frame.CutPoints.Count; i++)
            {
                //If they are not equal, there was a hitpoint in between that must be added first
                if (previousInside != frame.CutPointInside[i])
                {
                    foreach (RaycastHit hit in frame.LowerEntryPoints)
                    {
                        if (VectorMathHelperMethods.IsOnSegment3D(frame.CutPoints[i - 1], frame.CutPoints[i],
                                                                  hit.point))
                            cutoutSegment.SegmentedVertices.Add(hit.point);
                    }

                    foreach (RaycastHit hit in frame.UpperEntryPoints)
                    {
                        if (VectorMathHelperMethods.IsOnSegment3D(frame.CutPoints[i - 1], frame.CutPoints[i],
                                                                  hit.point))
                            cutoutSegment.SegmentedVertices.Add(hit.point);
                    }
                }

                if (frame.CutPointInside[i])
                    cutoutSegment.SegmentedVertices.Add(frame.CutPoints[i]);
                previousInside = frame.CutPointInside[i];
            }

            return cutoutSegment;
        }


        /// <summary>
        ///     Call this Method to generate the seperated halves of the Object that was cut in surgeryRecording
        /// </summary>
        /// <param name="surgeryRecording">The complete Recording of a Surgery, containing all the data for each frame</param>
        /// <returns>The two GameObjects that are created by cutting through a GameObject</returns>
        public static (GameObject main, GameObject cutOff) MainCuttingAndGeneration(SurgeryRecording surgeryRecording)
        {
            List<CutoutSegment> cutoutSegments =
                GenerateWilpertSegmentsFromSurgeryRecording(surgeryRecording);

            if (debugMode)
            {
                foreach (CutoutSegment segment in cutoutSegments)
                {
                    for (int i = 0; i < segment.SegmentedVertices.Count - 1; i++)
                    {
                        Debug.DrawLine(segment.SegmentedVertices[i], segment.SegmentedVertices[i + 1],
                                       new Color(0, 0, (float)i / segment.SegmentedVertices.Count), 60);
                    }
                }
            }

            int layers = 0;
            foreach (CutoutSegment segment in cutoutSegments)
            {
                layers = Math.Max(layers, segment.LeftHits.Count);
            }

            GameObject objectToDestroy = surgeryRecording.OperationObject;

            RenderTexture textureToColor =
                new(RENDERTEXTURE_WIDTH, RENDERTEXTURE_HEIGHT, 16, RenderTextureFormat.ARGB32)
                {
                    enableRandomWrite = true // Enable compute shader compatibility
                };
            textureToColor.Create();


            ListMesh originalMesh = new(objectToDestroy.GetComponent<MeshFilter>().mesh);
            ListMesh workingMesh = originalMesh.Clone();

            List<Hull> hulls = new();
            for (int layer = 0; layer < layers; layer++)
            {
                Hull hull = new(cutoutSegments, layer, textureToColor.width, textureToColor.height,
                                objectToDestroy.transform);
                hulls.Add(hull);


                // determine the two sides of the sliced object. 
                // for that, dispatch a compute shader that determines all uv coordinates and their corresponding vertices
                // "inside" the polygon drawn by the raycasts on the renderTexture.
                VectorMathHelperMethods.DrawPolygon(hull.PixelCoords, textureToColor,
                                                    new Color(1f, 0, 0, (layer + 1) % 2));
                if (debugMode)
                {
                    //This variable only exists so you can inspect the triangles and drawn polygon on top of the texture if you create a breakpoint here
                    RenderTexture rt =
                        VectorMathHelperMethods.GenerateProcessedTexture(originalMesh.UV, originalMesh.Triangles,
                                                                         hull.Uvs);
                }
            }

            Vector3 position = objectToDestroy.transform.position;


            foreach (Hull hull in hulls)
            {
                /*TODO: maybe preprocess hull to get rid of intersections somehow. Does not work yet.
                if (VectorMathHelperMethods.PolygonIntersectsItself(hull.Uvs))
                {
                    InsertNewVerticesAtIntersections(hull);
                }*/

                //insert the Hull Data into the Mesh and generate new data at intersections
                InsertHullDataAndGenerateIntersections(hull, workingMesh);

                if (debugMode)
                    hull.DebugDrawSortedEdges(new Vector3(0, -3, 0), 1000);
            }

            (ListMesh cervixListMesh, ListMesh cancerListMesh) = SplitVertices(textureToColor, workingMesh, hulls);
            textureToColor.Release();

            if (debugMode)
            {
                workingMesh.DebugDrawEverything(new Vector3(-0.5f, 5, 0), 1000, drawNormals: false);
                cervixListMesh.DebugDrawEverything(new Vector3(0, 5, 0), 1000, drawNormals: false);
                cancerListMesh.DebugDrawEverything(new Vector3(0.5f, 5, 0), 1000, drawNormals: false);
            }


            foreach (Hull hull in hulls)
            {
                if (!VectorMathHelperMethods.PolygonIntersectsItself(hull.Uvs))
                {
                    TriangulateHull(cancerListMesh, hull);
                    TriangulateHull(cervixListMesh, hull);
                }
                else
                    Debug.LogError("The cut intersects itself, cannot triangulate new Triangles.");
            }

            if (debugMode)
            {
                cancerListMesh.DebugDrawTriangles(new Vector3(0.5f, 4.5f, 0), 1000);
                cervixListMesh.DebugDrawTriangles(new Vector3(0, 4.5f, 0), 1000);
            }

            (GameObject cervixObject, GameObject cancerCellsObject) =
                CreateNewGameObjects(cervixListMesh, cancerListMesh, objectToDestroy);

            // generates and triangulates the cutout surface
            GenerateCutouts(cervixObject, cancerCellsObject, position, cutoutSegments);

            return (cervixObject, cancerCellsObject);
        }


        /// <summary>
        ///     Work in progress, might remove this method again, because the approach itself might be wrong... DO NOT USE, DOES
        ///     NOT WORK YET
        /// </summary>
        /// <param name="hull"></param>
        private static void InsertNewVerticesAtIntersections(Hull hull)
        {
            if (VectorMathHelperMethods.PolygonIntersectsItself(hull.Uvs, out List<Vector2> intersectionPoints,
                                                                out List<(int edge1, int edge2)>
                                                                    indicesOfIntersectingEdges))
            {
                List<(Vector3 vertex, Vector3 normal, Vector2 uv)> newVertices = new();
                for (int i = 0; i < indicesOfIntersectingEdges.Count; i++)
                {
                    int index1 = indicesOfIntersectingEdges[i].edge1;
                    int index2 = (index1 + 1) % hull.VertexCount;
                    (Vector3 vertex, Vector3 normal) = VectorMathHelperMethods.GenerateVertex(intersectionPoints[i],
                                                                                              hull.Uvs
                                                                                                  [index1],
                                                                                              hull.Uvs
                                                                                                  [index2],
                                                                                              hull.Vertices
                                                                                                  [index1],
                                                                                              hull.Vertices
                                                                                                  [index2],
                                                                                              hull.Normals
                                                                                                  [index1],
                                                                                              hull.Normals
                                                                                                  [index2]);
                    newVertices.Add((vertex, normal, intersectionPoints[i]));
                }

                //Insert the intersection Points into the hull Lists at the correct positions. Adding +i*2 at each iteration, because the following indices increment twice after inserting the intersection point into both edges
                for (int i = 0; i < indicesOfIntersectingEdges.Count; i++)
                {
                    int insertionIndex = indicesOfIntersectingEdges[i].edge1 + 1 + i * 2;
                    hull.Vertices.Insert(insertionIndex, newVertices[i].vertex);
                    hull.Normals.Insert(insertionIndex, newVertices[i].normal);
                    hull.Uvs.Insert(insertionIndex, newVertices[i].uv);

                    insertionIndex = indicesOfIntersectingEdges[i].edge2 + 1 + i * 2;
                    hull.Vertices.Insert(insertionIndex, newVertices[i].vertex);
                    hull.Normals.Insert(insertionIndex, newVertices[i].normal);
                    hull.Uvs.Insert(insertionIndex, newVertices[i].uv);
                }
            }
        }

        /// <summary>
        ///     Triangulates new Triangles for listMeshToTriangulate to connect the boundary vertices to the vertices of hull to
        ///     close the gap.
        /// </summary>
        /// <param name="listMeshToTriangulate">The Mesh Data that gets new triangles</param>
        /// <param name="hull">The Data structure containing the hull vertices and UVs</param>
        private static void TriangulateHull(ListMesh listMeshToTriangulate, Hull hull)
        {
            // Create a HashSet to efficiently check for duplicate vertices
            List<Vector2> triangulationVertices = new();
            List<int> constraintEdgesList = new();
            Dictionary<int, int> localToTriangulationMeshIndex = new();

            int index = 0;
            foreach (Vector2 uv in hull.Uvs)
            {
                triangulationVertices.Add(uv);

                //Always add the edge between this and the next point to list for Triangulator to use
                constraintEdgesList.Add(index);
                constraintEdgesList.Add((index + 1) % hull.VertexCount);
                localToTriangulationMeshIndex.Add(index, listMeshToTriangulate.UV.IndexOf(uv));

                if (debugMode)
                {
                    DebugDrawVertex(listMeshToTriangulate.Vertices[localToTriangulationMeshIndex[index]] * 1000 + Vector3.up * 2,
                                    Color.red, 0.005f);
                }

                index++;
            }

            int firstEdgeIndex = index;

            List<Vector2> edgeVerticesToConnectHullTo = hull.GetEdgeUVsForListMesh(listMeshToTriangulate);

            if (debugMode)
            {
                foreach (Vector2 edgeUV in edgeVerticesToConnectHullTo)
                {
                    DebugDrawVertex(listMeshToTriangulate.Vertices[listMeshToTriangulate.UV.IndexOf(edgeUV)] * 1000 + Vector3.up * 2,
                                    Color.magenta, 0.005f);
                }
            }

            if (edgeVerticesToConnectHullTo.Count >
                3) //until count==3 the order is obvious and does not need to be determined
            {
                edgeVerticesToConnectHullTo =
                    VectorMathHelperMethods.GetBoundaryVerticesInCorrectOrder(listMeshToTriangulate,
                                                                              edgeVerticesToConnectHullTo);
            }

            for (int i = 0; i < edgeVerticesToConnectHullTo.Count; i++)
            {
                if (edgeVerticesToConnectHullTo.Count >=
                    3) //only add constraints if there actually was a triangle present
                {
                    constraintEdgesList.Add(index);
                    if (i < edgeVerticesToConnectHullTo.Count - 1)
                        constraintEdgesList.Add(index + 1);
                    else
                        constraintEdgesList.Add(firstEdgeIndex);
                }

                Vector2 vector2 = edgeVerticesToConnectHullTo[i];
                triangulationVertices.Add(vector2);
                localToTriangulationMeshIndex.Add(index, listMeshToTriangulate.UV.IndexOf(vector2));

                if (debugMode)
                {
                    DebugDrawVertex(listMeshToTriangulate.Vertices[localToTriangulationMeshIndex[index]] * 1000 + Vector3.up * 2,
                                    Color.green, 0.005f);
                }

                index++;
            }

            if (debugMode)
            {
                for (int i = 0; i < constraintEdgesList.Count; i += 2)
                {
                    Debug.DrawLine(listMeshToTriangulate.Vertices[localToTriangulationMeshIndex[constraintEdgesList[i]]] * 1000 + Vector3.up * 2,
                                   listMeshToTriangulate.Vertices
                                       [localToTriangulationMeshIndex[constraintEdgesList[i + 1]]] * 1000 +
                                   Vector3.up * 2, Color.yellow, 1000);
                }
            }


            List<Vector2> holePositions = new();

            if (edgeVerticesToConnectHullTo.Count >=
                3) //if the edgevertices can't form at least one triangle, then there is logically no hole in the middle
            {
                //Find out which middle point shall be used to prevent triangulation between original vertices which already have their triangles
                Vector2 lowestHullPoint = VectorMathHelperMethods.GetLowestPoint(hull.Uvs);
                Vector2 lowestEdgePoint = VectorMathHelperMethods.GetLowestPoint(edgeVerticesToConnectHullTo);

                if (lowestHullPoint.y < lowestEdgePoint.y)
                {
                    Vector2 middlePoint = FindApproximateMiddlePoint(edgeVerticesToConnectHullTo);
                    holePositions.Add(middlePoint);
                }
                else
                {
                    Vector2 middlePoint = FindApproximateMiddlePoint(hull.Uvs);
                    holePositions.Add(middlePoint);
                }
            }

            using NativeArray<int> constraintEdges = new(constraintEdgesList.ToArray(), Allocator.Persistent);
            using NativeArray<Vector2> positions = new(triangulationVertices.ToArray(), Allocator.Persistent);
            using NativeArray<Vector2> holes = new(holePositions.ToArray(), Allocator.Persistent);

            if (debugMode)
            {
                foreach (Vector2 position in positions)
                {
                    DebugDrawVertex((Vector3)position + Vector3.down * 2, Color.red, 0.002f);
                }

                foreach (Vector2 hole in holes)
                {
                    DebugDrawVertex((Vector3)hole + Vector3.down * 2, Color.cyan, 0.005f);
                }

                for (int i = 0; i < constraintEdgesList.Count; i += 2)
                {
                    Debug.DrawLine((Vector3)positions[constraintEdgesList[i]] + Vector3.down * 2,
                                   (Vector3)positions[constraintEdgesList[i + 1]] + Vector3.down * 2, Color.yellow,
                                   1000);
                }
            }

            using Triangulator<Vector2> triangulator = new(Allocator.Persistent)
            {
                Input =
                {
                    Positions = positions,
                    ConstraintEdges = constraintEdges,
                    HoleSeeds = holes
                },
                Settings =
                {
                    RestoreBoundary = false
                }
            };

            triangulator.Run();

            NativeList<int> triangles = triangulator.Output.Triangles;

            for (int i = 0; i < triangles.Length; i++)
            {
                listMeshToTriangulate.Triangles.Add(localToTriangulationMeshIndex[triangles[i]]);
            }
        }


        /// <summary>
        ///     Calculates the Average of all vertices
        /// </summary>
        /// <param name="vertices"></param>
        /// <returns>A Point which is the Average of vertices</returns>
        private static Vector2 FindApproximateMiddlePoint(List<Vector2> vertices)
        {
            Vector2 addedTogether = Vector2.zero;
            foreach (Vector2 vertex in vertices)
            {
                addedTogether += vertex;
            }

            return addedTogether / vertices.Count;
        }


        /// <summary>
        ///     Splits the vertices of a mesh into two separate mesh lists based on the texture and UV mappings. Adds additional
        ///     vertices from all hulls into both meshes.
        /// </summary>
        /// <param name="textureToColor">The texture used to determine the region classification (e.g., cancer or cervix).</param>
        /// <param name="workingMesh">The mesh being divided into two separate lists based on UV mappings.</param>
        /// <param name="hulls">
        ///     A list of hull objects used to aid in the vertex classification process. Contains additional
        ///     Vertices that belong to both cancer and cervix
        /// </param>
        /// <returns>
        ///     A tuple containing two meshes: one representing the cervix region and the other representing the cancer
        ///     region.
        /// </returns>
        private static (ListMesh cervixListMesh, ListMesh cancerListMesh) SplitVertices(
            RenderTexture textureToColor, ListMesh workingMesh, List<Hull> hulls)
        {
            List<Vector3> additionalVertices = new();
            foreach (Hull hull in hulls)
            {
                additionalVertices.AddRange(hull.Vertices);
            }

            ListMesh cancerListMesh = new();
            List<int> vertexIndicesCancerMesh = new();

            ListMesh cervixListMesh = new();
            List<int> vertexIndicesCervixMesh = new();

            List<(int, int)> edgeTriangleVertexIndicesPairList = new();
            foreach (Hull hull in hulls)
            {
                edgeTriangleVertexIndicesPairList.AddRange(hull.EdgeTriangleVertexIndicesPairList);
            }

            // ===== Divide =====

            // Ensure the RenderTexture is active
            RenderTexture.active = textureToColor;

            // Create a new Texture2D to store the pixels
            Texture2D texture = new(textureToColor.width, textureToColor.height);

            // Read pixels from the RenderTexture into the Texture2D
            texture.ReadPixels(new Rect(0, 0, textureToColor.width, textureToColor.height), 0, 0);
            texture.Apply(); // Apply changes to the Texture2D

            // Now, 'texture' contains the pixel data from the RenderTexture

            // Reset the active RenderTexture
            RenderTexture.active = null;

            // store the indices of the original order in the two lists. Necessary for later accessing the correct indices
            int i = 0;

            // iterate over every uv in the BuildMesh to divide vertices into cancer and cervix
            foreach (Vector2 uv in workingMesh.UV)
            {
                Color pixelColor = texture.GetPixelBilinear(uv.x, uv.y);

                // add to both meshes if in additionalVertices
                if (additionalVertices.Contains(workingMesh.Vertices[i]))
                {
                    cervixListMesh.AddOne(workingMesh.Vertices[i], workingMesh.UV[i], workingMesh.Normals[i]);
                    cancerListMesh.AddOne(workingMesh.Vertices[i], workingMesh.UV[i], workingMesh.Normals[i]);

                    vertexIndicesCancerMesh.Add(i);
                }

                //belongs to cancer
                else if (pixelColor == Color.red)
                {
                    // add corresponding vertex to the list
                    cancerListMesh.AddOne(workingMesh.Vertices[i], workingMesh.UV[i], workingMesh.Normals[i]);

                    vertexIndicesCancerMesh.Add(i);
                }

                //belongs to cervix
                else
                {
                    // add corresponding vertex to the list
                    cervixListMesh.AddOne(workingMesh.Vertices[i], workingMesh.UV[i], workingMesh.Normals[i]);

                    vertexIndicesCervixMesh.Add(i);
                }

                i++;
            }

            for (int j = 0; j < workingMesh.Triangles.Count; j += 3)
            {
                int triangleIndex = j / 3;

                // first check that the triangle is not part of any hitpoints or intersections
                if (edgeTriangleVertexIndicesPairList.Any(pair => pair.Item1 == triangleIndex)) continue;

                int vertexIndex0 = workingMesh.Triangles[j];
                int vertexIndex1 = workingMesh.Triangles[j + 1];
                int vertexIndex2 = workingMesh.Triangles[j + 2];

                // Check if all three vertices of the triangle belong to the cancer or cervix mesh
                if (vertexIndicesCancerMesh.Contains(vertexIndex0) &&
                    vertexIndicesCancerMesh.Contains(vertexIndex1) &&
                    vertexIndicesCancerMesh.Contains(vertexIndex2))
                {
                    cancerListMesh.AddTriangleIndices(vertexIndicesCancerMesh.IndexOf(vertexIndex0),
                                                      vertexIndicesCancerMesh.IndexOf(vertexIndex1),
                                                      vertexIndicesCancerMesh.IndexOf(vertexIndex2));
                }
                else if (vertexIndicesCervixMesh.Contains(vertexIndex0) &&
                         vertexIndicesCervixMesh.Contains(vertexIndex1) &&
                         vertexIndicesCervixMesh.Contains(vertexIndex2))
                {
                    cervixListMesh.AddTriangleIndices(vertexIndicesCervixMesh.IndexOf(vertexIndex0),
                                                      vertexIndicesCervixMesh.IndexOf(vertexIndex1),
                                                      vertexIndicesCervixMesh.IndexOf(vertexIndex2));
                }
            }

            return (cervixListMesh, cancerListMesh);
        }

        /// <summary>
        ///     Initialize game objects. They are empty but with a mesh filter and the cutout also has a MeshRenderer
        /// </summary>
        private static (GameObject main, GameObject cutOff) CreateNewGameObjects(
            ListMesh cervixListMesh, ListMesh cancerListMesh, GameObject objectToDestroy)
        {
            GameObject cancerCellsObject = new(objectToDestroy.name + "_CUTOUT");
            cancerCellsObject.AddComponent<MeshFilter>();
            GameObject cervixObject = new(objectToDestroy.name + "_CUT");
            cervixObject.AddComponent<MeshFilter>();

            cervixObject.GetComponent<MeshFilter>().mesh = cervixListMesh.ToUnityMesh();
            cancerCellsObject.GetComponent<MeshFilter>().mesh = cancerListMesh.ToUnityMesh();

            Vector3 pos = objectToDestroy.transform.position;
            Quaternion qua = objectToDestroy.transform.rotation;
            Vector3 scale = objectToDestroy.transform.localScale;

            cervixObject.transform.position = pos;
            cervixObject.transform.rotation = qua;
            cervixObject.transform.localScale = scale;

            cancerCellsObject.transform.position = pos;
            cancerCellsObject.transform.rotation = qua;
            cancerCellsObject.transform.localScale = scale;


            // Load the material from the specified path
            //TODO: restore original material to make this algorithm work for any object with different materials
            Material existingMaterial = Resources.Load<Material>("Preset_drawn_Trible");
            MeshRenderer cmR = cervixObject.AddComponent<MeshRenderer>();
            cmR.material = new Material(existingMaterial);

            // set new material 
            MeshRenderer cxR = cancerCellsObject.AddComponent<MeshRenderer>();
            cxR.material = new Material(existingMaterial);

            return (cervixObject, cancerCellsObject);
        }

        /// <summary>
        ///     Inserts vertex, normal, and UV information from a given hull into the working mesh while avoiding duplicates.
        /// </summary>
        /// <param name="hull">The source hull containing vertices, normals, and UVs to be added.</param>
        /// <param name="workingMesh">The target mesh structure where the hull information will be inserted.</param>
        private static void InsertHullInformation
        (
            Hull hull,
            ListMesh workingMesh
        )
        {
            // Create a HashSet to efficiently check for duplicate vertices
            HashSet<Vector3> vertexSet = new(workingMesh.Vertices, new Vector3EqualityComparer());

            // iterate through every Edge point. Currently, this is the result of the Giftwrapping Algorithm, but it could 
            // later be every point forming a line of every drawn pixel in the correct order for more accurate results


            for (int i = 0; i < hull.VertexCount; i++)
            {
                // generate vertex at correct position
                Vector3 vertex = hull.Vertices[i];

                // copy normal (could potentially not be perfectly accurate but good enough. For maybe better results triangulate with other normals )
                Vector3 normal = hull.Normals[i];

                // get UV coordinate of hullPixel
                Vector2 hullUV = hull.Uvs[i];

                // Check if the vertex is already in the vertices
                if (!vertexSet.Contains(vertex))
                {
                    workingMesh.Vertices.Add(vertex);
                    workingMesh.Normals.Add(normal);
                    workingMesh.UV.Add(hullUV);

                    // Add the vertex to the HashSet
                    vertexSet.Add(vertex);
                }
            }
        }


        /// <summary>
        ///     Converts the result of a Delaunay triangulation into a unique ListMesh by removing duplicate vertices
        ///     and remapping the indices accordingly.
        /// </summary>
        /// <param name="listMesh">The input ListMesh from Delaunay triangulation containing vertices and triangles.</param>
        /// <returns>A new ListMesh with only unique vertices and updated triangle indices.</returns>
        private static ListMesh ConvertDelaunayResult(ListMesh listMesh)
        {
            Dictionary<int, int> indexDictionary = new();

            ListMesh convertedListMesh = new();

            List<Vector3> convertedVertices = convertedListMesh.Vertices;

            int i = 0;
            foreach (Vector3 delaunayVertex in listMesh.Vertices)
            {
                if (!convertedVertices.Contains(delaunayVertex))
                {
                    convertedVertices.Add(delaunayVertex);
                    indexDictionary.Add(i, convertedVertices.Count - 1);
                }
                else
                    indexDictionary.Add(i, convertedVertices.IndexOf(delaunayVertex));

                i++;
            }

            // newVertexList now contains only unique vertices (should be the same as the original)
            // indexDirectory maps the delaunay Vertices indices to the new newVertexList indices
            // create a new indices list with the help of the indexDirectory

            List<int> convertedIndices = convertedListMesh.Triangles;

            foreach (int delaunayIndex in listMesh.Triangles)
            {
                if (indexDictionary.TryGetValue(delaunayIndex, out int value))
                    convertedIndices.Add(value);
            }

            return convertedListMesh;
        }


        /// <summary>
        ///     Generates the seam created by the cutpoints that were inside the cervix. Creates two gameObejcts with that mesh and
        ///     assigns one as a child of the cervix and the other as the child of cancer
        /// </summary>
        /// <param name="cervixObject"></param>
        /// <param name="cancerCellsObject"></param>
        /// <param name="middlePoint">The MiddlePoint of the</param>
        /// <param name="cutoutSegmentsInput"></param>
        /// <returns></returns>
        private static void GenerateCutouts(GameObject cervixObject,
                                            GameObject cancerCellsObject,
                                            Vector3 middlePoint,
                                            List<CutoutSegment> cutoutSegmentsInput)
        {
            List<Vector3> vertices = new();
            List<Vector3> normals = new();
            List<Vector2> uvs = new();
            List<List<Vector2>> hullVerticesInUvSpaceLists = new();

            float totalLength = 0f;
            List<float> segmentLengths = new();
            foreach (CutoutSegment segment in cutoutSegmentsInput)
            {
                float segmentLength = 0f;
                for (int i = 0; i < segment.SegmentedVertices.Count - 1; i++)
                {
                    segmentLength += Vector3.Distance(segment.SegmentedVertices[i], segment.SegmentedVertices[i + 1]);
                }

                segmentLengths.Add(segmentLength);
                totalLength += segmentLength;
            }

            float cumulativeULength = 0f;
            for (int index = 0; index < cutoutSegmentsInput.Count; index++)
            {
                CutoutSegment segment = cutoutSegmentsInput[index];
                float segmentLength = segmentLengths[index];

                float cumulativeVLength = 0f;
                for (int i = 0; i < segment.SegmentedVertices.Count; i++)
                {
                    float u = totalLength > 0 ? cumulativeULength / totalLength
                        : (float)index / cutoutSegmentsInput.Count;

                    float v;
                    if (segmentLength > 0)
                    {
                        if (i > 0)
                        {
                            cumulativeVLength +=
                                Vector3.Distance(segment.SegmentedVertices[i - 1], segment.SegmentedVertices[i]);
                        }

                        v = cumulativeVLength / segmentLength;
                    }
                    else
                        v = (float)i / segment.SegmentedVertices.Count; // Fallback, if the segment length is invalid


                    Vector3 vertex = segment.SegmentedVertices[i];
                    vertices.Add(vertex);

                    // normal is normalized vector from vertex to middle point
                    Vector3 normal = (vertex - middlePoint).normalized;
                    normals.Add(normal);

                    uvs.Add(new Vector2(u, v));

                    for (int layer = 0; layer < segment.LeftHits.Count; layer++)
                    {
                        if (layer > hullVerticesInUvSpaceLists.Count - 1)
                            hullVerticesInUvSpaceLists.Add(new List<Vector2>());
                        if (segment.LeftHits[layer].point == vertex || segment.RightHits[layer].point == vertex)
                            hullVerticesInUvSpaceLists[layer].Add(new Vector2(u, v));
                    }
                }

                cumulativeULength += segmentLength;
            }

            List<int> triangles = TriangulateVertices(uvs, hullVerticesInUvSpaceLists);


            // create two gameObjects
            GameObject cervixCutout = new(cervixObject.name + "_CUT");
            MeshFilter cervixCutoutMeshFilter = cervixCutout.AddComponent<MeshFilter>();
            cervixCutoutMeshFilter.mesh = new Mesh();

            cervixCutoutMeshFilter.mesh.SetVertices(vertices);
            cervixCutoutMeshFilter.mesh.SetNormals(normals);
            cervixCutoutMeshFilter.mesh.uv = uvs.ToArray();
            cervixCutoutMeshFilter.mesh.triangles = triangles.ToArray();

            cervixCutoutMeshFilter.mesh.RecalculateNormals();


            // make triangles cw of cervixCutout
            List<int> cervixTriangles = VectorMathHelperMethods.ConvertToCwOrder(triangles);

            GameObject cancerCutout = new(cervixObject.name + "_CUTOUT");
            MeshFilter cancerCutoutMeshFilter = cancerCutout.AddComponent<MeshFilter>();
            cancerCutoutMeshFilter.mesh = new Mesh();

            // normals for the cancerMesh must be reversed
            List<Vector3> cutoutMeshCervixNormals = new();
            foreach (Vector3 normal in normals)
            {
                cutoutMeshCervixNormals.Add(normal * -1);
            }

            cancerCutoutMeshFilter.mesh.SetVertices(vertices);
            cancerCutoutMeshFilter.mesh.SetNormals(cutoutMeshCervixNormals);
            cancerCutoutMeshFilter.mesh.uv = uvs.ToArray();
            cancerCutoutMeshFilter.mesh.triangles = cervixTriangles.ToArray();

            cancerCutoutMeshFilter.mesh.RecalculateNormals();


            // set new material
            // Load the material from the specified path
            Material existingMaterial = Resources.Load<Material>("CutoutMaterial");

            MeshRenderer mrCervix = cervixCutout.AddComponent<MeshRenderer>();
            mrCervix.material = existingMaterial;

            MeshRenderer mrCancer = cancerCutout.AddComponent<MeshRenderer>();
            mrCancer.material = existingMaterial;

            // set as child
            cervixCutout.transform.SetParent(cervixObject.transform);
            cancerCutout.transform.SetParent(cancerCellsObject.transform);
        }

        /// <summary>
        ///     Performs triangulation of vertices based on the given UV coordinates and hull constraints.
        /// </summary>
        /// <param name="uvs">A list of 2D UV coordinates representing the vertices to be triangulated.</param>
        /// <param name="hullCoordinates">
        ///     A list of lists containing the constraints for the triangulation, represented as 2D hull
        ///     coordinates.
        /// </param>
        /// <returns>A list of integer indices representing the resulting triangulated vertices.</returns>
        private static List<int> TriangulateVertices(List<Vector2> uvs, List<List<Vector2>> hullCoordinates)
        {
            List<int> trianglesToAdd = new();
            List<List<Vector2>> constraints = new();

            DelaunayTriangulation delaunayTriangulation = new();
            // sort vertices
            List<Vector2> sortedUVs = VectorMathHelperMethods.SortCcw(uvs);
            for (int i = 1; i < hullCoordinates.Count; i += 2)
            {
                constraints.Add(VectorMathHelperMethods.SortCcw(hullCoordinates[i]));
            }

            delaunayTriangulation.Triangulate(sortedUVs, 0, constraints);
            List<Triangle2D> delaunayOutput = new();
            delaunayTriangulation.GetTrianglesDiscardingHoles(delaunayOutput);

            ListMesh delaunayListMesh = new(VectorMathHelperMethods.CreateMeshFromTriangles(delaunayOutput));

            // reduce duplicates and get unique lists
            ListMesh convertedListMesh = ConvertDelaunayResult(delaunayListMesh);

            foreach (int index in convertedListMesh.Triangles)
            {
                Vector2 v2 = new(convertedListMesh.Vertices[index].x, convertedListMesh.Vertices[index].y);

                float tolerance = 0.001f;
                int closestIndex = VectorMathHelperMethods.FindClosestUVIndex(v2, uvs, tolerance);

                trianglesToAdd.Add(closestIndex);
            }

            return trianglesToAdd;
        }


        /// <summary>
        ///     Inserts the mesh information created by intersections into the hull and working mesh,
        ///     sorts and updates vertex and edge mappings, and modifies the original mesh accordingly.
        /// </summary>
        /// <param name="hull">The hull object containing vertex and edge information to process and update.</param>
        /// <param name="workingMesh">The working mesh where intersections and updates are applied.</param>
        private static void InsertHullDataAndGenerateIntersections
        (
            Hull hull,
            ListMesh workingMesh
        )
        {
            int lastIndexBeforeInsertion = workingMesh.Vertices.Count;
            // insert the mesh information created by the seam
            // after this, the created vertices are inserted into the original mesh but in the order of creation, starting on the left side
            // and then iterating the right side backwards. Thus, the order is some sort of circle
            InsertHullInformation(hull, workingMesh);


            // keep track of intended indices
            List<int> additionalIndices = new();

            // Create HashSet for efficient duplicate checking
            HashSet<Vector3> vertexSet = new(workingMesh.Vertices, new Vector3EqualityComparer());
            HashSet<Vector2> uvSet = new(new Vector2EqualityComparer());

            ListMesh newDataToInsertIntoWorkingMesh = new();
            Dictionary<int, List<int>> hullEdgeIndexToNewDataIndexMap = new();


            // iterate every hull edge
            for (int hullEdgeIndex = 0; hullEdgeIndex < hull.VertexCount; hullEdgeIndex++)
            {
                additionalIndices.Add(hullEdgeIndex + lastIndexBeforeInsertion);

                int startIndex = hullEdgeIndex;
                int endIndex = (hullEdgeIndex + 1) % hull.VertexCount;


                // get hull edge in UV Space
                Vector2 startUV = hull.Uvs[startIndex];
                Vector2 endUV = hull.Uvs[endIndex];

                // iterate through every triangle edge
                // should always include two triangles
                for (int j = 0; j < workingMesh.Triangles.Count; j += 3)
                {
                    // find vertices of original triangle
                    int vertex0Index = workingMesh.Triangles[j];
                    int vertex1Index = workingMesh.Triangles[j + 1];
                    int vertex2Index = workingMesh.Triangles[j + 2];

                    // Get the UV coordinates of the vertices
                    Vector2[] uvs =
                    {
                        workingMesh.UV[vertex0Index], workingMesh.UV[vertex1Index], workingMesh.UV[vertex2Index]
                    };

                    // get vertices
                    Vector3[] vertices =
                    {
                        workingMesh.Vertices[vertex0Index], workingMesh.Vertices[vertex1Index],
                        workingMesh.Vertices[vertex2Index]
                    };

                    // get normals
                    Vector3[] normals =
                    {
                        workingMesh.Normals[vertex0Index], workingMesh.Normals[vertex1Index],
                        workingMesh.Normals[vertex2Index]
                    };

                    // find ALL intersections between hull edge and triangle edge. Between 1 - 3 intersections.
                    // remember which edge: 
                    // v0-v1, v0-v2, v1-2

                    (int edgeStart, int edgeEnd)[] edges =
                    {
                        (0, 1), (0, 2), (1, 2)
                    };

                    for (int triangleEdge = 0; triangleEdge < 3; triangleEdge++)
                    {
                        if (VectorMathHelperMethods.CalcIntersectionPoint2D(uvs[edges[triangleEdge].edgeStart],
                                                                            uvs[edges[triangleEdge].edgeEnd],
                                                                            startUV, endUV,
                                                                            out Vector2 intersectionPoint))
                        {
                            //Add all vertex indices of the intersected triangle
                            foreach (Vector2 uv in uvs)
                            {
                                if (uvSet.Add(uv))
                                    hull.EdgeUVs.Add(uv);
                            }

                            (Vector3 newVertexToAdd, Vector3 newNormalToAdd) =
                                VectorMathHelperMethods.GenerateVertex(intersectionPoint,
                                                                       uvs[edges[triangleEdge].edgeStart],
                                                                       uvs[edges[triangleEdge].edgeEnd],
                                                                       vertices[edges[triangleEdge].edgeStart],
                                                                       vertices[edges[triangleEdge].edgeEnd],
                                                                       normals[edges[triangleEdge].edgeStart],
                                                                       normals[edges[triangleEdge].edgeEnd]);

                            // Check if the vertex is already in the Tvertices
                            if (!vertexSet.Contains(newVertexToAdd))
                            {
                                additionalIndices.Add(-1);
                                newDataToInsertIntoWorkingMesh.AddOne(newVertexToAdd, intersectionPoint,
                                                                      newNormalToAdd);
                                if (!hullEdgeIndexToNewDataIndexMap.ContainsKey(hullEdgeIndex))
                                    hullEdgeIndexToNewDataIndexMap.Add(hullEdgeIndex, new List<int>());
                                hullEdgeIndexToNewDataIndexMap[hullEdgeIndex]
                                    .Add(newDataToInsertIntoWorkingMesh.Vertices.Count - 1);

                                vertexSet.Add(newVertexToAdd);
                            }
                        }
                    }
                }
            }

            ListMesh newDataSorted =
                SortNewVertexIndicesForEachEdge(newDataToInsertIntoWorkingMesh, hullEdgeIndexToNewDataIndexMap, hull);

            for (int i = 0; i < newDataSorted.Vertices.Count; i++)
            {
                //Add new generated Vertices at the end of the list
                Vector3 vertex = newDataSorted.Vertices[i];
                Vector3 normal = newDataSorted.Normals[i];
                Vector2 uv = newDataSorted.UV[i];
                workingMesh.AddOne(vertex, uv, normal);

                //Replace the placeholder value (-1) with the index that the new vertex was inserted at
                int index = additionalIndices.FindIndex(x => x == -1);
                additionalIndices[index] = workingMesh.Vertices.Count - 1;
            }


            // now, the values are updated to the sorted way.
            // create additional vertices
            // and triangle pairing

            // iterate over all triangles
            for (int j = 0; j < workingMesh.Triangles.Count; j += 3)
            {
                // get triangleIndex based on startingVertex. 
                int currentTriangleIndex = j / 3;

                // find vertices of original triangle
                int vertex0Index = workingMesh.Triangles[j];
                int vertex1Index = workingMesh.Triangles[j + 1];
                int vertex2Index = workingMesh.Triangles[j + 2];

                // Get the UV coordinates of the vertices
                Vector2 uv0 = workingMesh.UV[vertex0Index];
                Vector2 uv1 = workingMesh.UV[vertex1Index];
                Vector2 uv2 = workingMesh.UV[vertex2Index];

                foreach (int additionalIndex in additionalIndices)
                {
                    Vector2 additionalUV = workingMesh.UV[additionalIndex];

                    // if additionalUV is On the edges/inside the triangle, add currentTriangleIndex to list
                    // Check if additionalUV is inside the current triangle
                    if (VectorMathHelperMethods.IsPointInsideTriangle(additionalUV, uv0, uv1, uv2))
                    {
                        // additionalUV is inside the current triangle, add currentTriangleIndex to the list
                        hull.EdgeTriangleVertexIndicesPairList.Add((currentTriangleIndex, additionalIndex));
                    }
                }
            }

            // fill add vertices
            hull.Uvs.Clear();
            hull.Vertices.Clear();
            hull.Normals.Clear();
            foreach (int index in additionalIndices)
            {
                if (!hull.Uvs.Contains(workingMesh.UV[index]))
                {
                    hull.ExternalToLocalIndexMap.Add(index, hull.Vertices.Count);
                    hull.LocalToExternalIndexMap.Add(hull.Vertices.Count, index);
                    hull.Vertices.Add(workingMesh.Vertices[index]);
                    hull.Uvs.Add(workingMesh.UV[index]);
                    hull.Normals.Add(workingMesh.Normals[index]);
                }
            }

            hull.SortedEdges.Clear();

            for (int i = 0; i < hull.VertexCount; i++)
            {
                hull.SortedEdges.Add(new List<int>
                {
                    hull.LocalToExternalIndexMap[i],
                    hull.LocalToExternalIndexMap[(i + 1) % hull.VertexCount]
                });
            }
        }

        private static ListMesh SortNewVertexIndicesForEachEdge(ListMesh newDataToInsertIntoWorkingMesh,
                                                                Dictionary<int, List<int>>
                                                                    hullEdgeIndexToNewDataIndexMap, Hull hull)
        {
            ListMesh sortedListMesh = new();

            for (int edgeIndex = 0; edgeIndex < hull.VertexCount; edgeIndex++)
            {
                if (hullEdgeIndexToNewDataIndexMap.TryGetValue(edgeIndex, out List<int> newIndices))
                {
                    Vector2 startUV = hull.Uvs[edgeIndex];
                    Vector2 endUV = hull.Uvs[(edgeIndex + 1) % hull.VertexCount];

                    Vector2 hullEdge = endUV - startUV;

                    newIndices.Sort((pointA, pointB) =>
                    {
                        // Calculate the vector from the startUV to each point's UV
                        Vector2 vectorToA = newDataToInsertIntoWorkingMesh.UV[pointA] - startUV;
                        Vector2 vectorToB = newDataToInsertIntoWorkingMesh.UV[pointB] - startUV;

                        // Calculate the scalar projection value for each point using the dot product
                        float projectionA = Vector2.Dot(vectorToA, hullEdge);
                        float projectionB = Vector2.Dot(vectorToB, hullEdge);

                        // Compare the projection values to sort
                        return projectionA.CompareTo(projectionB);
                    });

                    foreach (int newIndex in newIndices)
                    {
                        Vector3 vertex = newDataToInsertIntoWorkingMesh.Vertices[newIndex];
                        Vector3 normal = newDataToInsertIntoWorkingMesh.Normals[newIndex];
                        Vector2 uv = newDataToInsertIntoWorkingMesh.UV[newIndex];
                        sortedListMesh.AddOne(vertex, uv, normal);
                    }
                }
            }

            return sortedListMesh;
        }

        private static void DebugDrawVertex(Vector3 vertex, Color color, float size = 0.1f)
        {
            Debug.DrawRay(vertex, Vector3.up * size, color, 1000);
            Debug.DrawRay(vertex, Vector3.down * size, color, 1000);
            Debug.DrawRay(vertex, Vector3.left * size, color, 1000);
            Debug.DrawRay(vertex, Vector3.right * size, color, 1000);
            Debug.DrawRay(vertex, Vector3.forward * size, color, 1000);
            Debug.DrawRay(vertex, Vector3.back * size, color, 1000);
        }
    }
}
