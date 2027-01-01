using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;

namespace TestField.Building
{
    // What the frost gun's ice costs the graphics card in one eye: AltPlay's own ice, ours, ours melting and its water, drawn in turn within each editor frame, outside Play mode.
    // A line a view and state in `Temp`, END last. Another program on the graphics card only ever adds time to a frame, so each time is the fastest quarter's.
    public static class FrostCost
    {
        const int Width = 2064, Height = 2208, Samples = 4, SettlingFrames = 20;
        const float FieldOfView = 96f, PlaceApart = 0.8f, FullLength = 255 * PlaceApart, ShortLength = 8f;
        const float HardAge = 10f, MeltingAge = 22.5f, EyeOverIce = 1.65f, Beside = 10f;
        const string OldIce = "Assets/ThirdParty/AltPlay/World/";

        sealed class State
        {
            public string Name;
            public float Age;
            public GameObject[] Shown;
            public CustomSampler Sampler;
            public Recorder Timer;
            public readonly List<double> Times = new List<double>();
        }

        // `from` and `along` give the full track, and the short piece begins there too.
        public static void Start(string file, Vector3 from, Vector3 along, bool asOnQuest, int frames)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first: this lays ice of its own.");
            var path = $"Temp/{file}.txt";
            File.WriteAllText(path, "");
            var root = new GameObject("Frost cost") { hideFlags = HideFlags.HideAndDontSave };
            var quality = QualitySettings.GetQualityLevel();
            var isAsync = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            if (asOnQuest) QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names, "Mobile"), true);
            var made = new List<UnityEngine.Object> { root };

            var camera = new GameObject("Eye").AddComponent<Camera>();
            camera.transform.SetParent(root.transform);
            var target = new RenderTexture(Width, Height, 24) { antiAliasing = Samples };
            made.Add(target);
            (camera.targetTexture, camera.fieldOfView, camera.nearClipPlane, camera.useOcclusionCulling, camera.enabled) = (target, FieldOfView, 0.05f, false, false);

            var old = Piece("Old", Mesh(OldIce + "Meshes/Ice ribbon.asset"), Look(OldIce + "Ice.mat"), Look(OldIce + "Icicles.mat"));
            var ours = Piece("New", Mesh("Assets/TestField/Meshes/FrostIceTrack.asset"), Look("Assets/TestField/Materials/FrostIceTrack.mat"));
            var device = asOnQuest ? "Quest" : "PC";
            var water = Piece("Water", Mesh($"Assets/TestField/Meshes/FrostWater{device}.asset"), Look($"Assets/TestField/Materials/FrostWater{device}.mat"));
            var pieces = new[] { old, ours, water };
            var states = new[]
            {
                Make("no ice", HardAge), Make("old ice", HardAge, old), Make("new ice", HardAge, ours),
                Make("new ice melting, no water", MeltingAge, ours), Make("new ice melting with water", MeltingAge, ours, water)
            };
            var side = Vector3.Cross(Vector3.up, along);
            var views = new (string name, float metres, Vector3 eye, Vector3 at)[]
            {
                ("short piece, riding it", ShortLength, from + Vector3.up * EyeOverIce, from + along * 5f),
                ("full track, riding it", FullLength, from + Vector3.up * EyeOverIce, from + along * 5f),
                ("short piece, 10 m beside", ShortLength, from + along * 4f + side * Beside + Vector3.up * 0.4f, from + along * 4f),
                ("full track, 10 m beside", FullLength, from + along * 60f + side * Beside + Vector3.up * 0.4f, from + along * 60f)
            };
            State drawing = null;
            var commands = new CommandBuffer();
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
            int view = 0, frame = -1;
            EditorApplication.update += Step;

            void Step()
            {
                try
                {
                    if (++frame == 0) Aim(views[view]);
                    EditorApplication.QueuePlayerLoopUpdate();
                    foreach (var state in states)
                        if (frame > SettlingFrames && state.Timer.isValid && state.Timer.gpuSampleBlockCount > 0) state.Times.Add(state.Timer.gpuElapsedNanoseconds / 1e6);
                    if (frame < SettlingFrames + frames)
                    {
                        // Another first each frame, so none always follows the same one.
                        for (var turn = 0; turn < states.Length; turn++) Draw(states[(turn + frame) % states.Length], views[view], from, along);
                        return;
                    }
                    File.AppendAllLines(path, states.Select(state => Line(views[view].name, state, states[0])));
                    foreach (var state in states) state.Times.Clear();
                    frame = -1;
                    if (++view < views.Length) return;
                }
                catch (Exception fault)
                {
                    File.AppendAllText(path, fault + "\n");
                }
                EditorApplication.update -= Step;
                RenderPipelineManager.beginCameraRendering -= Begin;
                RenderPipelineManager.endCameraRendering -= End;
                foreach (var state in states) state.Timer.enabled = false;
                commands.Release();
                FrostTrials.LiftOff();
                foreach (var thing in made) UnityEngine.Object.DestroyImmediate(thing);
                if (asOnQuest) QualitySettings.SetQualityLevel(quality, true);
                ShaderUtil.allowAsyncCompilation = isAsync;
                File.AppendAllText(path, "END");
            }

            void Aim((string name, float metres, Vector3 eye, Vector3 at) wanted)
            {
                camera.transform.position = wanted.eye;
                camera.transform.LookAt(wanted.at);
            }

            void Draw(State state, (string name, float metres, Vector3 eye, Vector3 at) wanted, Vector3 start, Vector3 way)
            {
                FrostTrials.LayPlaces(start, way, wanted.metres, PlaceApart, state.Age, 0f);
                foreach (var piece in pieces) piece.SetActive(state.Shown.Contains(piece));
                drawing = state;
                camera.Render();
                drawing = null;
            }

            void Begin(ScriptableRenderContext context, Camera seen) => Mark(context, seen, true);
            void End(ScriptableRenderContext context, Camera seen) => Mark(context, seen, false);

            void Mark(ScriptableRenderContext context, Camera seen, bool isStart)
            {
                if (seen != camera || drawing == null) return;
                commands.Clear();
                if (isStart) commands.BeginSample(drawing.Sampler);
                else commands.EndSample(drawing.Sampler);
                context.ExecuteCommandBuffer(commands);
                context.Submit();
            }

            State Make(string name, float age, params GameObject[] shown)
            {
                var sampler = CustomSampler.Create($"Frost cost {name}", true);
                var timer = sampler.GetRecorder();
                timer.enabled = true;
                return new State { Name = name, Age = age, Shown = shown, Sampler = sampler, Timer = timer };
            }

            GameObject Piece(string name, Mesh mesh, params Material[] looks)
            {
                var piece = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
                piece.transform.SetParent(root.transform);
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = piece.AddComponent<MeshRenderer>();
                (renderer.sharedMaterials, renderer.shadowCastingMode) = (looks, ShadowCastingMode.Off);
                return piece;
            }

            Material Look(string asset)
            {
                var look = new Material(AssetDatabase.LoadAssetAtPath<Material>(asset));
                if (asOnQuest) look.EnableKeyword("SEEN_ON_QUEST");
                made.Add(look);
                return look;
            }
        }

        static Mesh Mesh(string asset) => AssetDatabase.LoadAssetAtPath<Mesh>(asset);

        // The fastest quarter's time and what it adds to the same view without ice, that same figure from the run's two halves apart, and the middle time.
        static string Line(string view, State state, State bare)
        {
            if (state.Times.Count == 0) return $"{view} | {state.Name} | no times read";
            var half = Mathf.Min(state.Times.Count, bare.Times.Count) / 2;
            var halves = new[] { 0, half }.Select(from => Quarter(state.Times.Skip(from).Take(half)) - Quarter(bare.Times.Skip(from).Take(half))).ToArray();
            var meshes = state.Shown.Select(piece => piece.GetComponent<MeshFilter>().sharedMesh).ToArray();
            var triangles = meshes.Sum(mesh => Enumerable.Range(0, mesh.subMeshCount).Sum(part => mesh.GetIndexCount(part))) / 3;
            return $"{view} | {state.Name} | {Quarter(state.Times):0.000} ms, {Quarter(state.Times) - Quarter(bare.Times):+0.000;-0.000}, halves {halves[0]:+0.000;-0.000} and {halves[1]:+0.000;-0.000}, middle {At(state.Times, 0.5f):0.000}, {state.Times.Count} frames | {meshes.Sum(mesh => mesh.subMeshCount)} draws, {triangles} triangles";
        }

        static double Quarter(IEnumerable<double> times) => At(times, 0.25f);

        static double At(IEnumerable<double> times, float share)
        {
            var sorted = times.OrderBy(time => time).ToArray();
            return sorted[(int)((sorted.Length - 1) * share)];
        }
    }
}
