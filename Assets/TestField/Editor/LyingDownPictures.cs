using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TestField.Building
{
    // Photographs every loose piece alone on a light floor in the poses a player leaves it in, and one of them on a bench, a ramp,
    // a step, outdoors and in the air, with PC's and with Quest's shadows.
    static class LyingDownPictures
    {
        const string Folder = "Captures/lying", LiveArea = "_LiveShadowArea", Sample = "AltPlayFrost/Frost crystal 1";
        const int Width = 640, Height = 480;
        static readonly Vector3 Floor = new Vector3(-27f, 0f, 5f);
        static readonly (string name, Vector3 pose)[] Poses = { ("upright", new Vector3(0f, 35f, 0f)), ("side", new Vector3(0f, 35f, 90f)), ("leaning", new Vector3(35f, 35f, 25f)) };
        // On its side, unless it says otherwise.
        static readonly (string name, Vector3 spot, float lift)[] Places =
        {
            ("bench", new Vector3(-14.2f, 0.75f, 22.4f), 0f), ("ramp", new Vector3(-32.1f, 0.76f, 64f), 0f), ("step", new Vector3(28f, -0.56f, -8.2f), 0f), ("stage", new Vector3(38f, -2.8f, -18f), 0f),
            ("yard", new Vector3(12f, 0f, 82f), 0f), ("hill", new Vector3(40f, 0.75f, 134.5f), 0f), ("air-30cm", Floor, 0.3f), ("air-90cm", Floor, 0.9f),
        };

        [MenuItem("Tools/Test Field/Picture Props Lying Down")]
        static void Take() => Debug.Log(Take("now"));

        public static string Take(string label)
        {
            Directory.CreateDirectory(Folder);
            var urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            var smoothing = urp.msaaSampleCount;
            var area = Shader.GetGlobalVector(LiveArea);
            var light = GameObject.Find("LiveShadows");
            var pieces = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>()).Where(part => part.name == ContactShadows.Name)
                .GroupBy(shadow => shadow.GetComponent<MeshFilter>().sharedMesh).Select(same => same.First().parent.gameObject).ToArray();
            try
            {
                urp.msaaSampleCount = 4;
                foreach (var live in new[] { true, false })
                {
                    light.SetActive(live);
                    Shader.SetGlobalVector(LiveArea, live ? LiveShadows.Reach : Vector4.zero);
                    var end = live ? "pc" : "quest";
                    foreach (var piece in pieces) foreach (var (pose, turn) in Poses) Shoot($"{label}-{piece.name}-{pose}-{end}", piece, Quaternion.Euler(turn), Floor, live);
                    foreach (var (place, spot, lift) in Places) Shoot($"{label}-place-{place}-{end}", GameObject.Find(Sample), Quaternion.Euler(Poses[1].pose), spot + Vector3.up * lift, live);
                }
            }
            finally
            {
                urp.msaaSampleCount = smoothing;
                Shader.SetGlobalVector(LiveArea, area);
                light.SetActive(true);
            }
            return $"{pieces.Length} pieces in {Folder}, named {label}.";
        }

        static void Shoot(string name, GameObject source, Quaternion pose, Vector3 spot, bool live)
        {
            var copy = Object.Instantiate(source);
            try
            {
                foreach (var part in copy.GetComponentsInChildren<Transform>(true))
                {
                    part.gameObject.hideFlags = HideFlags.HideAndDontSave;
                    if (part.name.StartsWith("LiveShadow")) part.gameObject.SetActive(live);
                }
                copy.transform.rotation = pose;
                var points = ContactShadows.AllPoints(copy).Select(copy.transform.TransformPoint).ToArray();
                var bounds = new Bounds(points[0], Vector3.zero);
                foreach (var point in points) bounds.Encapsulate(point);
                copy.transform.position += spot - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                var away = Mathf.Max(bounds.extents.magnitude, 0.12f) * 3.2f;
                Shoot(name, spot + new Vector3(0f, 0.75f, -0.66f) * away, spot + Vector3.up * bounds.extents.y * 0.6f, 45f);
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        static void Shoot(string name, Vector3 from, Vector3 at, float view)
        {
            var camera = new GameObject("Lying down camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            var target = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
            camera.fieldOfView = view;
            camera.nearClipPlane = 0.02f;
            camera.transform.position = from;
            camera.transform.LookAt(at);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            File.WriteAllBytes($"{Folder}/{name}.jpg", picture.EncodeToJPG(93));
            RenderTexture.active = null;
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(picture);
        }
    }
}
