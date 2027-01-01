using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TestField.Building
{
    // Walks and runs through the Latchkey's doorways in Play mode and measures the speed on both sides: one line a trip in `Temp`, END last.
    public static class DoorwayTrials
    {
        const float StartsAt = 3f, GivesUpAfter = 5f, WalksOn = 0.6f, SpeedWindow = 0.1f, Settle = 0.7f, LoadSeconds = 12f, JumpLength = 1f, TouchesWithin = 0.6f, Skin = 0.02f, FloorTop = 0.05f;

        static Transform Head => Camera.main.transform;

        // `approach` is the angle to the straight way in, `sideways` how far off the middle the head crosses; `picture` also saves what the player sees just before and just after.
        public static void Start(string file, float[] approaches, float[] sideways, bool[] running, bool picture)
        {
            var path = Prepare(file);
            File.WriteAllText(path + ".track", "");
            Run(path, Trips(path, file, approaches, sideways, running, picture));
        }

        // Lets key presses reach the game view without focus, and starts the file the lines go to.
        internal static string Prepare(string file)
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("The world isn't running: press Play first.");
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            if (!Keyboard.current.enabled) throw new InvalidOperationException("Unity switched the keyboard off when the editor lost focus. It now ignores focus: stop Play and press it again.");
            var path = $"Temp/{file}.txt";
            File.WriteAllText(path, "");
            return path;
        }

        // Makes the trips one after the other. A trip hands back the seconds to wait before its next step.
        internal static void Run(string path, IEnumerator<IEnumerator> trips)
        {
            // The player is put on the spawn once more as the world gets ready.
            var until = EditorApplication.timeSinceStartup + (PlaySteps.IsReady ? 0d : LoadSeconds);
            // Asked for once: a trial that loads another page leaves the world short of ready for good.
            var hasBeenReady = false;
            IEnumerator trip = null;
            EditorApplication.CallbackFunction step = null;
            step = () =>
            {
                EditorApplication.QueuePlayerLoopUpdate();
                hasBeenReady |= PlaySteps.IsReady;
                if (EditorApplication.isPlaying && (!hasBeenReady || EditorApplication.timeSinceStartup < until)) return;
                try
                {
                    if (EditorApplication.isPlaying)
                    {
                        if (trip != null && trip.MoveNext())
                        {
                            until = EditorApplication.timeSinceStartup + Convert.ToDouble(trip.Current ?? 0f);
                            return;
                        }
                        if (trips.MoveNext())
                        {
                            trip = trips.Current;
                            return;
                        }
                    }
                }
                catch (Exception fault)
                {
                    File.AppendAllText(path, fault + "\n");
                }
                EditorApplication.update -= step;
                File.AppendAllText(path, "END");
            };
            EditorApplication.update += step;
        }

        static IEnumerator<IEnumerator> Trips(string path, string file, float[] approaches, float[] sideways, bool[] running, bool picture)
        {
            var doorways = GameObject.Find("Latchkey").GetComponentsInChildren<BSTeleporter>();
            foreach (var doorway in doorways)
                foreach (var approach in approaches)
                    foreach (var aside in sideways)
                        foreach (var isRunning in running)
                            yield return Trip(path, picture ? $"{file}-{doorway.name.Split(' ').Last()}-{approach:0}{(isRunning ? "-run" : "")}" : null, doorway, approach, aside, isRunning);
        }

        static IEnumerator Trip(string path, string picture, BSTeleporter doorway, float approach, float sideways, bool isRunning)
        {
            var into = Quaternion.Euler(0f, approach, 0f) * doorway.transform.forward;
            var exit = doorway.LinkedPortal.transform;
            Keys();
            var start = doorway.transform.position - into * StartsAt + doorway.transform.right * sideways;
            PlaySteps.Teleport(start, into);
            yield return Settle;
            var track = new List<(float time, Vector3 head)>();
            var pressed = Time.time;
            var throughAt = -1;
            var isPictured = false;
            var touched = new HashSet<string>();
            Keys(isRunning ? new[] { Key.W, Key.LeftShift } : new[] { Key.W });
            var lastFrame = -1;
            while (Time.time - pressed < GivesUpAfter && (throughAt < 0 || Time.time - track[throughAt].time < WalksOn))
            {
                if (Time.frameCount != lastFrame)
                {
                    lastFrame = Time.frameCount;
                    track.Add((Time.time, Head.position));
                    if (Mathf.Min(Mathf.Abs(Depth(doorway.transform)), Mathf.Abs(Depth(exit))) < TouchesWithin) touched.UnionWith(Touching());
                    if (throughAt < 0 && track.Count > 1 && Vector3.Distance(track[^1].head, track[^2].head) > JumpLength)
                    {
                        throughAt = track.Count - 1;
                        if (picture != null) ScreenCapture.CaptureScreenshot($"Temp/{picture}-after.png");
                    }
                    else if (picture != null && !isPictured && throughAt < 0 && Depth(doorway.transform) > -0.9f)
                    {
                        ScreenCapture.CaptureScreenshot($"Temp/{picture}-before.png");
                        isPictured = true;
                    }
                }
                yield return 0f;
            }
            Keys();
            File.AppendAllText(path + ".track", $"{doorway.name} {approach:0} {isRunning} {throughAt}\n" + string.Concat(track.Select(at => $"{at.time:0.0000} {at.head.x:0.0000} {at.head.y:0.0000} {at.head.z:0.0000}\n")));
            var label = $"{doorway.name} | {approach:0} deg | {sideways:0.00} m aside | {(isRunning ? "run" : "walk")} | {(track.Count - 1) / (track[^1].time - track[0].time):0} fps | ";
            if (throughAt < 0)
            {
                File.AppendAllText(path, label + $"FAIL never went through, stopped {-Depth(doorway.transform):0.00} m in front\n");
                yield break;
            }
            var before = Speed(track.Take(throughAt).ToList(), true);
            var after = Speed(track.Skip(throughAt).ToList(), false);
            var turned = Vector3.Angle(Quaternion.Euler(0f, approach, 0f) * -exit.forward, Flat(Head.forward));
            var isKept = Mathf.Abs(after - before) <= 0.1f * before;
            File.AppendAllText(path, label + $"{(isKept && turned < 3f ? "ok" : "FAIL")} speed {before:0.00} to {after:0.00}, crossed {Depth(doorway.transform, track[throughAt - 1].head):0.000} m, "
                + $"faces {turned:0.0} deg off, head height {track[throughAt - 1].head.y - doorway.transform.position.y:0.00} to {track[throughAt].head.y - exit.position.y:0.00}, ended {-Depth(exit):0.00} m out, touched {string.Join(", ", touched)}\n");
        }

        // What the player's body rubs against, the floor aside.
        static IEnumerable<string> Touching() =>
            from own in Head.root.GetComponentsInChildren<Collider>()
            where own.enabled && !own.isTrigger
            from other in Physics.OverlapBox(own.bounds.center, own.bounds.extents + Vector3.one * Skin, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
            where !other.transform.IsChildOf(Head.root) && other.bounds.max.y > FloorTop && !Physics.GetIgnoreLayerCollision(own.gameObject.layer, other.gameObject.layer)
            select $"{own.name}+{other.transform.parent?.name}/{other.name}";

        static float Depth(Transform doorway) => Depth(doorway, Head.position);

        internal static float Depth(Transform doorway, Vector3 head) => Vector3.Dot(doorway.forward, head - doorway.position);

        static float Speed(List<(float time, Vector3 head)> track, bool atEnd)
        {
            var edge = atEnd ? track[^1] : track[0];
            var other = atEnd ? track.Last(at => edge.time - at.time >= SpeedWindow) : track.First(at => at.time - edge.time >= SpeedWindow);
            return Flat(edge.head - other.head).magnitude / Mathf.Abs(edge.time - other.time);
        }

        static Vector3 Flat(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up);

        internal static void Keys(params Key[] held) => WatcherTrials.Keys(held);
    }
}
