using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TestField.Building
{
    // Pictures of the open scene for docs and checks, in Temp, from a camera that is never saved.
    public static class Picture
    {
        const int Width = 1600, Height = 1000;

        public static void Take(string name, Vector3 from, Vector3 to, float fieldOfView = 62f) => Shoot(name, camera =>
        {
            camera.transform.position = from;
            camera.transform.LookAt(to);
            camera.useOcclusionCulling = false;
            camera.nearClipPlane = 0.05f;
            camera.fieldOfView = fieldOfView;
        });

        // What the player sees when they look there, their own body as their own view shows it.
        internal static void TakeOwnView(string name, Vector3 at) => Shoot(name, camera =>
        {
            camera.CopyFrom(Camera.main);
            camera.transform.position = Camera.main.transform.position;
            camera.transform.LookAt(at);
        });

        static void Shoot(string name, System.Action<Camera> aim)
        {
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            var samples = pipeline.msaaSampleCount;
            var holder = new GameObject("Picture camera") { hideFlags = HideFlags.HideAndDontSave };
            var target = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
            try
            {
                pipeline.msaaSampleCount = 4;
                var camera = holder.AddComponent<Camera>();
                aim(camera);
                camera.targetTexture = target;
                camera.Render();
                Save(target, name);
            }
            finally
            {
                pipeline.msaaSampleCount = samples;
                Object.DestroyImmediate(holder);
                Object.DestroyImmediate(target);
            }
        }

        internal static void Save(RenderTexture target, string name)
        {
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            var active = RenderTexture.active;
            RenderTexture.active = target;
            picture.ReadPixels(new Rect(0f, 0f, target.width, target.height), 0, 0);
            RenderTexture.active = active;
            File.WriteAllBytes($"Temp/{name}.png", picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
        }
    }
}
