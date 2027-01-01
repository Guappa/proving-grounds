using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TestField.Building
{
    // Lists faces that lie in one plane, look the same way and cover each other where a player can see them, inside one mesh as well as between pieces.
    // The kit's FlickerScan compares pictures from standing spots; this one compares the faces themselves, so neither distance, colour nor size hides a strip.
    public static class FightingFaceCheck
    {
        public const string ResultPath = "Temp/fighting-faces.txt";
        // Below the first gap two faces fight at any distance; below the second Quest's coarser depth mixes them from about 25 m.
        const float FightGap = 0.0003f, FarGap = 0.002f;
        const float SameWay = 0.9998f, SmallestPatch = 0.000001f, SmallestFind = 0.00003f, SliceSeconds = 0.08f;
        // Lies under the joints of the floors, where nobody sees it.
        const string Underlay = "Underlay";
        const int TransparentQueue = 2500, FinestCell = -6;

        struct Face
        {
            public Vector3 A, B, C, Normal;
            public int Piece;
            public bool BothSides;
            public Vector2 Paint;
            public int Material;
        }

        sealed class Find
        {
            public float Area, Gap, Largest;
            public Vector3 Spot, Normal;
            public Vector2 PaintOne, PaintTwo;
            public bool SamePaint = true;
        }

        [MenuItem("Tools/Test Field/Check Fighting Faces")]
        static void Run() => Start(Drawn(), true);

        // An oak's own looks lie in each other and are never drawn together.
        public static MeshRenderer[] Drawn() => SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MeshRenderer>()).Where(IsSolid).Where(piece => !LandBuilder.IsNearOak(piece)).ToArray();

        // Works in slices, so the editor stays usable; the answer is in `ResultPath` once its last line says END.
        public static void Start(MeshRenderer[] pieces, bool log)
        {
            File.WriteAllText(ResultPath, "RUNNING\n");
            var work = Look(pieces).GetEnumerator();
            EditorApplication.CallbackFunction slice = null;
            slice = () =>
            {
                var until = EditorApplication.timeSinceStartup + SliceSeconds;
                var more = true;
                try
                {
                    while (more && EditorApplication.timeSinceStartup < until) more = work.MoveNext();
                }
                catch (Exception fault)
                {
                    more = false;
                    File.WriteAllText(ResultPath, $"FAILED: {fault}\nEND");
                }
                if (more) return;
                work.Dispose();
                EditorApplication.update -= slice;
                if (log) Debug.Log(File.ReadAllText(ResultPath));
            };
            EditorApplication.update += slice;
        }

        static bool IsSolid(MeshRenderer piece)
        {
            if (!piece.enabled || FarLevels.Holds(piece) || piece.GetComponent<TMP_Text>() != null || !piece.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) return false;
            return piece.sharedMaterials.All(material => material != null && material.renderQueue <= TransparentQueue);
        }

        static IEnumerable<int> Look(MeshRenderer[] pieces)
        {
            var faces = new List<Face>();
            for (var piece = 0; piece < pieces.Length; piece++)
            {
                if (pieces[piece].name != Underlay) AddFaces(faces, pieces[piece], piece);
                yield return 0;
            }

            var grid = new Dictionary<(int level, int x, int y, int z), List<int>>();
            var levels = new HashSet<int>();
            for (var face = 0; face < faces.Count; face++)
            {
                var level = LevelOf(faces[face]);
                levels.Add(level);
                foreach (var cell in Cells(faces[face], level))
                {
                    if (!grid.TryGetValue(cell, out var there)) grid[cell] = there = new List<int>();
                    there.Add(face);
                }
                if (face % 64 == 0) yield return 0;
            }

            var finds = new Dictionary<(int, int, bool), Find>();
            using (var stage = new Stage())
            {
                foreach (var piece in pieces)
                {
                    stage.Add(piece);
                    yield return 0;
                }
                var met = new HashSet<int>();
                for (var face = 0; face < faces.Count; face++)
                {
                    var own = LevelOf(faces[face]);
                    met.Clear();
                    foreach (var level in levels.Where(level => level >= own))
                        foreach (var cell in Cells(faces[face], level))
                            if (grid.TryGetValue(cell, out var there))
                                foreach (var other in there)
                                    if ((level > own || other > face) && met.Add(other)) Compare(faces[face], faces[other], stage, finds);
                    if (face % 16 == 0) yield return 0;
                }
            }
            File.WriteAllText(ResultPath, Report(finds, pieces, faces.Count));
        }

        static void AddFaces(List<Face> faces, MeshRenderer piece, int index)
        {
            var mesh = piece.GetComponent<MeshFilter>().sharedMesh;
            var points = Array.ConvertAll(mesh.vertices, piece.transform.TransformPoint);
            var paints = mesh.uv;
            for (var part = 0; part < mesh.subMeshCount; part++)
            {
                var material = piece.sharedMaterials[Mathf.Min(part, piece.sharedMaterials.Length - 1)];
                var bothSides = material.HasProperty("_Cull") && material.GetFloat("_Cull") == 0f;
                var corners = mesh.GetTriangles(part);
                for (var corner = 0; corner < corners.Length; corner += 3)
                {
                    int a = corners[corner], b = corners[corner + 1], c = corners[corner + 2];
                    var cross = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
                    if (cross.magnitude / 2f < SmallestPatch) continue;
                    var paint = paints.Length == 0 ? Vector2.zero : (paints[a] + paints[b] + paints[c]) / 3f;
                    faces.Add(new Face { A = points[a], B = points[b], C = points[c], Normal = cross / cross.magnitude, Piece = index, BothSides = bothSides, Paint = paint, Material = material.GetInstanceID() });
                }
            }
        }

        static Bounds BoundsOf(Face face)
        {
            var bounds = new Bounds(face.A, Vector3.zero);
            bounds.Encapsulate(face.B);
            bounds.Encapsulate(face.C);
            bounds.Expand(2f * FarGap);
            return bounds;
        }

        // The smallest cell, by halves and doubles of a metre, that is as wide as the face.
        static int LevelOf(Face face)
        {
            var size = BoundsOf(face).size;
            return Mathf.Max(FinestCell, Mathf.CeilToInt(Mathf.Log(Mathf.Max(size.x, size.y, size.z), 2f)));
        }

        static IEnumerable<(int, int, int, int)> Cells(Face face, int level)
        {
            var bounds = BoundsOf(face);
            var width = Mathf.Pow(2f, level);
            Vector3Int low = Vector3Int.FloorToInt(bounds.min / width), high = Vector3Int.FloorToInt(bounds.max / width);
            for (var x = low.x; x <= high.x; x++)
                for (var y = low.y; y <= high.y; y++)
                    for (var z = low.z; z <= high.z; z++) yield return (level, x, y, z);
        }

        static void Compare(Face one, Face two, Stage stage, Dictionary<(int, int, bool), Find> finds)
        {
            var alike = Vector3.Dot(one.Normal, two.Normal);
            if ((one.BothSides || two.BothSides ? Mathf.Abs(alike) : alike) < SameWay) return;
            if (Mathf.Abs(Vector3.Dot(two.A - one.A, one.Normal)) > 0.1f) return;
            var shared = Shared(one, two);
            if (shared.Count < 3) return;
            var area = AreaOf(shared, one.Normal);
            if (area < SmallestPatch) return;
            var gap = shared.Max(point => Mathf.Abs(Vector3.Dot(point - two.A, two.Normal)));
            if (gap > FarGap || !stage.IsSeen(shared, one.Normal, one.BothSides || two.BothSides)) return;
            var key = (Mathf.Min(one.Piece, two.Piece), Mathf.Max(one.Piece, two.Piece), gap < FightGap);
            if (!finds.TryGetValue(key, out var find)) finds[key] = find = new Find { Gap = gap };
            if (area > find.Largest) (find.Largest, find.Spot, find.Normal, find.PaintOne, find.PaintTwo) = (area, Middle(shared), one.Normal, one.Paint, two.Paint);
            find.Area += area;
            find.Gap = Mathf.Min(find.Gap, gap);
            find.SamePaint &= one.Material == two.Material && (one.Paint - two.Paint).magnitude < 0.001f;
        }

        static Vector3 Middle(List<Vector3> outline) => outline.Aggregate(Vector3.zero, (sum, point) => sum + point) / outline.Count;

        // The part of the first face that lies over the second, looking along the first one's normal.
        static List<Vector3> Shared(Face one, Face two)
        {
            var outline = new List<Vector3> { one.A, one.B, one.C };
            var corners = Vector3.Dot(one.Normal, two.Normal) < 0f ? new[] { two.A, two.C, two.B } : new[] { two.A, two.B, two.C };
            for (var side = 0; side < 3 && outline.Count > 0; side++)
            {
                Vector3 from = corners[side], inward = Vector3.Cross(one.Normal, corners[(side + 1) % 3] - from).normalized;
                var kept = new List<Vector3>();
                for (var index = 0; index < outline.Count; index++)
                {
                    Vector3 here = outline[index], next = outline[(index + 1) % outline.Count];
                    float depth = Vector3.Dot(here - from, inward), nextDepth = Vector3.Dot(next - from, inward);
                    if (depth >= 0f) kept.Add(here);
                    if (depth >= 0f != nextDepth >= 0f) kept.Add(Vector3.Lerp(here, next, depth / (depth - nextDepth)));
                }
                outline = kept;
            }
            return outline;
        }

        static float AreaOf(List<Vector3> outline, Vector3 normal)
        {
            var sum = Vector3.zero;
            for (var index = 1; index < outline.Count - 1; index++) sum += Vector3.Cross(outline[index] - outline[0], outline[index + 1] - outline[0]);
            return Mathf.Abs(Vector3.Dot(sum, normal)) / 2f;
        }

        static string Report(Dictionary<(int one, int two, bool fights), Find> finds, MeshRenderer[] pieces, int faces)
        {
            var counted = finds.Where(find => find.Value.Area >= SmallestFind).OrderByDescending(find => find.Value.Area).ToArray();
            string Lines(bool fights) => string.Concat(counted.Where(find => find.Key.fights == fights).Select(find =>
            {
                string one = ShadowCheck.PathOf(pieces[find.Key.one].transform), two = find.Key.one == find.Key.two ? "itself" : ShadowCheck.PathOf(pieces[find.Key.two].transform);
                return $"\n  {one} | {two} | {find.Value.Area * 10000f:0.0} cm2, the largest {find.Value.Largest * 10000f:0.0}, gap {find.Value.Gap * 1000f:0.00} mm at {find.Value.Spot:F2} facing {find.Value.Normal:F1}, {(find.Value.SamePaint ? "same paint" : $"paints {find.Value.PaintOne:F3} and {find.Value.PaintTwo:F3}")}";
            }));
            return $"Fighting face check: {counted.Count(find => find.Key.fights)} pairs share a plane, {counted.Count(find => !find.Key.fights)} more lie within {FarGap * 1000f:0} mm, in {pieces.Length} pieces and {faces} faces." +
                   $"\nIn one plane:{Lines(true)}\nToo close for far away on Quest:{Lines(false)}\nEND";
        }

        // Copies of the pieces in a scene of their own, each with a collider in its exact shape, so rays meet what a player would see.
        sealed class Stage : IDisposable
        {
            const float Lift = 0.003f, EyeRoom = 0.12f, FarthestWall = 100f, TowardCorner = 0.8f, Lean = 0.7f;
            readonly Scene scene = EditorSceneManager.NewPreviewScene();
            readonly Dictionary<Collider, Vector3[]> faces = new Dictionary<Collider, Vector3[]>();

            public void Dispose() => EditorSceneManager.ClosePreviewScene(scene);

            public void Add(MeshRenderer piece)
            {
                var copy = new GameObject(piece.name);
                SceneManager.MoveGameObjectToScene(copy, scene);
                copy.transform.SetPositionAndRotation(piece.transform.position, piece.transform.rotation);
                copy.transform.localScale = piece.transform.lossyScale;
                var solid = copy.AddComponent<MeshCollider>();
                solid.sharedMesh = piece.GetComponent<MeshFilter>().sharedMesh;
                var points = Array.ConvertAll(solid.sharedMesh.vertices, piece.transform.TransformPoint);
                faces[solid] = Array.ConvertAll(solid.sharedMesh.triangles, corner => points[corner]);
            }

            public bool IsSeen(List<Vector3> patch, Vector3 normal, bool bothSides)
            {
                var hitsBacks = Physics.queriesHitBackfaces;
                Physics.queriesHitBackfaces = true;
                try
                {
                    var middle = Middle(patch);
                    var spots = patch.Select(corner => Vector3.Lerp(middle, corner, TowardCorner)).Prepend(middle).ToArray();
                    return spots.Any(spot => IsOpen(spot, normal)) || bothSides && spots.Any(spot => IsOpen(spot, -normal));
                }
                finally
                {
                    Physics.queriesHitBackfaces = hitsBacks;
                }
            }

            // Straight out or leaning to any side, a line that ends on a front some way off, or on nothing, comes from the open.
            bool IsOpen(Vector3 spot, Vector3 normal)
            {
                var across = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                var along = Vector3.Cross(normal, across);
                return new[] { Vector3.zero, across, -across, along, -along }.Any(side => IsClear(spot + normal * Lift, (normal + side * Lean).normalized));
            }

            bool IsClear(Vector3 from, Vector3 way)
            {
                if (!scene.GetPhysicsScene().Raycast(from, way, out var wall, FarthestWall)) return true;
                var corners = faces[wall.collider];
                var corner = wall.triangleIndex * 3;
                return wall.distance > EyeRoom && Vector3.Dot(Vector3.Cross(corners[corner + 1] - corners[corner], corners[corner + 2] - corners[corner]), way) < 0f;
            }
        }
    }
}
