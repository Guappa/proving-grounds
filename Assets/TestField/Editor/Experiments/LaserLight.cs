using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // What a curtain of lasers looks like. A warning is thin dashed lines under lit lenses; a deadly one adds the full beams, unbroken, with
    // a white core, a glow and a spot where each meets the floor. So the two differ in shape, not in colour alone.
    static class LaserLight
    {
        internal const int Beams = 10;
        internal const float LensRadius = 0.017f, LensDepth = 0.02f;
        const float FloorStrip = 0.006f, Clear = 0.003f, Dash = 0.1f, DashEvery = 0.3f;

        readonly struct Look
        {
            internal readonly float Core, Whole, White, Glow;
            internal Look(float core, float whole, float white, float glow) => (Core, Whole, White, Glow) = (core, whole, white, glow);
            internal Vector4 Shape => new Vector4(Core, Whole, White, Glow);
        }

        static readonly Look WarningLine = new Look(0.0016f, 0.008f, 0.3f, 0.6f), WarningLens = new Look(0.007f, 0.03f, 0.6f, 0.7f);
        static readonly Look Beam = new Look(0.0032f, 0.026f, 1f, 0.8f), Lens = new Look(0.011f, 0.05f, 1f, 1f), FloorSpot = new Look(0.009f, 0.06f, 1f, 1f);

        // How far from the curtain's middle a beam stands.
        internal static float Across(int beam, float width) => ((beam + 0.5f) / Beams - 0.5f) * width;

        internal static GameObject Warning(Transform curtain, float width, float top) => Show(curtain, "Warning", width, top, WarningLine, WarningLens, null);

        internal static GameObject Deadly(Transform curtain, float width, float top) => Show(curtain, "Deadly", width, top, Beam, Lens, FloorSpot);

        static GameObject Show(Transform curtain, string name, float width, float top, Look beam, Look lens, Look? floor)
        {
            List<Vector3> points = new List<Vector3>();
            List<Vector2> across = new List<Vector2>();
            List<Vector4> shapes = new List<Vector4>();
            List<int> triangles = new List<int>();
            var under = top - LensDepth;
            for (var index = 0; index < Beams; index++)
            {
                var foot = Vector3.right * Across(index, width);
                if (floor.HasValue) Line(foot, FloorStrip, under);
                else for (var high = under; high - Dash > FloorStrip; high -= DashEvery) Line(foot, high - Dash, high);
                Spot(foot + Vector3.up * (under - Clear), lens);
                if (floor.HasValue) Spot(foot + Vector3.up * (FloorStrip + Clear), floor.Value);
            }
            var shown = ExperimentParts.Child(curtain, name, Vector3.zero);
            shown.AddComponent<MeshFilter>().sharedMesh = Save("Laser" + name, points, across, shapes, triangles);
            var renderer = shown.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ExperimentParts.MaterialOnce("LaserLight", "TestField/LaserLight", _ => { });
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return shown;

            void Line(Vector3 foot, float from, float to) => Card(beam, corner => foot + Vector3.up * (corner.y > 0f ? to : from), corner => new Vector2(corner.x, 0f));

            void Spot(Vector3 middle, Look look) => Card(look, corner => middle + new Vector3(corner.x, 0f, corner.y) * look.Whole, corner => corner);

            void Card(Look look, System.Func<Vector2, Vector3> place, System.Func<Vector2, Vector2> share)
            {
                var first = points.Count;
                foreach (var corner in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) })
                {
                    points.Add(place(corner));
                    across.Add(share(corner));
                    shapes.Add(look.Shape);
                }
                foreach (var step in new[] { 0, 2, 1, 0, 3, 2 }) triangles.Add(first + step);
            }
        }

        static Mesh Save(string name, List<Vector3> points, List<Vector2> across, List<Vector4> shapes, List<int> triangles)
        {
            var path = $"{ExperimentParts.MeshFolder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear(false);
            mesh.name = name;
            mesh.SetVertices(points);
            mesh.SetUVs(0, across);
            mesh.SetUVs(1, shapes);
            mesh.SetTriangles(triangles, 0);
            // A beam's card gets its width in the shader.
            var bounds = mesh.bounds;
            bounds.Expand(new Vector3(0.2f, 0f, 0.2f));
            mesh.bounds = bounds;
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;
        }
    }
}
