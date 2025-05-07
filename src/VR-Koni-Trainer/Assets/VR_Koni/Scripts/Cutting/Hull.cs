using System;
using System.Collections.Generic;
using UnityEngine;

namespace VR_Koni.Cutting
{
    public class Hull
    {
        //These are the actual hull points
        public List<Vector3> Vertices = new();
        public List<Vector3> Normals = new();
        public List<Vector2> Uvs = new();
        
        //mapping to find hull vertices in the original mesh and vice versa by index
        public Dictionary<int, int> ExternalToLocalIndexMap = new();
        public Dictionary<int, int> LocalToExternalIndexMap = new();

        //indices of the vertices of the original mesh that make up the hole created by this hull after removing intersected triangles and before creation of new triangles. These are the vertices that need to be connected to the hull vertices
        public List<Vector2> EdgeUVs = new();
        
        public List<(int, int)> EdgeTriangleVertexIndicesPairList = new();
        public List<(int xCoord, int yCoord)> PixelCoords = new();
        public List<List<int>> SortedEdges = new();

        public Hull(List<CutoutSegment> segments, int layer, int width, int height, Transform transform)
        {
            for (int i = 0; i < segments.Count; i++)
            {
                if (layer > segments[i].LeftHits.Count - 1) continue;
                RaycastHit hit = segments[i].LeftHits[layer];
                Vertices.Add(transform.InverseTransformPoint(hit.point));
                Uvs.Add(hit.textureCoord);
                Normals.Add(hit.normal);
                PixelCoords.Add(VectorMathHelperMethods.UVToPixel(hit.textureCoord, width, height));
            }

            for (int i = segments.Count - 1; i >= 0; i--)
            {
                if (layer > segments[i].RightHits.Count - 1) continue;
                RaycastHit hit = segments[i].RightHits[layer];
                Vertices.Add(transform.InverseTransformPoint(hit.point));
                Uvs.Add(hit.textureCoord);
                Normals.Add(hit.normal);
                PixelCoords.Add(VectorMathHelperMethods.UVToPixel(hit.textureCoord, width, height));
            }
        }

        public int VertexCount
        {
            get
            {
                if (Vertices.Count != Uvs.Count ||
                    Uvs.Count != Normals.Count)
                    throw new Exception("Not all Lists contain equally many Elements, something went wrong!");
                return Vertices.Count;
            }
        }

        /// <summary>
        /// Removes irrelevant EdgeUVs (all UVs that are not also present in listMesh) from Hull.edgeUVs
        /// </summary>
        /// <param name="listMesh"></param>
        public List<Vector2> GetEdgeUVsForListMesh(ListMesh listMesh)
        {
            List<Vector2> uvList = new List<Vector2>();
            for (int i = 0; i < EdgeUVs.Count; i++)
            {
                if (listMesh.UV.Contains(EdgeUVs[i]))
                {
                    uvList.Add(EdgeUVs[i]);
                }
            }

            return uvList;
        }

        public void DebugDrawVerticesLocalSpace(Vector3 position = new(), int scaleFactor = 1)
        {
            for (int i = 0; i < Vertices.Count; i++)
            {
                Debug.DrawLine(Vertices[i] * scaleFactor + position,
                               Vertices[(i + 1) % Vertices.Count] * scaleFactor + position,
                               Color.green, 120);
            }
        }

        public void DebugDrawSortedEdges(Vector3 position = new(), int scaleFactor = 1)
        {
            for (int index = 0; index < SortedEdges.Count; index++)
            {
                List<int> edge = SortedEdges[index];
                Color color = new(index% 3 / 2,(index+1)%3 / 2,(index+2)%3 / 2);

                for (int i = 0; i < edge.Count - 1; i++)
                {
                    Vector3 position1 = Vertices[ExternalToLocalIndexMap[edge[i]]] * scaleFactor + position;
                    Vector3 position2 = Vertices[ExternalToLocalIndexMap[edge[i + 1]]] * scaleFactor +
                                        position;
                    Debug.DrawLine(position1, position2, color, 1000);
                }
            }
        }
    }
}
