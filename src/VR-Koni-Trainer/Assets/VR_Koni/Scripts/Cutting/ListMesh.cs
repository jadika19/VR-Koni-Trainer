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
    }
}
