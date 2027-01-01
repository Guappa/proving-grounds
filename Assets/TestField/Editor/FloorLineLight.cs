using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Unwrapping can cut a long floor line lengthwise, and its halves then take their light from two places and differ in shade.
    // Every mark is a fan round its middle, so its triangles are known by their first corner.
    static class FloorLineLight
    {
        const float WidestLine = 0.2f;

        [MenuItem("Tools/Test Field/Keep Floor Lines Whole In The Light")]
        static void Log() => Debug.Log(MendScene());

        public static string MendScene()
        {
            var mended = new List<string>();
            foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(filter => HoldsLines(filter.name)))
            {
                var lines = Mend(filter.sharedMesh);
                if (lines == 0) continue;
                EditorUtility.SetDirty(filter.sharedMesh);
                mended.Add($"{filter.transform.parent.name} {lines}");
            }
            AssetDatabase.SaveAssets();
            return mended.Count == 0 ? "Every floor line is whole in the light." : "Lines made whole: " + string.Join(", ", mended);
        }

        public static bool HoldsLines(string piece) => piece == "Signs" || piece == "FloorMarks";

        // The whole line moves into its largest piece's light, which is room of its own whatever lies beside it.
        public static int Mend(Mesh mesh)
        {
            Vector3[] spots = mesh.vertices, normals = mesh.normals;
            var light = mesh.uv2;
            var corners = mesh.triangles;
            if (light.Length == 0) return 0;
            var lines = Enumerable.Range(0, corners.Length / 3).Where(triangle => normals[corners[triangle * 3]].y > 0.99f)
                .GroupBy(triangle => spots[corners[triangle * 3]], triangle => new[] { corners[triangle * 3], corners[triangle * 3 + 1], corners[triangle * 3 + 2] })
                .Where(fan => fan.Select(triangle => triangle[0]).Distinct().Count() > 1 && IsLine(fan.SelectMany(triangle => triangle), spots)).ToArray();
            foreach (var line in lines)
            {
                var room = line.GroupBy(triangle => triangle[0]).Select(piece => Around(piece.SelectMany(triangle => triangle).Select(point => light[point])))
                    .OrderByDescending(piece => piece.width * piece.height).First();
                Lay(line.SelectMany(triangle => triangle).Distinct().ToArray(), room, spots, light);
            }
            if (lines.Length > 0) mesh.uv2 = light;
            return lines.Length;
        }

        static bool IsLine(IEnumerable<int> points, Vector3[] spots)
        {
            var area = Around(points.Select(point => new Vector2(spots[point].x, spots[point].z)));
            return Mathf.Min(area.width, area.height) < WidestLine;
        }

        static void Lay(int[] points, Rect room, Vector3[] spots, Vector2[] light)
        {
            var area = Around(points.Select(point => new Vector2(spots[point].x, spots[point].z)));
            var turned = area.width > area.height != room.width > room.height;
            foreach (var point in points)
            {
                float east = Mathf.InverseLerp(area.xMin, area.xMax, spots[point].x), north = Mathf.InverseLerp(area.yMin, area.yMax, spots[point].z);
                light[point] = new Vector2(Mathf.Lerp(room.xMin, room.xMax, turned ? north : east), Mathf.Lerp(room.yMin, room.yMax, turned ? east : north));
            }
        }

        static Rect Around(IEnumerable<Vector2> points)
        {
            var all = points.ToArray();
            return Rect.MinMaxRect(all.Min(point => point.x), all.Min(point => point.y), all.Max(point => point.x), all.Max(point => point.y));
        }
    }
}
