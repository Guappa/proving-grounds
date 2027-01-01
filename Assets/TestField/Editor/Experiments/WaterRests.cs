using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // The pool's water stands still while this player is far away: then nothing has to tell it where hands and bodies are.
    public static class WaterRests
    {
        const string RootName = "Water rests", PoolName = "AltPlayPool", PlayersName = "AltPlayPlayers";
        const string Listeners = "listeners", Listen = "listen", Fars = "fars";
        const float SecondsBetweenLooks = 0.25f;
        // Past the farthest place at which the graph "Sea level here" still lets the water move, so its last word is always that it rests.
        const float NearMetres = 52f;
        // The water has to hear that the player is far before anything stops telling it.
        const float FarLooks = 3f;
        static readonly Vector3 Middle = new Vector3(-19f, 0f, 89f);

        [MenuItem("Tools/Test Field/Experiments/Build Water Rests")]
        public static void Build()
        {
            var listeners = Machines(PoolName).Concat(Machines(PlayersName).Where(TellsOfTouch)).ToList();
            ExperimentParts.BuildOnce(RootName, root =>
            {
                var variables = ExperimentParts.Run(root.gameObject, Graph());
                variables.Set(Listeners, listeners);
                variables.Set(Listen, true);
                variables.Set(Fars, 0f);
            });
        }

        static IEnumerable<ScriptMachine> Machines(string rootName)
        {
            var root = GameObject.Find(rootName);
            if (root == null) throw new InvalidOperationException($"No {rootName} in the open scene: open TestField.unity first.");
            return root.GetComponentsInChildren<ScriptMachine>(true);
        }

        static bool TellsOfTouch(ScriptMachine machine)
        {
            var name = machine.nest.macro.name;
            return name.StartsWith("Touch_") || name.StartsWith("Shared hand") || name == "Players";
        }

        static ScriptGraphAsset Graph()
        {
            var writer = SoundGraphs.Writer("WaterRests");
            var isNear = writer.IsMore(NearMetres, writer.Length(writer.Less(CourseGates.Head(writer), Middle)));
            var wanted = writer.IsMore(FarLooks, writer.Get(Fars));
            var changes = writer.When(writer.Not(writer.IsSame(wanted, writer.Get(Listen))));
            writer.Flow(writer.InOrder(Resting.Every(writer, SecondsBetweenLooks), writer.Set(Fars, writer.Choose(isNear, 0f, writer.Plus(writer.Get(Fars), 1f)))), changes.enter);
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get(Listeners), each.collection);
            writer.Flow(writer.InOrder(changes.ifTrue, writer.Set(Listen, wanted)), each.enter);
            writer.InOrder(writer.WhenThere(each.body, each.currentItem), writer.Write(typeof(ScriptMachine), "enabled", each.currentItem, writer.Get(Listen)));
            return writer.Save();
        }
    }
}
