using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // A piece smaller than a few texels gets a scrap of the lightmap for each of its faces, so neighbouring faces read unrelated light.
    // Here it reads the light of the flat face it stands on instead, straight below each of its corners.
    static class LentLight
    {
        const float FewestTexels = 3f, StandsWithin = 0.01f, SamePlane = 0.001f, SameFacing = 0.999f, Welds = 10000f;

        sealed class Piece
        {
            public readonly List<int> Corners = new List<int>();
            public Bounds Bounds;
        }

        // For joined pieces that are baked already: no other light moves, so the bake stays right.
        [MenuItem("Tools/Test Field/Lend Small Pieces Light")]
        static void LogLend() => Debug.Log(LendAll());

        internal static string LendAll()
        {
            var lit = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(renderer => renderer.transform.parent != null && renderer.transform.parent.name == "Joined" && renderer.receiveGI == ReceiveGI.Lightmaps && renderer.lightmapIndex >= 0 && renderer.lightmapIndex < LightmapSettings.lightmaps.Length);
            var told = new List<string>();
            foreach (var renderer in lit)
            {
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                told.Add($"{renderer.name}: {Lend(mesh, renderer.scaleInLightmap)}");
                EditorUtility.SetDirty(mesh);
            }
            AssetDatabase.SaveAssets();
            return string.Join("\n", told);
        }

        internal static string Lend(Mesh mesh, float detail)
        {
            Vector3[] corners = mesh.vertices;
            int[] triangles = mesh.triangles;
            Vector2[] charts = mesh.uv2;
            var smallest = FewestTexels / (LightmapUnwrap.TexelsPerMetre * detail);
            var pieces = Pieces(corners, triangles);
            var small = pieces.Where(piece => piece.Bounds.size.magnitude < smallest).ToArray();
            var large = pieces.Except(small).ToArray();
            var lent = 0;
            foreach (var piece in small)
            {
                var face = FaceBelow(piece, large, corners, triangles);
                if (face == null) continue;
                foreach (var corner in piece.Corners.Select(index => triangles[index]).Distinct()) charts[corner] = ChartAt(corners[corner], face, corners, charts, triangles);
                lent++;
            }
            mesh.uv2 = charts;
            return $"{lent} of {small.Length} small pieces lit by what they stand on";
        }

        // Triangles that share a corner's place belong together, whatever their normals. `Corners` holds places in `triangles`.
        static List<Piece> Pieces(Vector3[] corners, int[] triangles)
        {
            var places = new Dictionary<Vector3Int, int>();
            var placeOf = corners.Select(corner =>
            {
                var key = Vector3Int.RoundToInt(corner * Welds);
                if (!places.TryGetValue(key, out var place)) places[key] = place = places.Count;
                return place;
            }).ToArray();
            var leader = Enumerable.Range(0, places.Count).ToArray();
            int Leader(int place)
            {
                while (leader[place] != place) place = leader[place] = leader[leader[place]];
                return place;
            }
            for (var index = 0; index < triangles.Length; index++) leader[Leader(placeOf[triangles[index]])] = Leader(placeOf[triangles[index - index % 3]]);

            var pieces = new Dictionary<int, Piece>();
            for (var index = 0; index < triangles.Length; index++)
            {
                var corner = corners[triangles[index]];
                if (!pieces.TryGetValue(Leader(placeOf[triangles[index]]), out var piece)) pieces[Leader(placeOf[triangles[index]])] = piece = new Piece { Bounds = new Bounds(corner, Vector3.zero) };
                piece.Corners.Add(index);
                piece.Bounds.Encapsulate(corner);
            }
            return pieces.Values.ToList();
        }

        // The triangles of the one flat face nearest to the piece, as first corners in `triangles`; null if nothing is close enough.
        static List<int> FaceBelow(Piece piece, Piece[] large, Vector3[] corners, int[] triangles)
        {
            var near = piece.Bounds;
            near.Expand(2f * StandsWithin);
            var foot = piece.Corners.Select(index => corners[triangles[index]]).Distinct().ToArray();
            var closest = StandsWithin;
            Piece host = null;
            var chosen = -1;
            foreach (var candidate in large.Where(other => other.Bounds.Intersects(near)))
                for (var index = 0; index < candidate.Corners.Count; index += 3)
                {
                    var first = candidate.Corners[index];
                    Vector3 a = corners[triangles[first]], b = corners[triangles[first + 1]], c = corners[triangles[first + 2]];
                    var reach = new Bounds(a, Vector3.zero);
                    reach.Encapsulate(b);
                    reach.Encapsulate(c);
                    if (!reach.Intersects(near)) continue;
                    var away = foot.Average(point => Vector3.Distance(point, Nearest(point, a, b, c)));
                    var touching = foot.Min(point => Vector3.Distance(point, Nearest(point, a, b, c)));
                    if (touching > StandsWithin || chosen >= 0 && away >= closest) continue;
                    (closest, host, chosen) = (away, candidate, first);
                }
            if (host == null) return null;
            var origin = corners[triangles[chosen]];
            var facing = Facing(chosen, corners, triangles);
            return Enumerable.Range(0, host.Corners.Count / 3).Select(index => host.Corners[index * 3])
                .Where(first => Vector3.Dot(Facing(first, corners, triangles), facing) > SameFacing && Mathf.Abs(Vector3.Dot(corners[triangles[first]] - origin, facing)) < SamePlane).ToList();
        }

        static Vector3 Facing(int first, Vector3[] corners, int[] triangles)
        {
            var cross = Vector3.Cross(corners[triangles[first + 1]] - corners[triangles[first]], corners[triangles[first + 2]] - corners[triangles[first]]);
            return cross / Mathf.Max(cross.magnitude, 1e-12f);
        }

        static Vector2 ChartAt(Vector3 point, List<int> face, Vector3[] corners, Vector2[] charts, int[] triangles)
        {
            var closest = float.MaxValue;
            var found = Vector2.zero;
            foreach (var first in face)
            {
                int one = triangles[first], two = triangles[first + 1], three = triangles[first + 2];
                var spot = Nearest(point, corners[one], corners[two], corners[three]);
                var away = (spot - point).sqrMagnitude;
                if (away >= closest) continue;
                closest = away;
                Vector3 along = corners[two] - corners[one], aside = corners[three] - corners[one], to = spot - corners[one];
                float aa = Vector3.Dot(along, along), ab = Vector3.Dot(along, aside), bb = Vector3.Dot(aside, aside), ta = Vector3.Dot(to, along), tb = Vector3.Dot(to, aside);
                var whole = aa * bb - ab * ab;
                found = charts[one] + (charts[two] - charts[one]) * ((bb * ta - ab * tb) / whole) + (charts[three] - charts[one]) * ((aa * tb - ab * ta) / whole);
            }
            return found;
        }

        // The point of a triangle nearest to another point.
        static Vector3 Nearest(Vector3 point, Vector3 a, Vector3 b, Vector3 c)
        {
            var normal = Vector3.Cross(b - a, c - a);
            var flat = point - normal * (Vector3.Dot(point - a, normal) / Mathf.Max(normal.sqrMagnitude, 1e-18f));
            if (Vector3.Dot(Vector3.Cross(b - a, flat - a), normal) >= 0f && Vector3.Dot(Vector3.Cross(c - b, flat - b), normal) >= 0f && Vector3.Dot(Vector3.Cross(a - c, flat - c), normal) >= 0f) return flat;
            return new[] { OnEdge(point, a, b), OnEdge(point, b, c), OnEdge(point, c, a) }.OrderBy(spot => (spot - point).sqrMagnitude).First();
        }

        static Vector3 OnEdge(Vector3 point, Vector3 from, Vector3 to) => from + (to - from) * Mathf.Clamp01(Vector3.Dot(point - from, to - from) / Mathf.Max((to - from).sqrMagnitude, 1e-18f));
    }
}
