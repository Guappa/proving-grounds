using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // What the pool's water mirrors and the light lines on its tiles, on calm water and in waves that are the same every time, without Play mode. All is put back afterwards.
    public static class PoolReflectionPictures
    {
        const string Folder = "Captures/pool-reflection";
        const int Wide = 1920, High = 1080;
        // As many as the water's own cells in PoolShape.hlsl.
        const int CellsWide = 196, CellsAcross = 84;
        const float Clock = 1986f;
        const float Level = -0.15f, Deep = 2.5f, Slope = 2.5f / 16f;
        static readonly Vector2 Size = new Vector2(28f, 12f);
        static readonly (string name, Vector3 eye, Vector3 at, float view)[] Views =
        {
            ("across", new Vector3(-19f, 1.65f, 82.4f), new Vector3(-19f, -0.1f, 91f), 70f),
            ("along", new Vector3(-33.6f, 1.65f, 89f), new Vector3(-20f, -0.1f, 89f), 70f),
            ("back", new Vector3(-22f, 1.65f, 95.6f), new Vector3(-19f, -0.1f, 87f), 70f),
            ("swim", new Vector3(-27f, 0.02f, 88f), new Vector3(-15f, -0.05f, 91f), 80f),
            ("down", new Vector3(-24f, 1.65f, 82.7f), new Vector3(-24f, -1.4f, 84.8f), 70f),
            ("under", new Vector3(-23f, -1.6f, 90f), new Vector3(-20f, 1f, 89f), 90f),
            ("deep45", new Vector3(-27f, 1.65f, 82.7f), new Vector3(-27f, -1.4f, 85.75f), 60f),
            ("shallow45", new Vector3(-9f, 1.65f, 82.7f), new Vector3(-9f, -1.4f, 85.75f), 60f),
            ("low", new Vector3(-27f, -0.06f, 88f), new Vector3(-20f, -1.6f, 89.5f), 80f),
            ("length", new Vector3(-33.4f, 0.55f, 89.5f), new Vector3(-12f, -0.1f, 88.5f), 70f),
            ("floor", new Vector3(-27f, -1f, 88f), new Vector3(-24f, -2.5f, 89f), 80f),
        };
        // Metres high, metres long and which way each wave runs, in degrees.
        static readonly Vector3[] Waves = { new Vector3(0.035f, 3.1f, 20f), new Vector3(0.022f, 1.9f, 75f), new Vector3(0.014f, 1.2f, -35f), new Vector3(0.007f, 0.8f, 130f) };

        // `later` moves the waves and the ripples on by so many seconds, to see what jumps between frames. No views named: all of them.
        public static string Take(string name, float later = 0f, params string[] only)
        {
            var clock = Shader.GetGlobalFloat("_QWClock");
            Directory.CreateDirectory(Folder);
            var camera = new GameObject("Pool reflection camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            var film = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var picture = new Texture2D(Wide, High, TextureFormat.RGB24, false);
            var drawn = new[] { "Lining", "Surface" };
            try
            {
                (camera.targetTexture, camera.nearClipPlane, camera.farClipPlane) = (film, 0.05f, 900f);
                Shader.SetGlobalFloat("_QWClock", Clock + later);
                foreach (var waves in new[] { 0.12f, 1f })
                {
                    var water = Water(waves, later);
                    var held = new MaterialPropertyBlock();
                    held.SetTexture("_Surf", water);
                    held.SetTexture("_Foam", Texture2D.blackTexture);
                    foreach (var part in drawn) Part(part).SetPropertyBlock(held);
                    foreach (var (view, eye, at, angle) in Views)
                    {
                        if (only.Length > 0 && !only.Contains(view)) continue;
                        camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
                        camera.fieldOfView = angle;
                        camera.Render();
                        RenderTexture.active = film;
                        picture.ReadPixels(new Rect(0f, 0f, Wide, High), 0, 0);
                        File.WriteAllBytes($"{Folder}/{name}-{view}-{(waves < 1f ? "calm" : "waves")}.png", picture.EncodeToPNG());
                    }
                    foreach (var part in drawn) Part(part).SetPropertyBlock(null);
                    Object.DestroyImmediate(water);
                }
            }
            finally
            {
                Shader.SetGlobalFloat("_QWClock", clock);
                foreach (var part in drawn) Part(part).SetPropertyBlock(null);
                RenderTexture.active = null;
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(film);
                Object.DestroyImmediate(picture);
            }
            return Path.GetFullPath(Folder);
        }

        static Renderer Part(string name) => GameObject.Find("AltPlayPool/" + name).GetComponent<Renderer>();

        // The water's own picture of itself: height, depth and slope.
        static Texture2D Water(float strength, float later)
        {
            var water = new Texture2D(CellsWide, CellsAcross, TextureFormat.RGBAFloat, false, true) { wrapMode = TextureWrapMode.Clamp };
            var cells = new Color[CellsWide * CellsAcross];
            for (var index = 0; index < cells.Length; index++)
            {
                float x = ((index % CellsWide + 0.5f) / CellsWide - 0.5f) * Size.x, z = ((index / CellsWide + 0.5f) / CellsAcross - 0.5f) * Size.y;
                var still = Level - Mathf.Max(-Deep, (x - Size.x / 2f) * Slope);
                float height = 0f, slopeX = 0f, slopeZ = 0f, shallow = Mathf.Clamp01(still / 0.5f) * strength;
                foreach (var wave in Waves)
                {
                    float turns = 2f * Mathf.PI / wave.y, alongX = Mathf.Cos(wave.z * Mathf.Deg2Rad), alongZ = Mathf.Sin(wave.z * Mathf.Deg2Rad);
                    var phase = turns * (alongX * x + alongZ * z) - Mathf.Sqrt(9.81f * turns) * later;
                    height += wave.x * shallow * Mathf.Sin(phase);
                    slopeX += wave.x * shallow * turns * alongX * Mathf.Cos(phase);
                    slopeZ += wave.x * shallow * turns * alongZ * Mathf.Cos(phase);
                }
                cells[index] = new Color(Level + height, still + height, slopeX, slopeZ);
            }
            water.SetPixels(cells);
            water.Apply();
            return water;
        }
    }
}
