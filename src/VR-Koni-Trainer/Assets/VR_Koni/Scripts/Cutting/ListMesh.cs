using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VR_Koni.Cutting
{
    public class ListMesh
    {
        public readonly List<Vector3> Normals;
        public readonly List<int> Triangles;
        public readonly List<Vector2> UV;
        public readonly List<Vector3> Vertices;

        public ListMesh(Mesh mesh)
        {
            Vertices = mesh.vertices.ToList();
            Normals = mesh.normals.ToList();
            UV = mesh.uv.ToList();
            Triangles = mesh.triangles.ToList();
        }

        public ListMesh()
        {
            Vertices = new List<Vector3>();
            Normals = new List<Vector3>();
            UV = new List<Vector2>();
            Triangles = new List<int>();
        }

        public void AddOne(Vector3 vertex, Vector2 uv, Vector3 normal)
        {
            Normals.Add(normal);
            UV.Add(uv);
            Vertices.Add(vertex);
        }

        public void AddTriangleIndices(int p0, int p1, int p2)
        {
            Triangles.Add(p0);
            Triangles.Add(p1);
            Triangles.Add(p2);
        }

        public Mesh ToUnityMesh()
        {
            Mesh mesh = new()
            {
                vertices = Vertices.ToArray(),
                triangles = Triangles.ToArray(),
                uv = UV.ToArray(),
                normals = Normals.ToArray()
            };
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            return mesh;
        }

        public ListMesh Clone()
        {
            ListMesh clone = new();
            clone.Normals.AddRange(Normals);
            clone.UV.AddRange(UV);
            clone.Vertices.AddRange(Vertices);
            clone.Triangles.AddRange(Triangles);
            return clone;
        }


        public void DebugDrawEverything(Vector3 worldSpacePosition = new(), int scaleFactor = 1,
                                        bool drawTriangles = true, bool drawVertices = true, bool drawNormals = true)
        {
            if (drawVertices) DebugDrawVertices(worldSpacePosition, scaleFactor);
            if (drawTriangles) DebugDrawTriangles(worldSpacePosition, scaleFactor);
            if (drawNormals) DebugDrawNormals(worldSpacePosition, scaleFactor);
        }

        public void DebugDrawVertices(Vector3 worldSpacePosition = new(), int scaleFactor = 1)
        {
            int duration = 1000;

            foreach (Vector3 vertex in Vertices)
            {
                Vector3 position = worldSpacePosition + vertex * scaleFactor; //To make visualization bigger
                Debug.DrawLine(position, position + Vector3.up * 0.001f, Color.red, duration);
                Debug.DrawLine(position, position + Vector3.down * 0.001f, Color.red, duration);
                Debug.DrawLine(position, position + Vector3.back * 0.001f, Color.red, duration);
                Debug.DrawLine(position, position + Vector3.forward * 0.001f, Color.red, duration);
                Debug.DrawLine(position, position + Vector3.left * 0.001f, Color.red, duration);
                Debug.DrawLine(position, position + Vector3.right * 0.001f, Color.red, duration);
            }
        }

        public void DebugDrawTriangles(Vector3 worldSpacePosition = new(), int scaleFactor = 1)
        {
            int duration = 1000;

            for (int i = 0; i < Triangles.Count; i += 3)
            {
                Vector3 position1 = Vertices[Triangles[i]] * scaleFactor + worldSpacePosition;
                Vector3 position2 = Vertices[Triangles[i + 1]] * scaleFactor + worldSpacePosition;
                Vector3 position3 = Vertices[Triangles[i + 2]] * scaleFactor + worldSpacePosition;
                Debug.DrawLine(position1, position2, Color.blue, duration);
                Debug.DrawLine(position2, position3, Color.blue, duration);
                Debug.DrawLine(position3, position1, Color.blue, duration);
            }
        }

        public void DebugDrawNormals(Vector3 worldSpacePosition = new(), int scaleFactor = 1)
        {
            int duration = 1000;
            for (int i = 0; i < Normals.Count; i++)
            {
                Vector3 normal = Normals[i];
                Vector3 vertex = Vertices[i];
                Vector3 position = worldSpacePosition + vertex * scaleFactor;
                Debug.DrawLine(position, position + normal * 0.01f, Color.magenta, duration);
            }
        }
    }
}
