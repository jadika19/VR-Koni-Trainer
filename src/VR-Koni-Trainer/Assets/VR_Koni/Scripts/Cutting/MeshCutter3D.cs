using System.Collections.Generic;
using System.Linq;
using CSGV1;
using UnityEngine;
using VR_Koni.OperationRoom;

namespace VR_Koni.Cutting
{
    public static class MeshCutter3D
    {
        /// <summary>
        ///     Generates Meshes for splitting an Object.
        /// </summary>
        /// <param name="surgeryData">
        ///     The SurgeryRecording which contains information of where the tool went and which object was
        ///     cut
        /// </param>
        /// <param name="cervixCSG">
        ///     If you know which object you want to cut beforehand, you can precalculate it and pass it
        ///     directly to save time
        /// </param>
        /// <param name="cutAccuracy">
        ///     The higher this value is, the more frames of surgeryData will be taken into account
        ///     (cutAccuracy is not the same as number of frames. It is related to the distance between frames)
        /// </param>
        /// <returns>Two GameObjects that are created by cutting the main object</returns>
        public static (GameObject remainingObject, GameObject generatedCutout) CutMesh(
            SurgeryRecording surgeryData, CSG cervixCSG = null, int cutAccuracy = 1000)
        {
            List<CutoutSegment> cutoutSegments =
                GenerateSegmentsFromSurgeryRecording(surgeryData, cutAccuracy);

            GameObject objectToDestroy = surgeryData.OperationObject;
            CSG cervix;

            if (cervixCSG == null)
                cervix = ConvertToCSGWithTransform(objectToDestroy);
            else
                cervix = cervixCSG;

            CSG cut = GenerateCleanCutCSG(cutoutSegments);

            CSG cervixCut = cervix.subtract(cut);
            CSG cancerCut = cervix.intersect(cut);

            ListMesh cervixResult = RevertTransform(cervixCut, objectToDestroy.transform);
            ListMesh cancerResult = RevertTransform(cancerCut, objectToDestroy.transform);

            
            GameObject cancerObject = CreateGameObject("Cancer_Cut", cancerResult, objectToDestroy);
            GameObject cervixObject = CreateGameObject("Cervix_CUT", cervixResult, objectToDestroy);

            return (cervixObject, cancerObject);
        }


        /// <summary>
        ///     Generates a CSG Body representing the positions of the CutoutSegments, without overlapping edges or inner vertices
        /// </summary>
        /// <param name="cutoutSegments"></param>
        /// <returns></returns>
        private static CSG GenerateCleanCutCSG(List<CutoutSegment> cutoutSegments)
        {
            List<(int startIndex, int endIndex)> continuousDirectionRanges = new();

            bool lastDirection = CutoutSegment.MovedInNormalDirection(cutoutSegments[0], cutoutSegments[1]);
            int startIndex = 0;
            for (int i = 0; i < cutoutSegments.Count - 1; i++)
            {
                CutoutSegment currentSegment = cutoutSegments[i];
                CutoutSegment nextSegment = cutoutSegments[i + 1];
                bool currentDirection = CutoutSegment.MovedInNormalDirection(currentSegment, nextSegment);

                if (currentDirection != lastDirection)
                {
                    continuousDirectionRanges.Add((startIndex, i));
                    startIndex = i;
                    lastDirection = currentDirection;
                }
            }

            if (continuousDirectionRanges.Count(x => x.endIndex == cutoutSegments.Count) == 0)
                continuousDirectionRanges.Add((startIndex, cutoutSegments.Count - 1));


            CSG cut = ListMeshToCSG(GenerateCutMesh(cutoutSegments, continuousDirectionRanges[0].startIndex,
                                                    continuousDirectionRanges[0].endIndex));
            for (int index = 1; index < continuousDirectionRanges.Count; index++)
            {
                (int startIndex, int endIndex) range = continuousDirectionRanges[index];
                cut.union(ListMeshToCSG(GenerateCutMesh(cutoutSegments, range.startIndex,
                                                        range.endIndex)));
            }

            return cut;
        }

        /// <summary>
        ///     Helper Function to create a GameObject
        /// </summary>
        /// <param name="name">Name of the GameObject</param>
        /// <param name="listMesh">The Mesh of the GameObject</param>
        /// <param name="objectToDestroy">This is the object of which the transform and Material will be copied</param>
        /// <returns></returns>
        private static GameObject CreateGameObject(string name, ListMesh listMesh, GameObject objectToDestroy)
        {
            GameObject gameObject = new(name);
            MeshFilter meshFilter = gameObject.AddComponent<MeshFilter>();
            meshFilter.mesh = listMesh.ToUnityMesh();
            gameObject.AddComponent<MeshRenderer>();
            gameObject.GetComponent<MeshRenderer>().material = objectToDestroy.GetComponent<MeshRenderer>().material;
            gameObject.transform.position = objectToDestroy.transform.position;
            gameObject.transform.rotation = objectToDestroy.transform.rotation;
            gameObject.transform.localScale = objectToDestroy.transform.lossyScale;
            return gameObject;
        }

        /// <summary>
        ///     Converts a CSG to ListMesh, reverting the given transform (useful if we applied this transform before)
        /// </summary>
        /// <param name="csg"></param>
        /// <param name="transform"></param>
        /// <returns></returns>
        private static ListMesh RevertTransform(CSG csg, Transform transform)
        {
            ListMesh cervixResult = new(csg.toPolygons());
            cervixResult.Move(-transform.position);
            cervixResult.Scale(new Vector3(1 / transform.lossyScale.x, 1 / transform.lossyScale.y,
                                           1 / transform.lossyScale.z));
            cervixResult.Rotate(Quaternion.Inverse(transform.rotation));
            return cervixResult;
        }

        /// <summary>
        ///     Generates a ListMesh based on the Vertices of the cutoutSegments between the (inclusive) range.
        ///     If no indices are passed as parameters, the whole List will be used.
        /// </summary>
        /// <param name="cutoutSegments"></param>
        /// <param name="startIndex"></param>
        /// <param name="endIndex"></param>
        /// <returns>A ListMesh which is a closed body of the cutOutSegment Vertices</returns>
        private static ListMesh GenerateCutMesh(List<CutoutSegment> cutoutSegments, int startIndex = -1,
                                                int endIndex = -1)
        {
            ListMesh mesh = new();
            Dictionary<Vector3, int> vertexToIndexMap = new();

            if (startIndex == -1 || endIndex == -1)
            {
                startIndex = 0;
                endIndex = cutoutSegments.Count - 1;
            }

            //First, add all Vertices to the ListMesh
            for (int i = startIndex; i <= endIndex; i++)
            {
                CutoutSegment cutoutSegment = cutoutSegments[i];
                for (int index = 0; index < cutoutSegment.SegmentedVertices.Count; index++)
                {
                    Vector3 segmentedVertex = cutoutSegment.SegmentedVertices[index];
                    if (vertexToIndexMap.TryAdd(segmentedVertex, mesh.Vertices.Count))
                    {
                        mesh.AddOne(segmentedVertex,
                                    new Vector2(-(float)i / cutoutSegments.Count,
                                                -(float)index / cutoutSegment.SegmentedVertices.Count),
                                    (segmentedVertex - cutoutSegment.Center).normalized);
                    }
                }
            }

            //Then, generate triangles between each two segments using a really simple approach, just create triangles between two consecutive segments
            List<Triangle> triangulationResults = new();
            for (int i = startIndex; i < endIndex; i++)
            {
                CutoutSegment currentSegment = cutoutSegments[i];
                CutoutSegment nextSegment = cutoutSegments[i + 1];

                triangulationResults.AddRange(SegmentTriangulator.TriangulateSegments(currentSegment, nextSegment));
            }

            //Generate Triangles for the first and last segment area to close the sides

            triangulationResults.AddRange(SegmentTriangulator.TriangulateSideSegment(cutoutSegments[startIndex],
                                                                                     cutoutSegments[startIndex + 1]));
            triangulationResults.AddRange(SegmentTriangulator.TriangulateSideSegment(cutoutSegments[endIndex],
                                                                                     cutoutSegments[endIndex - 1]));


            List<int> triangles = ConvertTrianglesToTriangleIndices(triangulationResults, vertexToIndexMap);

            mesh.Triangles = triangles;
            return mesh;
        }

        /// <summary>
        /// </summary>
        /// <param name="triangulationResults">Input Triangles</param>
        /// <param name="vertexToIndexMap">Indices mapped to each Triangle Vector</param>
        /// <returns></returns>
        private static List<int> ConvertTrianglesToTriangleIndices(List<Triangle> triangulationResults,
                                                                   Dictionary<Vector3, int> vertexToIndexMap)
        {
            List<int> triangles = new();
            foreach (Triangle triangulationResult in triangulationResults)
            {
                triangles.Add(vertexToIndexMap[triangulationResult.V1]);
                triangles.Add(vertexToIndexMap[triangulationResult.V2]);
                triangles.Add(vertexToIndexMap[triangulationResult.V3]);
            }

            return triangles;
        }

        /// <summary>
        ///     Returns a CSG representing a Mesh
        /// </summary>
        /// <param name="mesh"></param>
        /// <returns>Returns a CSG representing a Mesh</returns>
        private static CSG ListMeshToCSG(ListMesh mesh)
        {
            List<CSGPolygon> polygons = new();
            for (int i = 0; i < mesh.Triangles.Count; i += 3)
            {
                int triangleIndex0 = mesh.Triangles[i];
                int triangleIndex1 = mesh.Triangles[i + 1];
                int triangleIndex2 = mesh.Triangles[i + 2];
                CSGVertex vertex1 = new(mesh.Vertices[triangleIndex0].To3DFloatArray(),
                                        mesh.Normals[triangleIndex0].To3DFloatArray(),
                                        mesh.UV[triangleIndex0].To3DFloatArray());
                CSGVertex vertex2 = new(mesh.Vertices[triangleIndex1].To3DFloatArray(),
                                        mesh.Normals[triangleIndex1].To3DFloatArray(),
                                        mesh.UV[triangleIndex1].To3DFloatArray());
                CSGVertex vertex3 = new(mesh.Vertices[triangleIndex2].To3DFloatArray(),
                                        mesh.Normals[triangleIndex2].To3DFloatArray(),
                                        mesh.UV[triangleIndex2].To3DFloatArray());
                polygons.Add(new CSGPolygon(vertex1, vertex2, vertex3));
            }

            return CSG.fromTriangles(polygons);
        }

        private static List<CutoutSegment> GenerateSegmentsFromSurgeryRecording(
            SurgeryRecording surgeryRecording, int cutAccuracy)
        {
            List<CutoutSegment> cutoutSegments = new();
            List<Vector3> lastCutPointsPositions = surgeryRecording.FrameData[0].CutPoints;

            SurgeryFrameData lastFrame = surgeryRecording.FrameData[0];
            bool lastFrameSkipped = false;
            int firstFrameIndex = -1;
            int lastFrameIndex = -1;

            for (int index = 0; index < surgeryRecording.FrameData.Count; index++)
            {
                SurgeryFrameData frame = surgeryRecording.FrameData[index];
                if (frame == surgeryRecording.FirstInsideFrame)
                    firstFrameIndex = index;
                if (frame == surgeryRecording.LastInsideFrame)
                {
                    lastFrameIndex = index;
                    break;
                }
            }

            //include 3 frames before and after the first and last one that cuts the object
            int fromIndex = Mathf.Clamp(firstFrameIndex - 3, 0, firstFrameIndex);
            int toIndex = Mathf.Clamp(lastFrameIndex + 3, lastFrameIndex, surgeryRecording.FrameData.Count);
            for (int index = fromIndex; index < toIndex; index++)
            {
                SurgeryFrameData frame = surgeryRecording.FrameData[index];
                lastFrame = frame;

                //Check if the movement distance between the frames was sufficiently high, to discard some frames in an attempt to optimize runtime
                float distance =
                    VectorMathHelperMethods.AverageDistanceElementwise(lastCutPointsPositions, frame.CutPoints);
                if (distance < 1f / cutAccuracy && index != fromIndex)
                {
                    lastFrameSkipped = true;
                    continue;
                }

                lastCutPointsPositions = frame.CutPoints;
                lastFrameSkipped = false;

                //========== Convert frameData to CutOutSegment =========//

                cutoutSegments.Add(ConvertSurgeryFrameToCutoutSegment(frame));
            }

            //Remember to always add last Frame to get best possible entry point geometry
            if (lastFrameSkipped)
            {
                CutoutSegment cutoutSegment = ConvertSurgeryFrameToCutoutSegment(lastFrame);
                cutoutSegments.Add(cutoutSegment);
            }

            return cutoutSegments;
        }

        private static CutoutSegment ConvertSurgeryFrameToCutoutSegment(SurgeryFrameData frame)
        {
            CutoutSegment segment = new(frame.CutPoints, frame.LowerEntryPoints, frame.UpperEntryPoints);
            return segment;
        }

        public static CSG ConvertToCSGWithTransform(GameObject gameObject)
        {
            //Apply transform data to Mesh
            ListMesh cervixListMesh = new(gameObject.GetComponent<MeshFilter>().mesh);
            cervixListMesh.Rotate(gameObject.transform.rotation);
            cervixListMesh.Scale(gameObject.transform.lossyScale);
            cervixListMesh.Move(gameObject.transform.position);

            CSG cervix = ListMeshToCSG(cervixListMesh);
            return cervix;
        }
    }

    // Represents a single triangle.
    public struct Triangle
    {
        public Vector3 V1, V2, V3;

        public Triangle(Vector3 v1, Vector3 v2, Vector3 v3)
        {
            V1 = v1;
            V2 = v2;
            V3 = v3;
        }

        public override string ToString()
        {
            return $"Triangle({V1}, {V2}, {V3})";
        }
    }
}
