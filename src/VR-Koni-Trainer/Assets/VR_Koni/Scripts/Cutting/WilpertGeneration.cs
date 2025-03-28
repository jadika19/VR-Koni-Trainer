using System.Collections.Generic;
using System.Linq;
using Game.Utils.Math;
using Game.Utils.Triangulation;
using Unity.Mathematics;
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
                if (frame == surgeryRecording.FirstInsideFrame)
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
                if (frame.LowerHit.collider is null || frame.UpperHit.collider is null)
                    continue;

                //We can only have one continuous cut, so if no points are inside, we already added the last frame and can ignore the rest
                if (!frame.Inside) break;
                
                lastFrame = frame;
                
                //Check if the movement distance between the frames was sufficiently high, to discard some frames in an attempt to optimize runtime
                float distance =
                    VectorMathHelperMethods.AverageDistanceElementwise(lastCutPointsPositions, frame.CutPoints);
                if (distance < 1f / CUT_ACCURACY)
                {
                    //Debug.Log($"{nameof(GenerateWilpertSegmentsFromSurgeryRecording)}: Skipped conversion of SurgeryFrame because Distance to previous Frame was: {distance:F8}");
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
            Debug.Log($"{nameof(GenerateWilpertSegmentsFromSurgeryRecording)}: {conversionRate}% of SurgeryFrames where discarded during Conversion to CutoutSegment");
            return cutoutSegments;
        }

        /// <summary>
        ///     Turns a surgery data frame collected during surgery into usable data for this class
        /// </summary>
        /// <param name="frame">Data collected at a specific point in time during the cutting process</param>
        /// <returns>A CutoutSegment which contains the necessary data from the frame that is needed for generating the cut</returns>
        private static CutoutSegment ConvertSurgeryFrameToCutoutSegment(SurgeryFrameData frame)
        {
            CutoutSegment cutoutSegment = new()
            {
                Timestamp = frame.Timestamp,
                LeftSegmentedVertices = new List<Vector3>(),
                RightSegmentedVertices = new List<Vector3>()
            };

            cutoutSegment.LeftSegmentedVertices.Add(frame.LowerHit.point);
            cutoutSegment.RightSegmentedVertices.Add(frame.UpperHit.point);

            cutoutSegment.LeftHit = frame.LowerHit;
            cutoutSegment.RightHit = frame.UpperHit;

            for (int i = 0; i <= frame.CutPoints.Count / 2; i++)
            {
                if (frame.CutPointInside[i])
                    cutoutSegment.LeftSegmentedVertices.Add(frame.CutPoints[i]);
            }

            for (int i = frame.CutPoints.Count - 1; i >= frame.CutPoints.Count / 2; i--)
            {
                if (frame.CutPointInside[i])
                    cutoutSegment.RightSegmentedVertices.Add(frame.CutPoints[i]);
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
            List<CutoutSegment> cutoutSegments = GenerateWilpertSegmentsFromSurgeryRecording(surgeryRecording);

            GameObject objectToDestroy = surgeryRecording.OperationObject;

            RenderTexture textureToColor =
                new(RENDERTEXTURE_WIDTH, RENDERTEXTURE_HEIGHT, 16, RenderTextureFormat.ARGB32)
                {
                    enableRandomWrite = true // Enable compute shader compatibility
                };
            textureToColor.Create();

            List<Vector2> hull = GetPixelCoordsCircular(cutoutSegments, textureToColor.width, textureToColor.height);


            // determine the two sides of the sliced object. 
            // for that, dispatch a compute shader that determines all uv coordinates and their corresponding vertices
            // "inside" the polygon drawn by the raycasts on the renderTexture.
            DrawCutOutAreaPolygon(hull, textureToColor);

            // list with all affected "edge triangles" with the corresponding vertex indices
            HashSet<Vector2> hullVerticesHashSet = new(new List<Vector2>(), new Vector2EqualityComparer());

            ListMesh originalMesh = new(objectToDestroy.GetComponent<MeshFilter>().mesh);

            Vector3 position = objectToDestroy.transform.position;
            Vector3 rotation = objectToDestroy.transform.rotation.eulerAngles;
            Vector3 scale = objectToDestroy.transform.localScale;

            // Creates and Inserts new vertices into the surface mesh part
            InsertNewMeshInformation
                (
                 textureToColor,
                 objectToDestroy,
                 hull,
                 cutoutSegments,
                 hullVerticesHashSet,
                 originalMesh,
                 out List<Vector3> additionalVertices, out List<(int, int)> edgeTriangleVertexIndicesPairList,
                 out List<List<int>> sortedEdges);

            // generates the triangles and separates the two cut halves
            (GameObject cervixObject, GameObject cancerCellsObject) = GenerateMeshes
                (
                 objectToDestroy,
                 textureToColor,
                 originalMesh,
                 additionalVertices,
                 edgeTriangleVertexIndicesPairList,
                 sortedEdges
                );
            textureToColor.Release();

            // generates and triangulates the cutout surface
            GenerateCutouts(cervixObject, cancerCellsObject, position, cutoutSegments);
            return (cervixObject, cancerCellsObject);
        }

        private static void DrawCutOutAreaPolygon(List<Vector2> hull, RenderTexture textureToColor)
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
        ///     Stores all Pixel Coordinates of the segments into a list which is sorted in a circular way,
        ///     which means that after the last vector of the left segment texture coordinates the right segment texture
        ///     coordinates will be added but in reverse order, so all the coordinates are relatively close to their neighbors
        ///     and represent a circle when connected with their neighbors
        /// </summary>
        /// <returns>A sorted list</returns>
        private static List<Vector2> GetPixelCoordsCircular(List<CutoutSegment> segments, int width, int height)
        {
            List<Vector2> hull = new();

            // leftUV forward, rightUV backward
            foreach (CutoutSegment segment in segments)
            {
                Vector2 pixelCoords = VectorMathHelperMethods.UVToPixel(segment.LeftUV, width, height);
                hull.Add(pixelCoords);
            }

            // rightUV backward
            for (int i = segments.Count - 1; i >= 0; i--)
            {
                CutoutSegment segment = segments[i];
                Vector2 pixelCoords = VectorMathHelperMethods.UVToPixel(segment.RightUV, width, height);
                hull.Add(pixelCoords);
            }

            return hull;
        }

        /// <summary>
        ///     Initialize game objects. They are empty but with a mesh filter and the cutout also has a MeshRenderer
        /// </summary>
        private static (GameObject main, GameObject cutOff) CreateNewGameObjects(
            ListMesh cervixListMesh, ListMesh cancerListMesh, Transform cervixTransform)
        {
            GameObject cancerCellsObject = new("CancerObject_CUT");
            cancerCellsObject.AddComponent<MeshFilter>();
            GameObject cervixObject = new("CervixObject_CUT");
            cervixObject.AddComponent<MeshFilter>();

            cervixObject.GetComponent<MeshFilter>().mesh = cervixListMesh.ToUnityMesh();
            cancerCellsObject.GetComponent<MeshFilter>().mesh = cancerListMesh.ToUnityMesh();

            Vector3 pos = cervixTransform.position;
            Quaternion qua = cervixTransform.rotation;
            Vector3 scale = cervixTransform.localScale;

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
        ///     Generates new vertices/UVs and normals from the ray cast hit and from the intersections between
        ///     existing triangle edges and connections between the new vertices.
        ///     Inserts new vertices and triangles, returns the modified mesh information.
        ///     We have technically three new information blocks:
        ///     1: The vertices and triangles from the points creating the seam of the cut.
        ///     2: The vertices and triangles from the intersection of the cut with existing triangles
        ///     3: The new vertices generated by the 3d nature of the cut, where the vertices are generated by the position of
        ///     the raycast origins of the electrosnare
        /// </summary>
        /// <param name="renderTexture"></param>
        /// <param name="objectToDestroy"></param>
        /// <param name="hull"></param>
        /// <param name="cutoutSegments"></param>
        /// <param name="hullVerticesHashSet"></param>
        /// <param name="originalMesh"></param>
        /// <param name="additionalVertices"></param>
        /// <param name="edgeTriangleVertexIndicesPairList"></param>
        /// <param name="sortedEdges"></param>
        private static void InsertNewMeshInformation
        (
            RenderTexture renderTexture,
            GameObject objectToDestroy,
            List<Vector2> hull,
            List<CutoutSegment> cutoutSegments,
            HashSet<Vector2> hullVerticesHashSet,
            ListMesh originalMesh,
            out List<Vector3> additionalVertices,
            out List<(int, int)> edgeTriangleVertexIndicesPairList,
            out List<List<int>> sortedEdges)
        {
            List<int> tempAdditionalVertices = new();

            // insert the mesh information created by the seam
            // after this, the created vertices are inserted into the original mesh but in the order of creation, starting on the left side
            // and then iterating the right side backwards. Thus, the order is some sort of circle
            InsertHullInformation(cutoutSegments, originalMesh, tempAdditionalVertices, objectToDestroy,
                                  hullVerticesHashSet);

            // insert the mesh information created by the intersections
            InsertIntersectionInformation(renderTexture, hull, originalMesh,
                                          out List<int> additionalVertices2,
                                          out List<(int, int)> updatedEdgeTriangleVertexIndicesPairList,
                                          out List<List<int>> sortedEdgesOutput);

            edgeTriangleVertexIndicesPairList = updatedEdgeTriangleVertexIndicesPairList;

            // fill add vertices
            additionalVertices = new List<Vector3>();
            foreach (int index in additionalVertices2)
            {
                additionalVertices.Add(originalMesh.Vertices[index]);
            }

            sortedEdges = sortedEdgesOutput;
        }


        /// <summary>
        ///     inserts the mesh information created by the seam
        /// </summary>
        /// <param name="cutoutSegments"></param>
        /// <param name="originalMesh"></param>
        /// <param name="additionalVertices"></param>
        /// <param name="objectToDestroy"></param>
        /// <param name="hullVerticesHashSet"></param>
        private static void InsertHullInformation
        (
            List<CutoutSegment> cutoutSegments,
            ListMesh originalMesh,
            List<int> additionalVertices,
            GameObject objectToDestroy,
            HashSet<Vector2> hullVerticesHashSet
        )
        {
            // create temp triangleList for safe deletion
            List<(int, Vector3)> trianglesToInsertTo = new();

            // Create a HashSet to efficiently check for duplicate vertices
            HashSet<Vector3> vertexSet = new(originalMesh.Vertices, new Vector3EqualityComparer());

            // iterate through every Edge point. Currently, this is the result of the Giftwrapping Algorithm, but it could 
            // later be every point forming a line of every drawn pixel in the correct order for more accurate results


            // first left, then backwards right
            foreach (CutoutSegment segment in cutoutSegments)
            {
                InsertSingleSegmentInfo(segment.LeftHit, trianglesToInsertTo,
                                        originalMesh, additionalVertices, objectToDestroy, vertexSet,
                                        hullVerticesHashSet);
            }

            // rightUV backward
            for (int i = cutoutSegments.Count - 1; i >= 0; i--)
            {
                CutoutSegment segment = cutoutSegments[i];
                InsertSingleSegmentInfo(segment.RightHit, trianglesToInsertTo,
                                        originalMesh, additionalVertices, objectToDestroy, vertexSet,
                                        hullVerticesHashSet);
            }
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
        private static void InsertIntersectionInformation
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
            HashSet<Vector3> tvertexSet = new(originalMesh.Vertices, new Vector3EqualityComparer());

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
                    if (VectorMathHelperMethods.CalcIntersectionPoint(uv0, uv1, startUV, endUV, out Vector2 inP0))
                    {
                        (Vector3 newVertexToAdd0, Vector3 newNormalToAdd0) =
                            VectorMathHelperMethods.GenerateVertex(inP0, uv0, uv1, v0,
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

                    if (VectorMathHelperMethods.CalcIntersectionPoint(uv0, uv2, startUV, endUV, out Vector2 inP1))
                    {
                        Vector3 newVertexToAdd1;
                        Vector3 newNormalToAdd1;
                        (newVertexToAdd1, newNormalToAdd1) = VectorMathHelperMethods.GenerateVertex(inP1, uv0, uv2, v0,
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

        /// <summary>
        /// </summary>
        /// <param name="hit"></param>
        /// <param name="trianglesToInsertTo"></param>
        /// <param name="originalMesh"></param>
        /// <param name="additionalVertices"></param>
        /// <param name="objectToDestroy"></param>
        /// <param name="vertexSet"></param>
        /// <param name="hullVerticesHashSet"></param>
        private static void InsertSingleSegmentInfo
        (RaycastHit hit,
         List<(int, Vector3)> trianglesToInsertTo,
         ListMesh originalMesh,
         List<int> additionalVertices,
         GameObject objectToDestroy,
         HashSet<Vector3> vertexSet,
         HashSet<Vector2> hullVerticesHashSet)
        {
            // generate vertex at correct position
            Vector3 vertex = objectToDestroy.transform.InverseTransformPoint(hit.point);

            // copy normal (could potentially not be perfectly accurate but good enough. For maybe better results triangulate with other normals )
            Vector3 normal = hit.normal;

            // get UV coordinate of hullPixel

            Vector2 hullUV = hit.textureCoord;

            // get triangle index
            int triangleIndex = hit.triangleIndex;

            // Check if the vertex is already in the vertices
            if (!vertexSet.Contains(vertex))
            {
                // Add the original triangle index to the list of triangles to delete
                trianglesToInsertTo.Add((triangleIndex, vertex));

                int newIndex = originalMesh.Vertices.Count;

                originalMesh.Vertices.Add(vertex);
                originalMesh.Normals.Add(normal);
                originalMesh.UV.Add(hullUV);

                // list for checking which vertices are new
                additionalVertices.Add(newIndex);

                // Add the vertex to the HashSet
                vertexSet.Add(vertex);
                hullVerticesHashSet.Add(hullUV);
            }
        }


        /// <summary>
        ///     Generates the Seam Meshes of the Cut, so essentially the path of the electroSnare
        /// </summary>
        /// <param name="objectToDestroy"></param>
        /// <param name="textureToColor"></param>
        /// <param name="originalMesh"></param>
        /// <param name="additionalVertices"></param>
        /// <param name="edgeTriangleVertexIndicesPairList"></param>
        /// <param name="sortedEdges"></param>
        /// <returns></returns>
        private static (GameObject cervixObject, GameObject cancerCellsObject) GenerateMeshes
        (
            GameObject objectToDestroy,
            RenderTexture textureToColor,
            ListMesh originalMesh,
            List<Vector3> additionalVertices,
            List<(int, int)> edgeTriangleVertexIndicesPairList,
            List<List<int>> sortedEdges
        )
        {
            ListMesh cancerListMesh = new();
            List<int> vertexIndicesCancerMesh = new();

            ListMesh cervixListMesh = new();
            List<int> vertexIndicesCervixMesh = new();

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
            foreach (Vector2 uv in originalMesh.UV)
            {
                Color pixelColor = texture.GetPixelBilinear(uv.x, uv.y);

                // add to both meshes if in additionalVertices
                if (additionalVertices.Contains(originalMesh.Vertices[i]))
                {
                    cervixListMesh.AddOne(originalMesh.Vertices[i], originalMesh.UV[i], originalMesh.Normals[i]);
                    cancerListMesh.AddOne(originalMesh.Vertices[i], originalMesh.UV[i], originalMesh.Normals[i]);

                    vertexIndicesCancerMesh.Add(i);
                }

                //belongs to cancer
                else if (pixelColor == Color.red)
                {
                    // add corresponding vertex to the list
                    cancerListMesh.AddOne(originalMesh.Vertices[i], originalMesh.UV[i], originalMesh.Normals[i]);

                    vertexIndicesCancerMesh.Add(i);
                }

                //belongs to cervix
                else
                {
                    // add corresponding vertex to the list
                    cervixListMesh.AddOne(originalMesh.Vertices[i], originalMesh.UV[i], originalMesh.Normals[i]);

                    vertexIndicesCervixMesh.Add(i);
                }

                i++;
            }

            for (int j = 0; j < originalMesh.Triangles.Count; j += 3)
            {
                int triangleIndex = j / 3;

                // first check that the triangle is not part of any hitpoints or intersections
                if (edgeTriangleVertexIndicesPairList.Any(pair => pair.Item1 == triangleIndex)) continue;

                int vertexIndex0 = originalMesh.Triangles[j];
                int vertexIndex1 = originalMesh.Triangles[j + 1];
                int vertexIndex2 = originalMesh.Triangles[j + 2];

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

            // Triangulation of new triangles
            CircleTriangleCreationUV
                (
                 edgeTriangleVertexIndicesPairList,
                 originalMesh,
                 cancerListMesh,
                 cervixListMesh,
                 sortedEdges
                );

            return CreateNewGameObjects(cervixListMesh, cancerListMesh, objectToDestroy.transform);
        }


        private static void CircleTriangleCreationUV
        (
            List<(int, int)> edgeTriangleVertexIndicesPairList,
            ListMesh originalMesh,
            ListMesh cancerListMesh,
            ListMesh cervixListMesh,
            List<List<int>> sortedEdges
        )
        {
            // Group the items by triangleIndex
            IEnumerable<IGrouping<int, (int, int)>> groupedPairs =
                edgeTriangleVertexIndicesPairList.GroupBy(pair => pair.Item1);

            // iterate through every triangle index in edgeTriangleVertexIndicesPairList (combination of new and destroyed triangles)
            foreach (IGrouping<int, (int, int)> group in groupedPairs)
            {
                int triangleIndex = group.Key; // This is the common triangleIndex shared by the pairs in this group.

                // get all vertices for this deleted triangle
                // first, the original ones
                List<int> cancerPolygonIndices = new();
                List<int> cancerPolygonEdgeIndices = new();

                List<int> origCancerPolygonIndices = new();

                List<int> cervixPolygonIndices = new();
                List<int> cervixPolygonEdgeIndices = new();

                List<int> origCervixPolygonIndices = new();

                // get original vertices from the triangle index
                int startIndex = triangleIndex * 3; // Each triangle uses 3 consecutive vertices

                int[] indices =
                {
                    originalMesh.Triangles[startIndex], originalMesh.Triangles[startIndex + 1],
                    originalMesh.Triangles[startIndex + 2]
                };

                Vector2[] vertices =
                {
                    originalMesh.UV[indices[0]], originalMesh.UV[indices[1]], originalMesh.UV[indices[2]]
                };


                // check if original three vertices are inside the cancer or cervix mesh

                for (int i = 0; i < 3; i++)
                {
                    if (cancerListMesh.UV.Contains(vertices[i]))
                    {
                        cancerPolygonIndices.Add(indices[i]);
                        origCancerPolygonIndices.Add(indices[i]);
                    }

                    if (cervixListMesh.UV.Contains(vertices[i]))
                    {
                        cervixPolygonIndices.Add(indices[i]);
                        origCervixPolygonIndices.Add(indices[i]);
                    }
                }

                // now get the additional vertices for this triangle
                foreach ((int, int) pair in group)
                {
                    // first, take original vertexIndex and take original vertex
                    int vertexIndex = pair.Item2; // This is the vertexIndex from the pair.

                    Vector2 uv = originalMesh.UV[vertexIndex];

                    // now, search for the "new" vertexIndex in the two seperated meshes
                    if (cancerListMesh.UV.Contains(uv))
                    {
                        cancerPolygonIndices.Add(vertexIndex);
                        cancerPolygonEdgeIndices.Add(vertexIndex);
                    }

                    if (cervixListMesh.UV.Contains(uv))
                    {
                        cervixPolygonIndices.Add(vertexIndex);
                        cervixPolygonEdgeIndices.Add(vertexIndex);
                    }
                }


                if (cancerPolygonIndices.Count >= 3) // && origCancerPolygonIndices.Count < 3)
                {
                    List<int> completePolygon =
                        SortPolygonIndices(origCancerPolygonIndices, cancerPolygonEdgeIndices, sortedEdges,
                                           originalMesh.UV);


                    List<int> cervixTrianglesToAdd = CreateSingleDelaunayTriangleUV(true,
                                                                                    completePolygon,
                                                                                    cancerPolygonEdgeIndices,
                                                                                    originalMesh.UV,
                                                                                    cancerListMesh.UV);

                    cancerListMesh.Triangles.AddRange(cervixTrianglesToAdd);
                }


                if (cervixPolygonIndices.Count >= 3) //&& origCervixPolygonIndices.Count < 3)
                {
                    List<int> completePolygon =
                        SortPolygonIndices(origCervixPolygonIndices, cervixPolygonEdgeIndices, sortedEdges,
                                           originalMesh.UV);

                    List<int> cervixTrianglesToAdd = CreateSingleDelaunayTriangleUV(false,
                                                                                    completePolygon,
                                                                                    cervixPolygonEdgeIndices,
                                                                                    originalMesh.UV,
                                                                                    cervixListMesh.UV);
                    cervixListMesh.Triangles.AddRange(cervixTrianglesToAdd);
                }
            }
        }


        private static List<int> CreateSingleDelaunayTriangleUV
        (
            bool isCancer,
            List<int> polygonIndices,
            List<int> polygonEdgeIndices,
            List<Vector2> uvs,
            List<Vector2> seperatedMeshUvs)
        {
            if (!isCancer)
            {
                polygonIndices.Reverse();
                polygonEdgeIndices.Reverse();
            }

            // create the polygon and the edge
            List<Vector2> polygonUVs = polygonIndices.Select(index => uvs[index]).ToList();

            List<Vector2> polygonEdgeUVs = polygonEdgeIndices.Select(index => uvs[index]).ToList();


            // Delaunay
            List<Triangle2D> tmOutputTriangles = new();
            DelaunayTriangulation tmTriangulation = new();

            bool intersecting = IsIntersecting(polygonUVs);

            if (!VectorMathHelperMethods.IsConvex(polygonUVs) && !intersecting)
            {
                List<Vector2> h = VectorMathHelperMethods.GiftwrappingAlgorithm(polygonUVs);

                ExpandHull(h, polygonEdgeUVs);
            }

            tmTriangulation.Triangulate(polygonUVs);
            tmTriangulation.GetTrianglesDiscardingHoles(tmOutputTriangles);

            ListMesh listMeshDelaunay = new(CreateMeshFromTriangles(tmOutputTriangles));

            // reduce duplicates and get unique lists
            ListMesh listMeshConverted = ConvertDelaunayResult(listMeshDelaunay);

            // remap indices to input. Now, projectedIndices has the indices mapped to the unique UV input.
            List<int> uniqueIndices = MapDelaunayIndicesV2(listMeshConverted, polygonUVs);

            // last step: map unique UV input to original indices, access the corresponding vertices
            List<int> trianglesToAdd = new();

            // iterate over indices
            foreach (int uniqueIndex in uniqueIndices)
            {
                if (uniqueIndex != -1)
                {
                    Vector2 uv = polygonUVs[uniqueIndex];

                    trianglesToAdd.Add(seperatedMeshUvs.IndexOf(uv));
                }
            }

            return trianglesToAdd;
        }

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

        private static List<int> MapDelaunayIndicesV2(ListMesh listMesh, List<Vector2> projectedVertices)
        {
            List<int> projectedIndices = new();

            // Create a dictionary to map 2D representations of vertices to their corresponding indices in projectedVertices
            Dictionary<Vector2, int> vertexIndexMapping = new();

            for (int i = 0; i < projectedVertices.Count; i++)
            {
                // Use the 2D representation (ignoring the Z coordinate) as the key
                vertexIndexMapping[projectedVertices[i]] = i;
            }

            foreach (int index in listMesh.Triangles)
            {
                // Use the 2D representation of the converted vertex to find the corresponding index in projectedVertices
                Vector2 v = new(listMesh.Vertices[index].x, listMesh.Vertices[index].y);

                if (vertexIndexMapping.TryGetValue(v, out int projectedIndex))
                    projectedIndices.Add(projectedIndex);
                else
                {
                    // Handle the case where the mapping is not found (e.g., vertex is missing in projectedVertices)
                    projectedIndices.Add(-1);
                }
            }

            return projectedIndices;
        }

        private static List<int> MapCutoutDelaunayIndices(ListMesh listMesh,
                                                          List<Vector2> projectedVertices)
        {
            List<int> projectedIndices = new();

            // Create a dictionary to map 2D representations of vertices to their corresponding indices in projectedVertices
            Dictionary<Vector2, int> vertexIndexMapping = new();

            for (int i = 0; i < projectedVertices.Count; i++)
            {
                // Use the 2D representation (ignoring the Z coordinate) as the key
                vertexIndexMapping[projectedVertices[i]] = i;
            }

            foreach (int index in listMesh.Triangles)
            {
                // Use the 2D representation of the converted vertex to find the corresponding index in projectedVertices
                Vector2 v = new(listMesh.Vertices[index].x, listMesh.Vertices[index].y);

                if (vertexIndexMapping.TryGetValue(v, out int projectedIndex))
                    projectedIndices.Add(projectedIndex);
                else
                {
                    // Handle the case where the mapping is not found (e.g., vertex is missing in projectedVertices)
                    projectedIndices.Add(-1);
                }
            }

            return projectedIndices;
        }

        /// <summary>
        /// </summary>
        /// <param name="triangles"></param>
        /// <returns></returns>
        private static Mesh CreateMeshFromTriangles(List<Triangle2D> triangles)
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
        ///     Generates the cut-out part of the Object and the remaining part with the newly cut hole inside it.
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
            List<int> triangles = new();


            // to generate the cutout, take the first and last element and iterate all CutAccuracy
            // number of segments.
            // build triangle segment with segment+1

            // create normals and uvs
            int currentSegment = 0;


            float uSegmentationStep = 1.0f / cutoutSegmentsInput.Count;


            List<UVCutoutSegment> uvSegments = new();


            foreach (CutoutSegment segment in cutoutSegmentsInput)
            {
                UVCutoutSegment uvS = new()
                {
                    LeftSegmentedVertices = new List<Vector2>(),
                    RightSegmentedVertices = new List<Vector2>()
                };

                // add vertices
                float vertexStepSize =
                    1.0f / (segment.LeftSegmentedVertices.Count + segment.RightSegmentedVertices.Count);

                // uvs are calculated the following way: UV coordinates range from 0.0 to 1.1.
                // every segment is a vertical "strip" along the uv space. 
                // divide the x coordinate by the number of hullSegments. every uv of the same segment has the 
                // same x coordiante. 
                // divide the y coordinate by the number of vertices in the segment. 
                // Calculate UVs

                int currentLeftVertex = 0;
                foreach (Vector3 vertex in segment.LeftSegmentedVertices)
                {
                    vertices.Add(vertex);

                    // normal is normalized vector from vertex to middle point
                    Vector3 normal = (vertex - middlePoint).normalized;
                    normals.Add(normal);

                    // u = stepsize * currentSegment
                    float u = uSegmentationStep * currentSegment;

                    // v = vertexStepSize * currentVertex
                    float v = vertexStepSize * currentLeftVertex;

                    Vector2 newUV = new(u, v);

                    uvs.Add(newUV);

                    uvS.LeftSegmentedVertices.Add(newUV);

                    currentLeftVertex++;
                }

                // start from highest to lowest
                int currentRightVertex = currentLeftVertex + segment.RightSegmentedVertices.Count;
                foreach (Vector3 vertex in segment.RightSegmentedVertices)
                {
                    vertices.Add(vertex);

                    // normal is normalized vector from vertex to middle point
                    Vector3 normal = (vertex - middlePoint).normalized;
                    normals.Add(normal);

                    // uvs are calculated the following way: UV coordinates range from 0.0 to 1.1.
                    // every segment is a vertical "strip" along the uv space. 
                    // divide the x coordinate by the number of hullSegments. every uv of the same segment has the 
                    // same x coordinate. 
                    // divide the y coordinate by the number of vertices in the segment. 
                    // Calculate UVs

                    // u = stepsize * currentSegment
                    float u = uSegmentationStep * currentSegment;

                    // v = vertexStepSize * currentVertex
                    float v = vertexStepSize * currentRightVertex;

                    Vector2 newUV = new(u, v);

                    uvs.Add(newUV);

                    uvS.RightSegmentedVertices.Add(newUV);

                    currentRightVertex--;
                }

                currentSegment++;
                uvSegments.Add(uvS);
            }


            for (int i = 0; i < cutoutSegmentsInput.Count - 1; i++)
            {
                CutoutSegment current = cutoutSegmentsInput[i];
                CutoutSegment next = cutoutSegmentsInput[i + 1];

                // find all uvs 
                List<Vector2> leftUVList = new();
                List<Vector2> rightUVList = new();


                foreach (Vector3 vertex in current.LeftSegmentedVertices)
                {
                    Vector2 uv = uvs[vertices.IndexOf(vertex)];
                    leftUVList.Add(uv);
                }

                foreach (Vector3 vertex in next.LeftSegmentedVertices)
                {
                    Vector2 uv = uvs[vertices.IndexOf(vertex)];
                    leftUVList.Add(uv);
                }

                List<int> leftTrianglesToAdd = CreateSingleDelaunayTriangleUVCutout(uvs, leftUVList);

                if (VectorMathHelperMethods.IsMultipleOfThree(leftTrianglesToAdd.Count))
                    triangles.AddRange(leftTrianglesToAdd);


                foreach (Vector3 vertex in current.RightSegmentedVertices)
                {
                    Vector2 uv = uvs[vertices.IndexOf(vertex)];
                    rightUVList.Add(uv);
                }

                foreach (Vector3 vertex in next.RightSegmentedVertices)
                {
                    Vector2 uv = uvs[vertices.IndexOf(vertex)];
                    rightUVList.Add(uv);
                }

                List<int> rightTrianglesToAdd = CreateSingleDelaunayTriangleUVCutout(uvs, rightUVList);

                if (VectorMathHelperMethods.IsMultipleOfThree(rightTrianglesToAdd.Count))
                    triangles.AddRange(rightTrianglesToAdd);
            }

            // create triangles for the first and last segment to "close" the hull

            List<int> firstTrianglesToAdd = CreateSideHullTrianglesV2(uvSegments, uvs);
            triangles.AddRange(firstTrianglesToAdd);


            // create two gameobjects
            GameObject cervixCutout = new("cervixCutout");
            MeshFilter cervixCutoutMeshFilter = cervixCutout.AddComponent<MeshFilter>();
            cervixCutoutMeshFilter.mesh = new Mesh();

            cervixCutoutMeshFilter.mesh.SetVertices(vertices);
            cervixCutoutMeshFilter.mesh.SetNormals(normals);
            cervixCutoutMeshFilter.mesh.uv = uvs.ToArray();
            cervixCutoutMeshFilter.mesh.triangles = triangles.ToArray();

            cervixCutoutMeshFilter.mesh.RecalculateNormals();


            // make triangles cw of cervixCutout
            List<int> cervixTriangles = VectorMathHelperMethods.ConvertToCwOrder(triangles);

            GameObject cancerCutout = new("cancerCutout");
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


        private static List<int> CreateSideHullTrianglesV2(List<UVCutoutSegment> uvSegments, List<Vector2> uvs)
        {
            List<int> firstTrianglesToAdd = new();
            List<Vector2> leftToTriangulate = new();

            // for the "front" of the cutout
            foreach (UVCutoutSegment segment in uvSegments)
            {
                // Check if there are at least 3 UV points forming a triangle with an area larger than 0
                if (!VectorMathHelperMethods.CouldFormTriangle(leftToTriangulate))
                {
                    // add to vertices to Triangulate
                    foreach (Vector2 vertex in segment.LeftSegmentedVertices)
                    {
                        leftToTriangulate.Add(vertex);
                    }

                    foreach (Vector2 vertex in segment.RightSegmentedVertices)
                    {
                        leftToTriangulate.Add(vertex);
                    }
                }
                else
                    break;
            }

            // triangulate over uvs
            List<int> leftTrianglesToAdd = CreateSingleDelaunayTriangleUVCutoutV2(leftToTriangulate, uvs);

            firstTrianglesToAdd.AddRange(leftTrianglesToAdd);
            leftTrianglesToAdd.Reverse();
            firstTrianglesToAdd.AddRange(leftTrianglesToAdd);

            // for the "back" of the hull
            List<Vector2> rightToTriangulate = new();

            for (int i = uvSegments.Count - 1; i >= 0; i--)
            {
                UVCutoutSegment segment = uvSegments[i];

                // Check if there are at least 3 UV points forming a triangle with an area larger than 0
                if (!VectorMathHelperMethods.CouldFormTriangle(rightToTriangulate))
                {
                    // add to vertices to Triangulate
                    rightToTriangulate.AddRange(segment.LeftSegmentedVertices);

                    rightToTriangulate.AddRange(segment.RightSegmentedVertices);
                }
                else
                    break;
            }

            // triangulate over uvs
            List<int> rightTrianglesToAdd = CreateSingleDelaunayTriangleUVCutoutV2(rightToTriangulate, uvs);

            firstTrianglesToAdd.AddRange(rightTrianglesToAdd);
            rightTrianglesToAdd.Reverse();
            firstTrianglesToAdd.AddRange(rightTrianglesToAdd);

            return firstTrianglesToAdd;
        }


        /// <summary>
        ///     Sort Polygon list
        /// </summary>
        /// <param name="polygonIndices"></param>
        /// <param name="polygonEdges"></param>
        /// <param name="sortedEdges"></param>
        /// <param name="uvs"></param>
        private static List<int> SortPolygonIndices(List<int> polygonIndices, List<int> polygonEdges,
                                                    List<List<int>> sortedEdges, List<Vector2> uvs)
        {
            // Check if there is at least one value in sortedEdges[0] and another in sortedEdges[^1]
            bool needsSpecialSorting = polygonEdges.Any(index => sortedEdges[0].Contains(index)) &&
                                       polygonEdges.Any(index => sortedEdges[^1].Contains(index));

            if (!needsSpecialSorting)
                polygonEdges.Sort();
            else
            {
                List<int> sE = new(sortedEdges[^1]);
                sE.RemoveAt(sE.Count - 1);
                sE.AddRange(sortedEdges[0]);

                // Filter out indices not present in PolygonIndices
                sE = sE.Where(polygonEdges.Contains).ToList();

                // Sort PolygonIndices in the order they appear in the combinedStartEnd list
                polygonEdges.Sort((a, b) =>
                {
                    int indexA = sE.IndexOf(a);
                    int indexB = sE.IndexOf(b);
                    return indexA.CompareTo(indexB);
                });
            }

            // Sort Original dependent on edge
            if (polygonIndices.Count > 1)
            {
                Vector2 firstVector = uvs[polygonEdges[0]];
                Vector2 lastVector = uvs[polygonEdges[^1]];

                // direction vector
                Vector2 directionVector = lastVector - firstVector;
                directionVector.Normalize();

                // sort uvs of PolygonOriginalIndices along direction vector
                polygonIndices.Sort((index1, index2) =>
                {
                    Vector2 uv1 = uvs[index1];
                    Vector2 uv2 = uvs[index2];

                    // Compare projections onto the direction vector
                    float dotProduct1 = Vector2.Dot(uv1 - firstVector, directionVector);
                    float dotProduct2 = Vector2.Dot(uv2 - firstVector, directionVector);

                    return dotProduct1.CompareTo(dotProduct2);
                });

                // reverse ordering
                polygonIndices.Reverse();

                List<int> completePolygon = new(polygonIndices);
                completePolygon.AddRange(polygonEdges);

                return completePolygon;
            }
            else
            {
                List<int> completePolygon = new(polygonIndices);
                completePolygon.AddRange(polygonEdges);

                return completePolygon;
            }
        }


        private static List<int> CreateSingleDelaunayTriangleUVCutoutV2(List<Vector2> polygonUVs, List<Vector2> allUVs)
        {
            // sort
            List<Vector2> sortedUVs = VectorMathHelperMethods.SortCcw(polygonUVs);

            List<Triangle2D> tmOutputTriangles = new();
            DelaunayTriangulation tmTriangulation = new();

            tmTriangulation.Triangulate(sortedUVs);
            tmTriangulation.GetTrianglesDiscardingHoles(tmOutputTriangles);

            ListMesh delaunayListMesh = new(CreateMeshFromTriangles(tmOutputTriangles));

            // reduce duplicates and get unique lists
            ListMesh convertedListMesh = ConvertDelaunayResult(delaunayListMesh);

            // remap indices to input. Now, projectedIndices has the indices mapped to the unique UV input.
            List<int> uniqueIndices = MapCutoutDelaunayIndices(convertedListMesh, sortedUVs);

            // last step: map unique UV input to original indices, access the corresponding vertices
            List<int> trianglesToAdd = new();

            // iterate over indices
            foreach (int uniqueIndex in uniqueIndices)
            {
                Vector2 uv = polygonUVs[uniqueIndex];

                int index = allUVs.IndexOf(uv);
                if (index != -1)
                    trianglesToAdd.Add(allUVs.IndexOf(uv));
            }

            return trianglesToAdd;
        }


        private static List<int> CreateSingleDelaunayTriangleUVCutout(List<Vector2> allUVs, List<Vector2> origUVs)
        {
            // filter out duplicates of origUVs, only triangulate with uniques
            List<Vector2> uniqueUVs = new();
            HashSet<Vector2> uvSet = new(uniqueUVs, new Vector2EqualityComparer());

            List<int> trianglesToAdd = new();

            foreach (Vector2 uv in origUVs.Where(uv => !uvSet.Contains(uv)))
            {
                uniqueUVs.Add(uv);
                uvSet.Add(uv);
            }

            // throw error if uniques are less then three
            if (uniqueUVs.Count >= 3)
            {
                // sort vertices
                List<Vector2> sortedUVs = VectorMathHelperMethods.SortCcw(uniqueUVs);

                List<Triangle2D> tmOutputTriangles = new();
                DelaunayTriangulation tmTriangulation = new();

                tmTriangulation.Triangulate(sortedUVs);
                tmTriangulation.GetTrianglesDiscardingHoles(tmOutputTriangles);

                ListMesh delaunayListMesh = new(CreateMeshFromTriangles(tmOutputTriangles));

                // reduce duplicates and get unique lists
                ListMesh convertedListMesh = ConvertDelaunayResult(delaunayListMesh);


                foreach (int index in convertedListMesh.Triangles)
                {
                    Vector3 v = convertedListMesh.Vertices[index];
                    Vector2 v2 = new(v.x, v.y);

                    float tolerance = 0.001f;
                    int closestIndex = VectorMathHelperMethods.FindClosestUVIndex(v2, origUVs, tolerance);

                    trianglesToAdd.Add(closestIndex);
                }


                // not index of instead use approx
                foreach (int index in convertedListMesh.Triangles)
                {
                    Vector3 v3 = convertedListMesh.Vertices[index];
                    Vector2 v = new(v3.x, v3.y);

                    //trianglesToAdd.Add(allUVs.IndexOf(v));
                    float tolerance = 0.001f;

                    // Find the closest UV coordinate in allUVs based on proximity
                    int closestIndex = VectorMathHelperMethods.FindClosestUVIndex(v, allUVs, tolerance);

                    trianglesToAdd.Add(closestIndex);
                }
            }
            else
                Debug.LogWarning("Less than 3 unique UV coordinates");

            return trianglesToAdd;
        }


        private static bool IsIntersecting(List<Vector2> polygon)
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

                    if (VectorMathHelperMethods.CalcIntersectionPoint(startA, endA, startB, endB,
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
        /// </summary>
        /// <param name="h"></param>
        /// <param name="outerEdge"></param>
        private static void ExpandHull(List<Vector2> h, List<Vector2> outerEdge)
        {
            // iterate over the outer Edge indices and check if any of those that are not 
            // included in h are on an edge in h
            // if so, insert it

            foreach (Vector2 edgeVector in outerEdge)
            {
                if (h.Contains(edgeVector)) continue;
                // iterate every hull edge
                for (int i = 0; i < h.Count; i++)
                {
                    int startIndex = i;
                    int endIndex = (i + 1) % h.Count;

                    Vector2 currentValue = h[startIndex];
                    Vector2 nextValue = h[endIndex];

                    // check if edgeVector is on the line of current and next
                    if (VectorMathHelperMethods.IsOnLine(currentValue, nextValue, edgeVector))
                    {
                        // if so, insert between them the edgeVector
                        h.Insert(endIndex, edgeVector);
                        break;
                    }
                }
            }
        }


        private class CutoutSegment
        {
            public RaycastHit LeftHit;
            public List<Vector3> LeftSegmentedVertices;

            public RaycastHit RightHit;
            public List<Vector3> RightSegmentedVertices;

            // needed for analyzing
            public float Timestamp;

            // needed for possible sorting of cuttingSegments
            public Vector2 MiddlePoint => (LeftUV + RightUV) * 0.5f;

            public Vector2 LeftUV => LeftHit.textureCoord;
            public Vector2 RightUV => RightHit.textureCoord;
        }

        private class UVCutoutSegment
        {
            public List<Vector2> LeftSegmentedVertices;
            public List<Vector2> RightSegmentedVertices;
        }

        /// <summary>
        ///     Vector2EqualityComparer class to handle comparisons with tolerance
        /// </summary>
        private class Vector2EqualityComparer : IEqualityComparer<Vector2>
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
        private class Vector3EqualityComparer : IEqualityComparer<Vector3>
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
    }
}
