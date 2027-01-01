using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Tells the pool's water where props stand in it, so that waves break against them. Bodies and hands come from AltPlayPlayers.
    public static class PoolThings
    {
        const string RootName = "Things in the pool";
        // As many as THINGS in PoolShape.hlsl.
        const int Most = 4;
        const int Grabbable = 1 << 20;
        const float SecondsBetweenLooks = 0.2f;
        // A thin slab at the still water's surface: what lies on the bottom is not in the way of a wave.
        static readonly Vector3 Surface = new Vector3(-19f, -0.15f, 89f), HalfSlab = new Vector3(13.9f, 0.03f, 5.9f);

        [MenuItem("Tools/Test Field/Experiments/Refresh Things In The Pool")]
        public static void Refresh() => Graph();

        [MenuItem("Tools/Test Field/Experiments/Build Things In The Pool")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root => ExperimentParts.Run(root.gameObject, Graph()));

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/PoolThings.asset");
            var rests = writer.Call(typeof(Shader), "GetGlobalFloat", new[] { typeof(string) }, null, "_QWRest").result;
            var looks = writer.When(writer.Not(writer.IsMore(rests, 0.5f)));
            writer.Flow(Resting.Every(writer, SecondsBetweenLooks), looks.enter);
            var search = writer.Call(typeof(Physics), "OverlapBox", new[] { typeof(Vector3), typeof(Vector3), typeof(Quaternion), typeof(int), typeof(QueryTriggerInteraction) },
                null, Surface, HalfSlab, Quaternion.identity, Grabbable, QueryTriggerInteraction.Ignore);
            var count = writer.Add(new CountItems());
            writer.Feed(search.result, count.collection);
            var step = writer.InOrder(looks.ifTrue, search);
            for (var place = 0; place < Most; place++) step = Tell(writer, step, search.result, count.count, place);
            return writer.Save();
        }

        static ControlOutput Tell(GraphWriter writer, ControlOutput step, ValueOutput found, ValueOutput count, int place)
        {
            var there = writer.When(writer.IsMore(count, place + 0.5f));
            writer.Flow(step, there.enter);
            var item = writer.Add(new GetListItem());
            writer.Feed(found, item.list);
            writer.Feed(place, item.index);
            var bounds = writer.Read(typeof(Collider), "bounds", item.item);
            var middle = writer.Read(typeof(Bounds), "center", bounds);
            var spot = writer.Call(typeof(Vector4), ".ctor", new[] { typeof(float), typeof(float), typeof(float), typeof(float) }, null,
                writer.Read(typeof(Vector3), "x", middle), writer.Read(typeof(Vector3), "y", writer.Read(typeof(Bounds), "min", bounds)),
                writer.Read(typeof(Vector3), "z", middle), writer.Read(typeof(Vector3), "x", writer.Read(typeof(Bounds), "extents", bounds)));
            var next = writer.Add(new Sequence { outputCount = 1 });
            InvokeMember Say(object value) => writer.Call(typeof(Shader), "SetGlobalVector", new[] { typeof(string), typeof(Vector4) }, null, $"_QWThing{place}", value);
            InvokeMember standing = Say(spot.result), gone = Say(Vector4.zero);
            writer.Flow(there.ifTrue, standing.enter);
            writer.Flow(there.ifFalse, gone.enter);
            writer.Flow(standing.exit, next.enter);
            writer.Flow(gone.exit, next.enter);
            return next.multiOutputs[0];
        }
    }
}
