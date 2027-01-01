using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // What the world's graphs cost each frame where the player stands in Play mode: every kind of graph is switched off and on in turn.
    // Another editor at work, or a build, moves the numbers by more than most graphs cost.
    public static class FrameCost
    {
        const string Result = "Temp/frame-cost.txt", EventsOnly = "(events only)", Borrowed = "(AltPlay)", Everything = "(all graphs)";
        // A graph switched on again hears the whole space state once more, and a game sets itself up from it.
        public const int SettlingFrames = 60;
        const int CountedFrames = 40, Turns = 3;
        // Long enough for one graph alone to come to rest again, up to 2 s after it heard the state.
        const int SettlingAlone = 200;
        static readonly string[] Timers = { "PlayerLoop", "BehaviourUpdate", "FixedBehaviourUpdate" };

        [MenuItem("Tools/Test Field/Measure Frame Cost")]
        public static void Measure() => Measure("", SettlingFrames);

        // One kind alone, so nothing else stops meanwhile. Give SettlingFrames for a graph that is busy: off for longer, it lets go of what it holds.
        public static void Measure(string only, int settling = SettlingAlone)
        {
            if (!PlaySteps.IsReady) throw new InvalidOperationException("The world isn't running: press Play, wait until it is ready and stand where you want to measure.");
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var timers = Timers.Select(name => new ProfilerRecorder(handles.First(handle => ProfilerRecorderHandle.GetDescription(handle).Name == name), 1, ProfilerRecorderOptions.Default | ProfilerRecorderOptions.StartImmediately)).ToArray();
            var machines = UnityEngine.Object.FindObjectsByType<ScriptMachine>(FindObjectsSortMode.None).Where(machine => machine.isActiveAndEnabled && machine.nest.macro != null).ToArray();
            var kinds = machines.GroupBy(Kind).Select(kind => (Name: $"{kind.Key} x{kind.Count()}", Graphs: kind.ToArray())).Prepend((Name: Everything, Graphs: machines)).Where(kind => kind.Name.StartsWith(only)).ToArray();
            var saved = kinds.Select(_ => new double[Timers.Length]).ToArray();
            var sums = new double[Timers.Length];
            var whole = 0d;
            int kindNow = 0, turn = 0, frames = 0, last = Time.frameCount;
            var isOff = false;
            File.WriteAllText(Result, "still running");
            EditorApplication.update += Step;

            void Step()
            {
                if (!EditorApplication.isPlaying)
                {
                    Finish("Play mode stopped before the end.");
                    return;
                }
                EditorApplication.QueuePlayerLoopUpdate();
                if (Time.frameCount == last) return;
                last = Time.frameCount;
                if (++frames <= settling) return;
                for (var timer = 0; timer < timers.Length; timer++) sums[timer] += timers[timer].LastValue / 1e6 / CountedFrames;
                if (frames < settling + CountedFrames) return;

                for (var timer = 0; timer < timers.Length; timer++) saved[kindNow][timer] += (isOff ? -sums[timer] : sums[timer]) / Turns;
                if (!isOff) whole += sums[0] / (Turns * kinds.Length);
                Array.Clear(sums, 0, sums.Length);
                frames = 0;
                isOff = !isOff;
                foreach (var graph in kinds[kindNow].Graphs.Where(graph => graph != null))
                {
                    // A graph's waits outlive its switching off, and switching it on starts them once more.
                    if (isOff) graph.StopAllCoroutines();
                    graph.enabled = !isOff;
                }
                if (isOff || ++kindNow < kinds.Length) return;
                kindNow = 0;
                if (++turn == Turns) Finish($"The player loop takes {whole:0.00} ms. Switched off, each kind of graph saves:");
            }

            void Finish(string head)
            {
                EditorApplication.update -= Step;
                foreach (var timer in timers) timer.Dispose();
                File.WriteAllLines(Result, kinds.Select((kind, index) => (kind.Name, Cost: saved[index])).OrderByDescending(kind => kind.Cost[1] + kind.Cost[2])
                    .Select(kind => $"{kind.Cost[1] + kind.Cost[2]:0.00} ms  {kind.Name}  (frames {kind.Cost[1]:0.00}, physics steps {kind.Cost[2]:0.00}, whole loop {kind.Cost[0]:0.00})").Prepend(head).Append("END"));
                Debug.Log($"Frame cost: {head} See {Result}.");
            }
        }

        static string Kind(ScriptMachine machine)
        {
            if (!machine.nest.macro.graph.units.Any(unit => unit is Update || unit is FixedUpdate || unit is LateUpdate)) return EventsOnly;
            return AssetDatabase.GetAssetPath(machine.nest.macro).Contains("AltPlay") ? Borrowed : machine.nest.macro.name;
        }
    }
}
