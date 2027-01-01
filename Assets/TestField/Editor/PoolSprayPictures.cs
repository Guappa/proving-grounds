using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // The pool's spray at its fullest, where waves hit the wall, the slope, a crate and a standing player, with the most drops at each. Needs Play mode.
    public static class PoolSprayPictures
    {
        const string Folder = "Captures/spray", Generated = "Assets/ThirdParty/AltPlay/Pool/Generated/";
        const int Drops = 704, Splashes = 192, Wide = 1400, Tall = 800, FewestShown = 3;
        const float CalmUntil = 4f, WallUntil = 8f, MovesAt = 7.6f, Seconds = 13f, BetterBy = 1.1f, InTheAir = 0.12f;
        static readonly Vector3 CrateSpot = new Vector3(-7.4f, -0.36f, 88.2f), PlayerSpot = new Vector3(-8.4f, -0.3f, 89.6f), PoolMiddle = new Vector3(-19f, 0f, 89f);

        public static void Take()
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("The water only moves in Play mode: start it first.");
            new Shoot().Start();
        }

        sealed class Shoot
        {
            readonly CustomRenderTexture flights = AssetDatabase.LoadAssetAtPath<CustomRenderTexture>(Generated + "PoolDrops.asset");
            readonly Texture2D drops = new Texture2D(Drops, 2, TextureFormat.RGBAFloat, false, true), picture = new Texture2D(Wide, Tall, TextureFormat.RGB24, false);
            readonly RenderTexture target = new RenderTexture(Wide, Tall, 24) { antiAliasing = 4 };
            readonly SortedDictionary<string, int> most = new SortedDictionary<string, int>();
            readonly Dictionary<string, int> shown = new Dictionary<string, int>();
            Camera camera;
            float began;
            int lastFrame = -1;
            bool moved;

            public void Start()
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(Report, "");
                foreach (var map in new[] { "PoolState", "PoolFoam", "PoolSurface", "PoolDrops", "PoolTouch" })
                    AssetDatabase.LoadAssetAtPath<CustomRenderTexture>($"{Generated}{map}.asset").Initialize();
                var crate = GameObject.Find("Crate20Kg");
                crate.GetComponent<Rigidbody>().isKinematic = true;
                crate.transform.SetPositionAndRotation(CrateSpot, Quaternion.Euler(0f, 20f, 0f));
                Teleport(new Vector3(-26f, 0.05f, 79f), 0f);
                camera = new GameObject("Pool spray camera").AddComponent<Camera>();
                camera.CopyFrom(Camera.main);
                camera.enabled = false;
                camera.cullingMask = ~0;
                camera.fieldOfView = 45f;
                camera.nearClipPlane = 0.03f;
                camera.targetTexture = target;
                began = Time.realtimeSinceStartup;
                EditorApplication.update += Step;
            }

            static string Report => $"{Folder}/log.txt";

            static void Teleport(Vector3 spot, float turn) => BSScene.Instance().events.OnTeleport.Invoke(spot, new Vector3(0f, turn, 0f), true, false);

            void Step()
            {
                if (!EditorApplication.isPlaying) { EditorApplication.update -= Step; return; }
                EditorApplication.QueuePlayerLoopUpdate();
                if (Time.frameCount == lastFrame) return;
                lastFrame = Time.frameCount;
                var age = Time.realtimeSinceStartup - began;
                var phase = age < CalmUntil ? "calm" : age < WallUntil ? "wall" : "slope";
                if (age > MovesAt && !moved)
                {
                    moved = true;
                    Teleport(PlayerSpot, 90f);
                }
                Push(phase, age);
                Look(phase);
                if (age > Seconds) Finish();
            }

            // Four abreast wade to and fro beside the wall, then up towards the slope, and are gone before the last waves arrive.
            static void Push(string phase, float age)
            {
                for (var body = 0; body < 4; body++)
                {
                    var at = Vector4.zero;
                    if (phase == "wall" && age < WallUntil - 1.2f) at = new Vector4(-31f - 0.7f * Mathf.Cos((age - CalmUntil) * 3f), 1.3f, 87.5f + body * 0.9f, 1f);
                    if (phase == "slope" && age < Seconds - 1f) at = new Vector4(-11f - 1.1f * Mathf.Cos((age - WallUntil) * 2.6f), 1.2f, 87.5f + body * 0.9f, 1f);
                    Shader.SetGlobalVector($"_QWBody{10 + body}", at);
                }
            }

            void Look(string phase)
            {
                RenderTexture.active = flights;
                drops.ReadPixels(new Rect(0, 0, Drops, 2), 0, 0);
                RenderTexture.active = null;
                var spray = drops.GetPixels(0, 0, Drops, 1).Skip(Splashes).Where(drop => drop.a > 0f).Select(drop => PoolMiddle + new Vector3(drop.r, drop.g, drop.b)).ToArray();
                Count($"{phase}: all spray", spray.Length);
                Count($"{phase}: draws", UnityStats.drawCalls);
                Vector3[] Round(Vector3 spot, float reach) => spray.Where(drop => new Vector2(drop.x - spot.x, drop.z - spot.z).magnitude < reach).ToArray();
                var atWall = spray.Where(drop => drop.x < -32f).ToArray();
                if (phase == "wall" && atWall.Length > 0)
                {
                    var along = Mathf.Clamp(atWall.Average(drop => drop.z), 86f, 92f);
                    Keep("wall", atWall, new Vector3(-34.6f, 0.9f, along - 2.4f), new Vector3(-32.6f, 0.15f, along));
                }
                if (phase != "slope") return;
                Keep("crate", Round(CrateSpot, 0.8f), new Vector3(-8.7f, 0.5f, 86.3f), new Vector3(-7.4f, 0.05f, 88.3f));
                Keep("player", Round(PlayerSpot, 0.7f), new Vector3(-10.6f, 0.9f, 87.6f), new Vector3(-8.4f, 0.45f, 89.6f));
                var breaking = spray.Except(Round(CrateSpot, 1.1f)).Except(Round(PlayerSpot, 1.1f)).Where(drop => drop.x > -12f && drop.z > 83.3f && drop.z < 94.7f).ToArray();
                if (breaking.Length == 0) return;
                var middle = breaking.Aggregate(Vector3.zero, (sum, drop) => sum + drop) / breaking.Length;
                Keep("slope", breaking, new Vector3(middle.x + 1.4f, 0.5f, middle.z - 2.4f), new Vector3(middle.x, 0.1f, middle.z));
            }

            void Count(string what, int number) => most[what] = most.TryGetValue(what, out var before) ? Mathf.Max(before, number) : number;

            void Keep(string view, Vector3[] there, Vector3 from, Vector3 to)
            {
                Count("at the " + view, there.Length);
                var number = there.Count(drop => drop.y > InTheAir);
                if (number < FewestShown || shown.TryGetValue(view, out var before) && number < before * BetterBy) return;
                shown[view] = number;
                camera.transform.position = from;
                camera.transform.LookAt(to);
                camera.Render();
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, Wide, Tall), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes($"{Folder}/{view}.jpg", picture.EncodeToJPG(93));
            }

            void Finish()
            {
                EditorApplication.update -= Step;
                File.WriteAllText(Report, string.Join("\n", most.Select(entry => $"{entry.Key}: {entry.Value}")) + "\nEND");
                camera.targetTexture = null;
                UnityEngine.Object.Destroy(camera.gameObject);
                EditorApplication.isPlaying = false;
            }
        }
    }
}
