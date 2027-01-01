using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // Steps the sound graphs share.
    public static class SoundGraphs
    {
        const float SlowestFrame = 0.004f;
        const string LastTake = "Last";

        public static GraphWriter Writer(string name) => new GraphWriter($"{ExperimentParts.GraphFolder}/{name}.asset");

        // Fitting again keeps the graph that is there.
        public static VariableDeclarations Attach(GameObject holder, ScriptGraphAsset graph) =>
            holder.GetComponents<ScriptMachine>().Any(machine => machine.nest.macro == graph) ? Variables.Object(holder) : ExperimentParts.Run(holder, graph);

        // Takes a graph off an object that runs another one from now on.
        public static void Detach(GameObject holder, string graphName)
        {
            foreach (var machine in holder.GetComponents<ScriptMachine>().Where(machine => machine.nest.macro != null && machine.nest.macro.name == graphName)) UnityEngine.Object.DestroyImmediate(machine);
        }

        public static void GiveTakes(VariableDeclarations variables, string name, params WorldSound[] sounds)
        {
            variables.Set(name, sounds.SelectMany(sound => sound.Takes()).ToList());
            variables.Set(name + LastTake, 0f);
        }

        // Any take but the last one, at a slightly different pitch each time.
        public static ControlOutput Play(GraphWriter writer, ControlOutput from, string source, string takes, object volume, float pitchSpread = 0.06f)
        {
            var count = writer.Add(new CountItems());
            writer.Feed(writer.Get(takes), count.collection);
            var onward = writer.Call(typeof(UnityEngine.Random), "Range", new[] { typeof(int), typeof(int) }, null, 1, count.count).result;
            var next = writer.Call(typeof(Mathf), "Repeat", new[] { typeof(float), typeof(float) }, null, writer.Plus(writer.Get(takes + LastTake), onward), count.count).result;
            var take = writer.Add(new GetListItem());
            writer.Feed(writer.Get(takes), take.list);
            writer.Feed(writer.Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, writer.Get(takes + LastTake)).result, take.index);
            return writer.InOrder(from, writer.Set(takes + LastTake, next),
                writer.Write(typeof(AudioSource), "pitch", writer.Get(source), AnyBetween(writer, 1f - pitchSpread, 1f + pitchSpread)),
                writer.Call(typeof(AudioSource), "PlayOneShot", new[] { typeof(AudioClip), typeof(float) }, writer.Get(source), take.item, volume));
        }

        public static ValueOutput AnyBetween(GraphWriter writer, float low, float high) =>
            writer.Call(typeof(UnityEngine.Random), "Range", new[] { typeof(float), typeof(float) }, null, low, high).result;

        public static ValueOutput Now(GraphWriter writer) => writer.Read(typeof(Time), "time");

        public static ValueOutput FrameSeconds(GraphWriter writer) =>
            writer.Call(typeof(Mathf), "Max", new[] { typeof(float), typeof(float) }, null, writer.Read(typeof(Time), "deltaTime"), SlowestFrame).result;

        // How fast something went since the last frame, and nothing when it was put somewhere else.
        public static ValueOutput PaceOf(GraphWriter writer, ValueOutput moved, float jumpMetres) => PaceOver(writer, moved, jumpMetres, FrameSeconds(writer));

        // Over longer than a frame for a copy another player moves: it goes in steps, so between two frames it stands still or leaps.
        public static ValueOutput PaceOver(GraphWriter writer, ValueOutput moved, object jumpMetres, ValueOutput seconds) =>
            writer.Choose(writer.IsMore(writer.Length(moved), jumpMetres), Vector3.zero, writer.Scaled(moved, writer.Over(1f, seconds)));

        public static ValueOutput Flat(GraphWriter writer, ValueOutput vector) =>
            writer.Call(typeof(Vector3), "ProjectOnPlane", new[] { typeof(Vector3), typeof(Vector3) }, null, vector, Vector3.up).result;

        public static ValueOutput Share(GraphWriter writer, float none, float whole, ValueOutput value) =>
            writer.Call(typeof(Mathf), "InverseLerp", new[] { typeof(float), typeof(float), typeof(float) }, null, none, whole, value).result;

        public static ValueOutput Mix(GraphWriter writer, float none, float whole, ValueOutput share) =>
            writer.Call(typeof(Mathf), "Lerp", new[] { typeof(float), typeof(float), typeof(float) }, null, none, whole, share).result;

        public static SetVariable Ease(GraphWriter writer, string name, ValueOutput wanted, float perSecond) =>
            writer.Set(name, writer.Call(typeof(Mathf), "MoveTowards", new[] { typeof(float), typeof(float), typeof(float) }, null,
                writer.Get(name), wanted, writer.Times(writer.Read(typeof(Time), "deltaTime"), perSecond)).result);

        public static SetMember Volume(GraphWriter writer, string source, ValueOutput volume) => writer.Write(typeof(AudioSource), "volume", writer.Get(source), volume);

        public static SetMember Pitch(GraphWriter writer, string source, ValueOutput pitch) => writer.Write(typeof(AudioSource), "pitch", writer.Get(source), pitch);

        public static ValueOutput TransformOf(GraphWriter writer, string component) => writer.Read(typeof(Component), "transform", writer.Get(component));
    }
}
