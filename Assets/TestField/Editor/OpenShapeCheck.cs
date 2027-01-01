using System;
using System.Collections.Generic;
using System.Linq;
using BS;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TestField.Building
{
    // Lists every piece a player can look into from behind, by the middle of each face; a gap thinner than that needs an eye. What stands still is judged with all that moves taken away, what a graph
    // moves with everything still around it, and what a hand can turn over by itself. So a hole counts even while something covers it.
    static class OpenShapeCheck
    {
        const float SmallestTriangle = 0.00001f, SmallestHole = 0.0005f, LookUpDegrees = 40f;
        const int TransparentQueue = 2500;
        static readonly Vector3[] AllWays = Ways().ToArray();
        static readonly Vector3[] WaysFromAbove = AllWays.Where(way => way.y >= -Mathf.Sin(LookUpDegrees * Mathf.Deg2Rad)).ToArray();
        // A cap travels a few millimetres inside its ring, which always hides its foot.
        static readonly string[] AlwaysCovered = { "ButtonCap" };
        // Used as they came: water drops that are drawn moved by their shader, and the frost gun's crystal.
        static readonly string[] NotOurs = { "AltPlayPool", "AltPlayFrost" };

        [MenuItem("Tools/Test Field/Check Open Shapes")]
        static void Log() => Debug.Log(Report());

        public static string Report()
        {
            var pieces = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MeshRenderer>()).Where(IsSolid)
                // One oak of each kind stands for all of them.
                .GroupBy(piece => LandBuilder.IsNearOak(piece) ? piece.GetComponent<MeshFilter>().sharedMesh : (Object)piece).Select(same => same.First()).ToArray();
            var building = pieces.Where(piece => IsBuilding(piece.transform.root.name)).ToArray();
            var things = pieces.Except(building).Where(piece => !NotOurs.Contains(piece.transform.root.name) && !IsGround(piece) && !IsSunk(piece)).ToArray();
            var still = things.Where(StandsStill).ToArray();
            var holes = new List<string>();
            using var room = new Stage();
            room.Add(building, false);
            room.Add(still, true);
            holes.AddRange(Holes(room, still, WaysFromAbove));
            foreach (var unit in things.Except(still).Where(piece => !AlwaysCovered.Any(piece.name.StartsWith)).GroupBy(MovesWith))
            {
                if (IsHeld(unit.Key))
                {
                    using var hand = new Stage();
                    hand.Add(unit, true);
                    holes.AddRange(Holes(hand, unit, AllWays));
                    continue;
                }
                var placed = room.Add(unit, true);
                holes.AddRange(Holes(room, unit, WaysFromAbove));
                room.Remove(placed);
            }
            return $"Open shape check: {holes.Count} of {things.Length} pieces show their inside." + string.Concat(holes.Select(hole => "\n  " + hole));
        }

        // The land's ground is a sheet nobody gets under.
        static bool IsGround(Component piece) => piece.transform.root.name == LandBuilder.RootName && piece.name.StartsWith("Ground");

        // Stones have no underside; that shows nowhere as long as every open edge is under the land.
        static bool IsSunk(MeshRenderer piece)
        {
            if (piece.transform.root.name != LandBuilder.RootName || !piece.name.StartsWith("Stones")) return false;
            var mesh = piece.GetComponent<MeshFilter>().sharedMesh;
            var points = Array.ConvertAll(mesh.vertices, piece.transform.TransformPoint);
            var places = Array.ConvertAll(points, point => Vector3Int.RoundToInt(point * 1000f));
            var corners = mesh.triangles;
            var sides = Enumerable.Range(0, corners.Length).Select(corner => (From: corners[corner], To: corners[corner % 3 == 2 ? corner - 2 : corner + 1])).Where(side => places[side.From] != places[side.To]).ToArray();
            var ways = new HashSet<(Vector3Int, Vector3Int)>(sides.Select(side => (places[side.From], places[side.To])));
            // The ground as drawn: far from the building its faces pass well above or below `LandShape.Height`.
            using var ground = new Stage();
            ground.Add(piece.transform.root.GetComponentsInChildren<MeshRenderer>().Where(IsGround), false);
            return sides.Where(side => !ways.Contains((places[side.To], places[side.From]))).All(side => ground.Covers(points[side.From]) && ground.Covers(points[side.To]));
        }

        static bool IsBuilding(string root) => root == "Hall" || root == "Site" || root == "Gallery" || root == "Bounds" || root.StartsWith("Area");

        static bool IsSolid(MeshRenderer piece)
        {
            if (!piece.enabled || FarLevels.Holds(piece) || piece.GetComponent<TMP_Text>() != null || !piece.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) return false;
            return piece.sharedMaterials.All(material => material != null && material.renderQueue <= TransparentQueue && !ShowsBothSides(material));
        }

        static bool ShowsBothSides(Material material) => material.HasProperty("_Cull") && material.GetFloat("_Cull") == 0f;

        static bool StandsStill(MeshRenderer piece) =>
            piece.GetComponentInParent<Rigidbody>() == null && GameObjectUtility.AreStaticEditorFlagsSet(piece.gameObject, StaticEditorFlags.ContributeGI);

        static Transform MovesWith(MeshRenderer piece)
        {
            var body = piece.GetComponentInParent<Rigidbody>();
            return body != null ? body.transform : piece.transform.parent != null ? piece.transform.parent : piece.transform;
        }

        static bool IsHeld(Transform unit) =>
            unit.GetComponent<Rigidbody>() != null && (unit.GetComponentInChildren<BSGrabHandle>(true) != null || unit.GetComponentInChildren<BSGrababble>(true) != null);

        // Off the pieces' own axes, so no ray runs along an edge that two faces share.
        static Vector3 Askew(Vector3 way) => (way.normalized + new Vector3(0.0137f, 0.0071f, -0.0113f)).normalized;

        static IEnumerable<Vector3> Ways() =>
            from x in new[] { -1, 0, 1 } from y in new[] { -1, 0, 1 } from z in new[] { -1, 0, 1 } where x != 0 || y != 0 || z != 0 select Askew(new Vector3(x, y, z));

        static IEnumerable<string> Holes(Stage stage, IEnumerable<MeshRenderer> asked, Vector3[] ways)
        {
            Physics.SyncTransforms();
            return asked.Select(piece => Hole(piece, stage, ways)).Where(hole => hole != null).ToList();
        }

        static string Hole(MeshRenderer piece, Stage stage, Vector3[] ways)
        {
            var mesh = piece.GetComponent<MeshFilter>().sharedMesh;
            var points = Array.ConvertAll(mesh.vertices, piece.transform.TransformPoint);
            var corners = mesh.triangles;
            float open = 0f, worst = 0f;
            var words = "";
            for (var index = 0; index < corners.Length; index += 3)
            {
                Vector3 first = points[corners[index]], second = points[corners[index + 1]], third = points[corners[index + 2]];
                var cross = Cross(first, second, third);
                var area = cross.magnitude / 2f;
                if (area < SmallestTriangle) continue;
                var middle = (first + second + third) / 3f;
                var seenFrom = ways.FirstOrDefault(way => stage.ShowsBack(middle, cross / (2f * area), way));
                if (seenFrom == Vector3.zero) continue;
                open += area;
                if (area <= worst) continue;
                worst = area;
                words = $"at {middle:F2} seen from {seenFrom:F1}";
            }
            return open < SmallestHole ? null : $"{ShadowCheck.PathOf(piece.transform)}: {open * 10000f:0.0} cm2, {words}";
        }

        static Vector3 Cross(Vector3 first, Vector3 second, Vector3 third) => Vector3.Cross(second - first, third - first);

        // Copies of the pieces in a scene of their own, each with a collider in its exact shape, so rays meet what a player would see.
        sealed class Stage : IDisposable
        {
            const float SkinGap = 0.0005f, LiningDepth = 0.02f, EyeRoom = 0.6f, HeadRadius = 0.08f, FarthestWall = 100f, Glancing = 0.17f;
            const int MostBacksRound = 2;
            readonly Collider[] touched = new Collider[1];
            static readonly Vector3[] Round = { Askew(Vector3.up), Askew(Vector3.down), Askew(Vector3.left), Askew(Vector3.right), Askew(Vector3.forward), Askew(Vector3.back) };
            readonly Scene scene = EditorSceneManager.NewPreviewScene();
            readonly Dictionary<Collider, Vector3[]> faces = new Dictionary<Collider, Vector3[]>();
            // Rooms are sheets that face inward, so only things tell what lies inside what.
            readonly HashSet<Collider> closed = new HashSet<Collider>();
            readonly bool hitsBacks = Physics.queriesHitBackfaces;

            public Stage() => Physics.queriesHitBackfaces = true;

            public void Dispose()
            {
                Physics.queriesHitBackfaces = hitsBacks;
                EditorSceneManager.ClosePreviewScene(scene);
            }

            public List<Collider> Add(IEnumerable<MeshRenderer> pieces, bool things)
            {
                var added = new List<Collider>();
                foreach (var piece in pieces)
                {
                    var copy = new GameObject(piece.name);
                    SceneManager.MoveGameObjectToScene(copy, scene);
                    copy.transform.SetPositionAndRotation(piece.transform.position, piece.transform.rotation);
                    copy.transform.localScale = piece.transform.lossyScale;
                    var solid = copy.AddComponent<MeshCollider>();
                    solid.sharedMesh = piece.GetComponent<MeshFilter>().sharedMesh;
                    faces[solid] = Faces(piece.transform, solid.sharedMesh);
                    if (things) closed.Add(solid);
                    added.Add(solid);
                }
                return added;
            }

            public void Remove(List<Collider> pieces)
            {
                foreach (var piece in pieces)
                {
                    faces.Remove(piece);
                    closed.Remove(piece);
                    Object.DestroyImmediate(piece.gameObject);
                }
            }

            public bool Covers(Vector3 spot) => scene.GetPhysicsScene().Raycast(spot, Vector3.up, FarthestWall);

            // An eye that way has a clear line to the back of this face, and no other face right behind it that would show instead.
            public bool ShowsBack(Vector3 spot, Vector3 facing, Vector3 way)
            {
                if (Vector3.Dot(facing, way) > -Glancing) return false;
                var space = scene.GetPhysicsScene();
                // The back of another face ahead means the eye would be inside a shape or a wall.
                if (space.Raycast(spot + way * SkinGap, way, out var ahead, FarthestWall) && (ahead.distance < EyeRoom || LooksAlong(ahead, way))) return false;
                if (space.Raycast(spot - way * SkinGap, -way, out var lining, LiningDepth) && LooksAlong(lining, way)) return false;
                var eye = spot + way * EyeRoom;
                return space.OverlapSphere(eye, HeadRadius, touched, Physics.AllLayers, QueryTriggerInteraction.Ignore) == 0 && !IsShutIn(space, eye) && !IsInside(spot + way * SkinGap, way);
            }

            // Inside a hull, or a ramp that stands on the floor without a bottom of its own, an eye meets backs nearly all round.
            bool IsShutIn(PhysicsScene space, Vector3 eye) => Round.Count(way => space.Raycast(eye, way, out var wall, FarthestWall) && LooksAlong(wall, way)) > MostBacksRound;

            // Leaving more shapes than it enters on the way out, a spot lies inside one. Counted face by face, as a cast ray gives only
            // one of two faces that touch.
            bool IsInside(Vector3 from, Vector3 way)
            {
                var left = 0;
                foreach (var piece in closed.Where(piece => piece.bounds.IntersectRay(new Ray(from, way))))
                {
                    var corners = faces[piece];
                    for (var corner = 0; corner < corners.Length; corner += 3) left += Crossing(from, way, corners[corner], corners[corner + 1], corners[corner + 2]);
                }
                return left > 0;
            }

            // 1 where the ray leaves through the face, -1 where it enters, 0 where it misses.
            static int Crossing(Vector3 from, Vector3 way, Vector3 first, Vector3 second, Vector3 third)
            {
                Vector3 across = second - first, along = third - first, side = Vector3.Cross(way, along);
                var size = Vector3.Dot(across, side);
                if (size == 0f) return 0;
                var start = from - first;
                var u = Vector3.Dot(start, side) / size;
                if (u < 0f || u > 1f) return 0;
                var turned = Vector3.Cross(start, across);
                var v = Vector3.Dot(way, turned) / size;
                if (v < 0f || u + v > 1f || Vector3.Dot(along, turned) / size <= 0f) return 0;
                return size < 0f ? 1 : -1;
            }

            bool LooksAlong(RaycastHit hit, Vector3 way)
            {
                var corners = faces[hit.collider];
                var corner = hit.triangleIndex * 3;
                return Vector3.Dot(Cross(corners[corner], corners[corner + 1], corners[corner + 2]), way) > 0f;
            }

            static Vector3[] Faces(Transform piece, Mesh mesh)
            {
                var points = Array.ConvertAll(mesh.vertices, piece.TransformPoint);
                return Array.ConvertAll(mesh.triangles, corner => points[corner]);
            }
        }
    }
}
