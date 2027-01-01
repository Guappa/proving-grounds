using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TestField.Building
{
    // A smooth-shaded mesh being put together from points, or from copies of other meshes.
    sealed class LandMesh
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> pictureSpots = new List<Vector2>();
        readonly List<Vector4> middles = new List<Vector4>();
        readonly List<int> triangles = new List<int>();

        public int Count => points.Count;
        public int TriangleCount => triangles.Count / 3;

        public int Add(Vector3 point, Vector3 normal)
        {
            points.Add(point);
            normals.Add(normal);
            return points.Count - 1;
        }

        // `middle` is what the shader needs to shrink the thing this point belongs to.
        public void Add(Vector3 point, Vector3 normal, Vector2 pictureSpot, Vector4 middle)
        {
            Add(point, normal);
            pictureSpots.Add(pictureSpot);
            middles.Add(middle);
        }

        public void Triangle(int first, int second, int third) => triangles.AddRange(new[] { first, second, third });

        public void Copy(Mesh source, Matrix4x4 placement, Vector3 middle, float height = 1f)
        {
            var start = points.Count;
            var turned = placement.inverse.transpose;
            points.AddRange(source.vertices.Select(placement.MultiplyPoint3x4));
            normals.AddRange(source.normals.Select(normal => turned.MultiplyVector(normal).normalized));
            pictureSpots.AddRange(source.uv);
            middles.AddRange(Enumerable.Repeat(new Vector4(middle.x, middle.y, middle.z, height), source.vertexCount));
            triangles.AddRange(source.triangles.Select(index => start + index));
        }

        // The shape alone, for one solid out of many pieces.
        public void AddShape(LandMesh other)
        {
            var start = points.Count;
            points.AddRange(other.points);
            normals.AddRange(other.normals);
            triangles.AddRange(other.triangles.Select(index => start + index));
        }

        public Mesh Save(string name)
        {
            Directory.CreateDirectory(LandBuilder.Folder + "/Meshes");
            var path = $"{LandBuilder.Folder}/Meshes/{name}.asset";
            var mesh = new Mesh { name = name, indexFormat = points.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            if (pictureSpots.Count == points.Count)
            {
                mesh.SetUVs(0, pictureSpots);
                mesh.SetUVs(2, middles);
            }
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            MeshUtility.Optimize(mesh);
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            // A saved mesh without Read/Write (MeshCopies.cs) can't be written to, only replaced whole.
            EditorUtility.CopySerialized(mesh, saved);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(saved);
            AssetDatabase.SaveAssetIfDirty(saved);
            // Until it is loaded anew, the editor draws the shape it had before the copy.
            Resources.UnloadAsset(saved);
            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }
    }
}
