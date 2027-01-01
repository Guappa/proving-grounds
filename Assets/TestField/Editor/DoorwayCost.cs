using System;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Counts in Play mode what the Latchkey's open doorways add to a frame, from one spot with the same view each time: a line a state in `Temp`, END last.
    public static class DoorwayCost
    {
        const float LoadSeconds = 12f, SettleSeconds = 1f, Away = 3f, Aside = 2.7f;
        const int Frames = 60;
        static readonly string[] Counted = { "Batches Count", "SetPass Calls Count", "Draw Calls Count", "Triangles Count" };

        // `foot` is on the floor at a wall with room for two doorways side by side, `far` is where the second stands while only one is in view.
        public static void Start(string file, Vector3 foot, Vector3 outward, Vector3 far, Vector3 farOutward)
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("The world isn't running: press Play first.");
            var path = $"Temp/{file}.txt";
            File.WriteAllText(path, "");
            var recorders = Counted.Select(name => ProfilerRecorder.StartNew(ProfilerCategory.Render, name, Frames)).Append(ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", Frames)).ToArray();
            var states = new[] { "no doorway", "one in view, not linked", "one in view, open", "both in view, open", "both 14 m off" };
            var state = -1;
            var due = EditorApplication.timeSinceStartup + (PlaySteps.IsReady ? 0f : LoadSeconds);
            var firstFrame = 0;
            EditorApplication.update += Step;

            void Step()
            {
                EditorApplication.QueuePlayerLoopUpdate();
                try
                {
                    if (EditorApplication.isPlaying)
                    {
                        if (!PlaySteps.IsReady || EditorApplication.timeSinceStartup < due || Time.frameCount - firstFrame < Frames) return;
                        if (state >= 0) File.AppendAllText(path, Line(states[state], recorders));
                        if (++state < states.Length)
                        {
                            Set(state, foot, outward, far, farOutward);
                            due = EditorApplication.timeSinceStartup + SettleSeconds;
                            firstFrame = Time.frameCount;
                            return;
                        }
                    }
                }
                catch (Exception fault)
                {
                    File.AppendAllText(path, fault + "\n");
                }
                EditorApplication.update -= Step;
                foreach (var recorder in recorders) recorder.Dispose();
                File.AppendAllText(path, "END");
            }
        }

        static void Set(int state, Vector3 foot, Vector3 outward, Vector3 far, Vector3 farOutward)
        {
            var side = Vector3.Cross(Vector3.up, outward) * (Aside / 2f);
            LatchkeyTrials.Tell(0, state > 0 ? foot - side : (Vector3?)null, outward);
            var isTogether = state >= 3;
            LatchkeyTrials.Tell(1, state < 2 ? (Vector3?)null : isTogether ? foot + side : far, isTogether ? outward : farOutward);
            var away = state == 4 ? 14f : Away;
            PlaySteps.Teleport(foot + outward * away, -outward);
        }

        static string Line(string state, ProfilerRecorder[] recorders)
        {
            var middles = recorders.Select(recorder => recorder.ToArray().Select(sample => sample.Value).OrderBy(value => value).ElementAtOrDefault(recorder.Count / 2)).ToArray();
            return $"{state}: batches {middles[0]}, SetPass {middles[1]}, draw calls {middles[2]}, triangles {middles[3] / 1000}k, main thread {middles[4] / 1e6:0.0} ms\n";
        }
    }
}
