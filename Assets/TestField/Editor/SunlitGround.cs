using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // The open ground players stand on near the building, cut out of its yard's mesh to be baked finely: there a board's thin post draws a shadow with an edge.
    // The rest of the yard stays coarse, as the same density there would fill three more maps.
    static class SunlitGround
    {
        const string Piece = "NearGround", Folder = "Assets/TestField/Meshes/";
        const float TexelsPerMetre = 40f, Flat = 0.005f;

        // In the yard's own space, on the edges of its paving.
        static readonly (string yard, string from, Rect near)[] Grounds =
        {
            ("Area10Water", "Shell", YardShells.Terrace.Around(YardShells.Join)),
            ("Area09Vehicles", "Signs", new Rect(-4f, 0f, 40f, 36f)),
        };

        [MenuItem("Tools/Test Field/Cut Sunlit Ground")]
        public static void CutAll()
        {
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects()) Cut(root.transform);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        // Nothing is left to cut in a yard that has been cut before.
        public static void Cut(Transform yard)
        {
            foreach (var ground in Grounds.Where(ground => ground.yard == yard.name))
            {
                var whole = yard.Find(ground.from).GetComponent<MeshFilter>();
                var mesh = whole.sharedMesh;
                var points = mesh.vertices;
                var corners = mesh.triangles;
                bool IsNear(int first)
                {
                    var triangle = new[] { points[corners[first]], points[corners[first + 1]], points[corners[first + 2]] };
                    var middle = (triangle[0] + triangle[1] + triangle[2]) / 3f;
                    return triangle.All(point => Mathf.Abs(point.y) < Flat) && ground.near.Contains(new Vector2(middle.x, middle.z));
                }
                var firsts = Enumerable.Range(0, corners.Length / 3).Select(index => index * 3).ToLookup(IsNear);
                if (!firsts[true].Any()) continue;
                Place(yard, whole, Part(mesh, corners, firsts[true]));
                var rest = Part(mesh, corners, firsts[false]);
                Unwrapping.GenerateSecondaryUVSet(rest);
                Overwrite(mesh, rest);
            }
        }

        static void Place(Transform yard, MeshFilter whole, Mesh cut)
        {
            // One flat piece needs no seams: its own plan is its place in the map.
            var plan = cut.vertices.Select(point => new Vector2(point.x, point.z)).ToArray();
            Vector2 low = plan.Aggregate(Vector2.Min), high = plan.Aggregate(Vector2.Max);
            cut.uv2 = plan.Select(spot => (spot - low) / Mathf.Max(high.x - low.x, high.y - low.y)).ToArray();
            var path = $"{Folder}{yard.name}{Piece}.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null) AssetDatabase.CreateAsset(saved = cut, path);
            else Overwrite(saved, cut);
            var laid = yard.Find(Piece);
            if (laid == null)
            {
                laid = new GameObject(Piece, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                laid.SetParent(yard, false);
            }
            laid.GetComponent<MeshFilter>().sharedMesh = saved;
            var (from, to) = (whole.GetComponent<MeshRenderer>(), laid.GetComponent<MeshRenderer>());
            EditorUtility.CopySerialized(from, to);
            to.scaleInLightmap = TexelsPerMetre / LightmapUnwrap.TexelsPerMetre;
            GameObjectUtility.SetStaticEditorFlags(laid.gameObject, GameObjectUtility.GetStaticEditorFlags(whole.gameObject));
        }

        static Mesh Part(Mesh whole, int[] corners, IEnumerable<int> firsts)
        {
            var (points, normals, pictures) = (whole.vertices, whole.normals, whole.uv);
            var kept = firsts.SelectMany(first => new[] { corners[first], corners[first + 1], corners[first + 2] }).ToArray();
            var used = kept.Distinct().ToArray();
            var places = used.Select((corner, index) => (corner, index)).ToDictionary(pair => pair.corner, pair => pair.index);
            return new Mesh
            {
                vertices = used.Select(corner => points[corner]).ToArray(), normals = used.Select(corner => normals[corner]).ToArray(),
                uv = used.Select(corner => pictures[corner]).ToArray(), triangles = kept.Select(corner => places[corner]).ToArray(),
            };
        }

        static void Overwrite(Mesh saved, Mesh made)
        {
            var name = saved.name;
            EditorUtility.CopySerialized(made, saved);
            saved.name = name;
            EditorUtility.SetDirty(saved);
            AssetDatabase.SaveAssetIfDirty(saved);
        }

        static Rect Around(this Rect one, Rect other) =>
            Rect.MinMaxRect(Mathf.Min(one.xMin, other.xMin), Mathf.Min(one.yMin, other.yMin), Mathf.Max(one.xMax, other.xMax), Mathf.Max(one.yMax, other.yMax));
    }
}
