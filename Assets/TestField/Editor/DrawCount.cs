using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Counts what Quest draws in eight directions from the busiest spots, and compares each picture with one drawn with nothing
    // culled or hidden (RoomSight.cs), so whatever hides too much shows as changed pixels. It changes nothing in the scene.
    static class DrawCount
    {
        const int Target = 200, Directions = 8, Width = 512, Height = 250, NoticeableDifference = 24;
        // From the air a player looks down on the building.
        const float Airborne = 10f, LookDown = 25f, FarPlane = 1500f;
        const float QuestLodBias = 1f;
        const string PcOnlyRoot = "LiveShadows";
        // The land's shader stands in for Lod Bias (LandThings.shader).
        const string DesktopReach = "_DesktopReach";

        static readonly (string name, Vector3 eye)[] Spots =
        {
            ("Arrival point", new Vector3(0f, 1.58f, .07f)), ("Arrival hall, middle", new Vector3(0f, 1.6f, 20f)), ("Arrival hall, south end", new Vector3(0f, 1.6f, -14f)),
            ("Arrival hall, north end", new Vector3(0f, 1.6f, 60f)), ("01", new Vector3(-26f, 1.6f, 3f)), ("02", new Vector3(-20f, 1.6f, 30f)), ("03", new Vector3(-24f, 1.6f, 38f)),
            ("04", new Vector3(-24f, 2.5f, 57f)), ("05", new Vector3(26f, 1.6f, 3f)), ("06", new Vector3(24f, 1.6f, 24f)), ("07", new Vector3(20f, 1.6f, 42f)), ("08", new Vector3(24f, 1.6f, 57f)),
            ("09, by the building", new Vector3(33f, 1.6f, 90f)), ("09, on the track", new Vector3(50f, 1.6f, 110f)), ("10, beside the pool", new Vector3(-10f, 1.6f, 81f)),
            ("10, under water", new Vector3(-20f, -1f, 84f)), ("11", new Vector3(-20f, 1.6f, -29f)), ("12", new Vector3(-48f, 1.6f, -30f)), ("13", new Vector3(-24f, 1.6f, -8f)),
            ("14", new Vector3(-50f, 1.6f, -5f)), ("15, at the door", new Vector3(14f, 1.6f, -18f)), ("15, by the screen", new Vector3(37f, -1.2f, -18f)), ("16, way in", new Vector3(0f, 1.6f, -37f)), ("16, on the first ledge", new Vector3(-5f, 5.1f, -62f)), ("16, on the second ledge", new Vector3(5f, 6.1f, -69f)), ("16, by the lamp", new Vector3(0f, 1.6f, -80f)), ("Gallery", new Vector3(-55f, 1.6f, -18f)),
            ("09, north wall", new Vector3(50f, 1.6f, 139f)), ("09, east wall", new Vector3(96f, 1.6f, 113f)), ("10, west end", new Vector3(-35f, 1.6f, 95f)),
            ("Outside, north", new Vector3(30f, 3f, 172f)), ("Outside, south", new Vector3(0f, 3f, -120f)), ("Outside, east", new Vector3(120f, 4f, 10f)), ("Outside, west", new Vector3(-110f, 4f, 20f)),
            ("Over the roof", new Vector3(0f, 12f, 45f)), ("40 m over the hall", new Vector3(0f, 40f, 20f)), ("60 m over 09", new Vector3(50f, 60f, 110f)), ("Far out, 25 m up", new Vector3(-150f, 25f, 200f)),
            ("In the wood, east", new Vector3(112f, 2.5f, 24f)), ("On a hill, north-east", new Vector3(230f, 60f, 150f)),
        };

        [MenuItem("Tools/Test Field/Count Draws")]
        static void Log() => Debug.Log(Report());

        public static string Report()
        {
            var renderers = SceneManager.GetActiveScene().GetRootGameObjects().Where(root => root.name != PcOnlyRoot)
                .SelectMany(root => root.GetComponentsInChildren<Renderer>()).Where(renderer => renderer.enabled).ToArray();
            var eye = new GameObject("Draw count eye") { hideFlags = HideFlags.HideAndDontSave };
            var target = new RenderTexture(Width, Height, 24);
            var pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var lodBias = QualitySettings.lodBias;
            var shrinking = renderers.Where(renderer => renderer.sharedMaterial != null && renderer.sharedMaterial.HasFloat(DesktopReach)).ToArray();
            var asOnQuest = new MaterialPropertyBlock();
            asOnQuest.SetFloat(DesktopReach, QuestLodBias);
            var report = new StringBuilder();
            int worst = 0, changedViews = 0;
            long most = 0;
            try
            {
                QualitySettings.lodBias = QuestLodBias;
                foreach (var renderer in shrinking) renderer.SetPropertyBlock(asOnQuest);
                var camera = eye.AddComponent<Camera>();
                camera.fieldOfView = 90f;
                camera.nearClipPlane = .05f;
                camera.farClipPlane = FarPlane;
                camera.targetTexture = target;
                foreach (var (name, place) in Spots)
                {
                    var hidden = RoomSight.HiddenFrom(place).Where(renderer => renderer != null).ToArray();
                    report.Append(name).Append(':');
                    for (var direction = 0; direction < Directions; direction++)
                    {
                        eye.transform.SetPositionAndRotation(place, Quaternion.Euler(place.y > Airborne ? LookDown : 0f, direction * 360f / Directions, 0f));
                        // Switching off and on forgets what earlier views saw.
                        foreach (var renderer in renderers) renderer.enabled = false;
                        foreach (var renderer in renderers) renderer.enabled = true;
                        foreach (var renderer in hidden) renderer.forceRenderingOff = true;
                        var culled = Take(camera, pixels, true);
                        var seen = renderers.Where(renderer => renderer.isVisible && !renderer.forceRenderingOff).ToArray();
                        var drawn = seen.Sum(renderer => renderer.sharedMaterials.Length);
                        var triangles = seen.Sum(TrianglesOf);
                        foreach (var renderer in hidden) renderer.forceRenderingOff = false;
                        var changed = Changed(culled, Take(camera, pixels, false));
                        worst = Mathf.Max(worst, drawn);
                        most = Math.Max(most, triangles);
                        if (changed > 0) changedViews++;
                        report.Append($" {drawn}/{triangles / 1000}k").Append(changed > 0 ? $" ({changed} pixels missing)" : "");
                    }
                    report.AppendLine();
                }
            }
            finally
            {
                QualitySettings.lodBias = lodBias;
                foreach (var renderer in shrinking) renderer.SetPropertyBlock(null);
                foreach (var renderer in renderers) renderer.forceRenderingOff = false;
                foreach (var renderer in renderers) renderer.enabled = true;
                UnityEngine.Object.DestroyImmediate(eye);
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(pixels);
            }
            return $"Draw count: {worst} at worst (target {Target}), {most:N0} triangles at most, {changedViews} views where culling hides something seen. Clockwise from north:\n{report}";
        }

        static long TrianglesOf(Renderer renderer)
        {
            var mesh = renderer.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
            return mesh == null ? 0 : Enumerable.Range(0, mesh.subMeshCount).Sum(part => (long)mesh.GetIndexCount(part)) / 3;
        }

        static Color32[] Take(Camera camera, Texture2D pixels, bool cull)
        {
            camera.useOcclusionCulling = cull;
            camera.Render();
            var before = RenderTexture.active;
            RenderTexture.active = camera.targetTexture;
            pixels.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0);
            RenderTexture.active = before;
            return pixels.GetPixels32();
        }

        static int Changed(Color32[] one, Color32[] other) => one.Where((pixel, index) =>
            Mathf.Abs(pixel.r - other[index].r) + Mathf.Abs(pixel.g - other[index].g) + Mathf.Abs(pixel.b - other[index].b) > NoticeableDifference).Count();
    }
}
