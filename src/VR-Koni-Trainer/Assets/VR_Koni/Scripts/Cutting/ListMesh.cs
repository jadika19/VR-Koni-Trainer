using System.Collections.Generic;
using System.Linq;
using CSGV1;
using UnityEngine;

namespace VR_Koni.Cutting
{
    public class ListMesh
    {
        public List<Vector3> Normals;
        public List<int> Triangles;
        public List<Vector2> UV;
        public List<Vector3> Vertices;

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

        public ListMesh(List<CSGPolygon> polygons) : this()
        {
            HashSet<Vector3> verts = new();
            foreach (CSGPolygon csgPolygon in polygons)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (verts.Add(csgPolygon.vertices[i].pos.ToVector3()))
                    {
                        Triangles.Add(Vertices.Count);
                        Vertices.Add(csgPolygon.vertices[i].pos.ToVector3());
                        Normals.Add(csgPolygon.vertices[i].normal.ToVector3());
                        UV.Add(csgPolygon.vertices[i].uv.ToVector3());
                    }
                    else
                        Triangles.Add(Vertices.IndexOf(csgPolygon.vertices[i].pos.ToVector3()));
                }
            }
        }

        public void AddOne(Vector3 vertex, Vector2 uv, Vector3 normal)
        {
            Normals.Add(normal);
            UV.Add(uv);
            Vertices.Add(vertex);
        }

        public void Scale(Vector3 scale)
        {
            for (int index = 0; index < Vertices.Count; index++)
            {
                Vector3 vector3 = Vertices[index];
                vector3.x *= scale.x;
                vector3.y *= scale.y;
                vector3.z *= scale.z;
                Vertices[index] = vector3;
            }
        }

        public void Move(Vector3 delta)
        {
            for (int index = 0; index < Vertices.Count; index++)
            {
                Vector3 vector3 = Vertices[index];
                vector3.x += delta.x;
                vector3.y += delta.y;
                vector3.z += delta.z;
                Vertices[index] = vector3;
            }
        }

        public void Rotate(Quaternion quaternion)
        {
            for (int index = 0; index < Vertices.Count; index++)
            {
                Vector3 vector3 = Vertices[index];
                vector3 = quaternion * vector3;
                Vertices[index] = vector3;
            }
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
