using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Where the pool's water meets its walls and its slope, each caught at the highest wave while stand-in bodies wade and jump in. Needs Play mode.
    public static class PoolEdgePictures
    {
        const string Folder = "Captures/edge", SurfacePath = "Assets/ThirdParty/AltPlay/Pool/Generated/PoolSurface.asset";
        const int Columns = 196, Rows = 84, Wide = 1100, Tall = 620, ShoreColumns = 52, SheetRows = 43;
        const float West = -33f, South = 83f, Cell = 28f / Columns, ShoreFrom = 24.36f, ShoreCell = 0.07f, SheetRow = 12f / SheetRows, Seconds = 8f, HigherBy = 0.006f, Film = 0.006f;

        public static void Take(string name)
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("The water only moves in Play mode: start it first.");
            new Shoot(name).Start();
        }

        sealed class Shoot
        {
            readonly string name;
            readonly CustomRenderTexture surface = AssetDatabase.LoadAssetAtPath<CustomRenderTexture>(SurfacePath);
            readonly Texture2D water = new Texture2D(Columns, Rows, TextureFormat.RGBAHalf, false, true), picture = new Texture2D(Wide, Tall, TextureFormat.RGB24, false);
            readonly RenderTexture target = new RenderTexture(Wide, Tall, 24) { antiAliasing = 4 };
            readonly Dictionary<string, float> highest = new Dictionary<string, float>();
            readonly Dictionary<string, string> found = new Dictionary<string, string>();
            Color[] texels;
            Camera camera;
            float began;
            int lastFrame = -1;

            public Shoot(string name) => this.name = name;

            public void Start()
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(Report, "");
                camera = new GameObject("Pool edge camera").AddComponent<Camera>();
                camera.CopyFrom(Camera.main);
                camera.enabled = false;
                camera.fieldOfView = 45f;
                camera.nearClipPlane = 0.03f;
                camera.targetTexture = target;
                began = Time.realtimeSinceStartup;
                EditorApplication.update += Step;
            }

            string Report => $"{Folder}/{name}.txt";

            void Step()
            {
                if (!EditorApplication.isPlaying) { EditorApplication.update -= Step; return; }
                EditorApplication.QueuePlayerLoopUpdate();
                if (Time.frameCount == lastFrame) return;
                lastFrame = Time.frameCount;
                var age = Time.realtimeSinceStartup - began;
                Bodies(age);
                Read();
                Walls();
                Slope();
                Lifted();
                if (age > Seconds) Finish();
            }

            // One wades down the slope and back, three jump in beside each wall.
            static void Bodies(float age)
            {
                float jump = 0.85f + 1.05f * Mathf.Cos(age * 5f), leap = 0.85f + 1.05f * Mathf.Cos(age * 8f);
                Shader.SetGlobalVector("_QWBody13", new Vector4(-7.4f + 1.9f * Mathf.Cos(age * 1.7f), 1.45f, 89f, 1f));
                for (var body = 0; body < 3; body++)
                {
                    Shader.SetGlobalVector($"_QWBody{12 - body}", new Vector4(-32f, leap, 86f + body * 0.6f, 1f));
                    Shader.SetGlobalVector($"_QWBody{9 - body}", new Vector4(-20f + body * 0.7f, jump, 83.8f, 1f));
                    Shader.SetGlobalVector($"_QWBody{6 - body}", new Vector4(-16f + body * 0.7f, jump, 94.2f, 1f));
                }
            }

            void Read()
            {
                RenderTexture.active = surface;
                water.ReadPixels(new Rect(0, 0, Columns, Rows), 0, 0);
                RenderTexture.active = null;
                texels = water.GetPixels();
            }

            // The sheet as drawn: its corners stand on the floor by the rounded depth, and it is cut where that depth ends. What it stands above the water's own depth there is the gap.
            void Lifted()
            {
                float widest = 0f, atX = 0f, atZ = 0f;
                for (var row = 1; row < SheetRows; row++)
                {
                    var z = row * SheetRow;
                    for (var column = 0; column < ShoreColumns; column++)
                    {
                        float low = Mathf.Max(Drawn(ShoreFrom + column * ShoreCell, z).y, Film), high = Mathf.Max(Drawn(ShoreFrom + (column + 1) * ShoreCell, z).y, Film);
                        for (var part = 0f; part < 1f; part += 0.125f)
                        {
                            var x = ShoreFrom + (column + part) * ShoreCell;
                            var depth = Drawn(x, z).y;
                            var gap = Mathf.Lerp(low, high, part) - depth;
                            if (depth > 0.003f && depth < 0.012f && gap > widest) (widest, atX, atZ) = (gap, x, z);
                        }
                    }
                }
                if (widest <= 0f) return;
                var edge = new Vector3(West + atX, Bed(atX) + widest / 2f, South + atZ);
                Keep("gap-land", widest, edge + new Vector3(0.55f, 0.07f, -0.35f), edge);
                Keep("gap-side", widest, edge + new Vector3(0.05f, 0.05f, -0.7f), edge);
            }

            static float Bed(float x) => Mathf.Max(-2.5f, (x - 28f) * 0.15625f);

            // PoolDraw's Rounded, for one place counted from the pool's corner: height and depth.
            Vector2 Drawn(float x, float z)
            {
                float column = x / Cell - 0.5f, row = z / Cell - 0.5f;
                int left = Mathf.FloorToInt(column), below = Mathf.FloorToInt(row);
                Vector4 across = Spread(column - left), up = Spread(row - below);
                var sum = Vector2.zero;
                for (var i = 0; i < 4; i++)
                    for (var j = 0; j < 4; j++)
                    {
                        var texel = texels[Mathf.Clamp(below - 1 + j, 0, Rows - 1) * Columns + Mathf.Clamp(left - 1 + i, 0, Columns - 1)];
                        sum += across[i] * up[j] * new Vector2(texel.r, texel.g);
                    }
                return sum;
            }

            static Vector4 Spread(float f) => new Vector4((1f - f) * (1f - f) * (1f - f), 4f - 6f * f * f + 3f * f * f * f, 1f + 3f * f + 3f * f * f - 3f * f * f * f, f * f * f) / 6f;

            float Height(int column, int row) => water.GetPixel(column, row).r;
            float Depth(int column, int row) => water.GetPixel(column, row).g;
            static float X(int column) => West + (column + 0.5f) * Cell;
            static float Z(int row) => South + (row + 0.5f) * Cell;

            void Walls()
            {
                var west = Enumerable.Range(8, 68).OrderByDescending(row => Height(0, row)).First();
                Keep("west", Height(0, west), new Vector3(-33.7f, 0.22f, Z(west) - 0.9f), new Vector3(-33f, 0f, Z(west)));
                var south = Enumerable.Range(40, 120).OrderByDescending(column => Height(column, 0)).First();
                Keep("south", Height(south, 0), new Vector3(X(south) - 0.7f, 0.3f, 81.9f), new Vector3(X(south), 0f, 83.1f));
                var north = Enumerable.Range(40, 120).OrderByDescending(column => Height(column, Rows - 1)).First();
                Keep("north", Height(north, Rows - 1), new Vector3(X(north) - 0.7f, 0.3f, 96.1f), new Vector3(X(north), 0f, 94.9f));
            }

            void Slope()
            {
                var fronts = Enumerable.Range(8, 68).Select(row => (row, column: Enumerable.Range(0, 70).Select(step => Columns - 1 - step).FirstOrDefault(column => Depth(column, row) > 0.004f))).ToArray();
                var far = fronts.OrderByDescending(front => front.column).First();
                Vector3 edge = new Vector3(X(far.column), -0.08f, Z(far.row));
                Keep("slope-land", X(far.column), edge + new Vector3(1f, 0.36f, -0.5f), edge + Vector3.left * 0.3f);
                Keep("slope-water", X(far.column), edge + new Vector3(-1.5f, 0.2f, -0.6f), edge);
                var steep = fronts.OrderByDescending(front => Depth(Mathf.Max(front.column - 2, 0), front.row)).First();
                edge = new Vector3(X(steep.column), -0.08f, Z(steep.row));
                Keep("slope-front", Depth(Mathf.Max(steep.column - 2, 0), steep.row), edge + new Vector3(0.8f, 0.22f, -0.4f), edge + Vector3.left * 0.1f);
            }

            void Keep(string view, float height, Vector3 from, Vector3 to)
            {
                if (highest.TryGetValue(view, out var before) && height < before + HigherBy) return;
                highest[view] = height;
                found[view] = $"{height:F3} seen from {from:F2}";
                camera.transform.position = from;
                camera.transform.LookAt(to);
                camera.Render();
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, Wide, Tall), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes($"{Folder}/{name}-{view}.jpg", picture.EncodeToJPG(92));
            }

            void Finish()
            {
                EditorApplication.update -= Step;
                File.WriteAllText(Report, string.Join("\n", found.Select(view => $"{view.Key}: {view.Value}")) + "\nEND");
                camera.targetTexture = null;
                UnityEngine.Object.Destroy(camera.gameObject);
                EditorApplication.isPlaying = false;
            }
        }
    }
}
