using System;
using System.Linq;
using System.Reflection;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TestField.Building
{
    // A graph with nothing to do rests: it looks a few times a second and runs every frame only while it is busy or its player is near.
    // At rest it has no frames at all: it waits in a coroutine, as even one comparison a frame adds up over a world's graphs.
    // It keeps hearing its events, so a late joiner, a teleport or a view through a doorway finds everything right within one look.
    public static class Resting
    {
        const string AwakeUntil = "awakeUntil", WakeCall = "wake", FramesName = "frames", Step = " step", BeatsUntil = " beatsUntil";
        internal const string PressedUntil = "pressedUntil";
        const float LooksEvery = 0.25f;
        // Long enough for every door, lid and sound to end what it began.
        const float StaysAwake = 6f;
        // All graphs look for the first time as the world loads, the heaviest moment there is, so that look buys only the time to settle.
        const float SettlesWithin = 1f;
        // A loop that an error or a switched-off object broke off counts as gone after this long.
        const float BeatLasts = 1f;
        static readonly string[] Numbers = { AwakeUntil, PressedUntil, Homecoming.TakesUntil, WreckingBall.StandOffUntil };

        // Awake while the player is within `nearMetres` of `from`, the graph's own place when null, or `atLook` holds. What can't wait for a look calls `Wake`.
        public static ControlOutput Frames(GraphWriter writer, float nearMetres = 0f, ValueOutput atLook = null, object from = null)
        {
            return FramesAfter(writer, Looks(writer, nearMetres, atLook, from));
        }

        // The same for a graph another one watches: it never looks itself, and only `Wake` wakes it.
        internal static ControlOutput FramesOnceWoken(GraphWriter writer) => FramesAfter(writer, Woken(writer));

        static ControlOutput FramesAfter(GraphWriter writer, ControlOutput awake)
        {
            writer.Flow(awake, Begin(writer, FramesName).enter);
            return FramesWhile(writer, FramesName, IsAwake(writer));
        }

        // The same for a graph that runs on another beat, such as the physics steps: there it costs one comparison a beat.
        internal static ControlOutput Ticks(GraphWriter writer, ControlOutput beat, float nearMetres = 0f, ValueOutput atLook = null, object from = null)
        {
            Looks(writer, nearMetres, atLook, from);
            return TicksToo(writer, beat);
        }

        // A second beat of a graph that has its looks already.
        internal static ControlOutput TicksToo(GraphWriter writer, ControlOutput beat)
        {
            var runs = writer.When(IsAwake(writer));
            writer.Flow(beat, runs.enter);
            return runs.ifTrue;
        }

        static ValueOutput IsAwake(GraphWriter writer) => writer.IsMore(writer.Get(AwakeUntil), SoundGraphs.Now(writer));

        static ControlOutput Looks(GraphWriter writer, float nearMetres, ValueOutput atLook, object from)
        {
            var now = SoundGraphs.Now(writer);
            var isFirst = writer.IsMore(0.001f, writer.Get(AwakeUntil));
            var wakes = isFirst;
            if (atLook != null) wakes = writer.Either(wakes, atLook);
            if (nearMetres > 0f)
                wakes = writer.Either(wakes, writer.IsMore(nearMetres, writer.Length(writer.Less(CourseGates.Head(writer), from ?? writer.Read(typeof(Transform), "position")))));
            var stays = writer.When(wakes);
            writer.Flow(Every(writer, LooksEvery), stays.enter);
            var looked = writer.InOrder(stays.ifTrue, writer.Set(AwakeUntil, writer.Plus(now, writer.Choose(isFirst, SettlesWithin, StaysAwake))));
            return Joined(writer, looked, Woken(writer));
        }

        static ControlOutput Woken(GraphWriter writer) => writer.InOrder(Heard(writer, WakeCall), writer.Set(AwakeUntil, writer.Plus(SoundGraphs.Now(writer), StaysAwake)));

        // For an event that can't wait for the next look. `owner` is the object whose graph wakes, this one's own when null.
        internal static TriggerCustomEvent Wake(GraphWriter writer, ValueOutput owner = null) => Begin(writer, WakeCall, owner);

        // Every frame from `Begin` until `goesOn` fails, and none in between.
        internal static ControlOutput FramesWhile(GraphWriter writer, string name, ValueOutput goesOn)
        {
            var now = SoundGraphs.Now(writer);
            var isNew = writer.When(writer.IsMore(now, writer.Get(name + BeatsUntil)));
            writer.Flow(Heard(writer, name, true), isNew.enter);
            SetVariable Beats(object until) => writer.Set(name + BeatsUntil, until);
            var loop = writer.Add(new While());
            writer.Feed(goesOn, loop.condition);
            writer.Flow(writer.InOrder(isNew.ifTrue, Beats(writer.Plus(now, BeatLasts))), loop.enter);
            // Asked again, as it can fail while the loop waits.
            var stillGoesOn = writer.When(goesOn);
            writer.Flow(writer.InOrder(Wait(writer, loop.body, 0f), Beats(writer.Plus(now, BeatLasts))), stillGoesOn.enter);
            writer.Flow(stillGoesOn.ifTrue, Begin(writer, name + Step).enter);
            writer.InOrder(loop.exit, Beats(-1f));
            return Heard(writer, name + Step);
        }

        internal static TriggerCustomEvent Begin(GraphWriter writer, string name, ValueOutput owner = null)
        {
            var call = writer.Add(new TriggerCustomEvent());
            writer.Feed(name, call.name);
            if (owner != null) writer.Feed(owner, call.target);
            return call;
        }

        internal static ControlOutput Heard(GraphWriter writer, string name, bool waits = false)
        {
            var heard = writer.Add(new CustomEvent { coroutine = waits });
            writer.Feed(name, heard.name);
            return heard.trigger;
        }

        // For a graph that only looks at something now and then: it waits in between, so its frames cost nothing. The first wait is any part of one, so copies don't all look in the same frame.
        public static ControlOutput Every(GraphWriter writer, float seconds)
        {
            var loop = writer.Add(new While());
            writer.Feed(true, loop.condition);
            writer.Flow(Wait(writer, writer.Add(new OnEnable { coroutine = true }).trigger, SoundGraphs.AnyBetween(writer, 0f, seconds)), loop.enter);
            var look = writer.OwnName("look");
            // A flow of its own, as every step inside a coroutine costs several times one outside.
            writer.Flow(Wait(writer, loop.body, seconds), Begin(writer, look).enter);
            return Heard(writer, look);
        }

        internal static ControlOutput Wait(GraphWriter writer, ControlOutput from, object seconds)
        {
            var wait = writer.Add(new WaitForSecondsUnit());
            writer.Feed(seconds, wait.seconds);
            writer.Flow(from, wait.enter);
            return wait.exit;
        }

        public static ControlOutput Joined(GraphWriter writer, params ControlOutput[] ways)
        {
            var onward = writer.Add(new Sequence { outputCount = 1 });
            foreach (var way in ways) writer.Flow(way, onward.enter);
            return onward.multiOutputs[0];
        }

        // In the app a graph that touches a variable nobody declared stops with an error.
        public static void Declare(VariableDeclarations variables, ScriptGraphAsset graph)
        {
            foreach (var name in Kept(graph).Where(name => !variables.IsDefined(name))) variables.Set(name, 0f);
        }

        [MenuItem("Tools/Test Field/Experiments/Declare Resting Variables")]
        public static void DeclareAll()
        {
            var machines = UnityEngine.Object.FindObjectsByType<ScriptMachine>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(machine => machine.nest.macro != null).ToArray();
            var twice = machines.GroupBy(machine => machine.gameObject).FirstOrDefault(group => group.SelectMany(machine => Kept(machine.nest.macro)).GroupBy(name => name).Any(name => name.Count() > 1));
            if (twice != null) throw new InvalidOperationException($"'{twice.Key.name}' runs two resting graphs, which would share one rest. Give one of them an object of its own.");
            foreach (var machine in machines.Where(machine => Kept(machine.nest.macro).Any()))
            {
                Declare(Variables.Object(machine.gameObject), machine.nest.macro);
                EditorUtility.SetDirty(machine.GetComponent<Variables>());
                EditorSceneManager.MarkSceneDirty(machine.gameObject.scene);
            }
        }

        // Every graph here comes from a method without arguments that returns it, so a new room's graphs are found too.
        [MenuItem("Tools/Test Field/Experiments/Write Resting Graphs Again")]
        public static void WriteAll()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before writing graphs: the running ones would break off.");
            var written = typeof(Resting).Assembly.GetTypes().Where(type => type.Namespace == typeof(Resting).Namespace)
                .SelectMany(type => type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                .Where(method => method.ReturnType == typeof(ScriptGraphAsset) && method.GetParameters().Length == 0 && !method.ContainsGenericParameters)
                .Select(method => (ScriptGraphAsset)method.Invoke(null, null)).ToArray();
            DeclareAll();
            var missed = AssetDatabase.FindAssets("t:ScriptGraphAsset", new[] { ExperimentParts.GraphFolder }).Select(id => AssetDatabase.LoadAssetAtPath<ScriptGraphAsset>(AssetDatabase.GUIDToAssetPath(id)))
                .Where(graph => Rests(graph) && !written.Contains(graph)).Select(graph => graph.name).ToArray();
            Debug.Log($"Graphs: {written.Length} written, {written.Count(graph => Rests(graph))} of them rest." +
                (missed.Length == 0 ? "" : $" Not written, as no method without arguments makes them: {string.Join(", ", missed)}. Run their own Refresh command."));
        }

        static bool Rests(ScriptGraphAsset graph) => Kept(graph).Contains(AwakeUntil);

        static string[] Kept(ScriptGraphAsset graph) => graph.graph.units.OfType<UnifiedVariableUnit>().Where(unit => unit.defaultValues.ContainsKey("name"))
            .Select(unit => (string)unit.defaultValues["name"]).Where(name => Numbers.Contains(name) || name.EndsWith(BeatsUntil)).Distinct().ToArray();
    }
}
