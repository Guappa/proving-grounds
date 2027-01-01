using System;
using System.IO;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Writes a Visual Scripting graph from code. Ids come from the graph's path, so writing it again changes nothing.
    public sealed class GraphWriter
    {
        readonly FlowGraph graph = new FlowGraph();
        readonly string path;
        int made;

        // Where the graph's next button goes on: all of them rise in one row of steps.
        internal ControlOutput WhilePressed { get; set; }

        public GraphWriter(string path) => this.path = path;

        public ScriptGraphAsset Save()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptGraphAsset>(path);
            if (asset == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                asset = ScriptableObject.CreateInstance<ScriptGraphAsset>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.graph = graph;
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        // For an event only this graph may hear, whatever else runs on its object.
        internal string OwnName(string name) => $"{Path.GetFileNameWithoutExtension(path)} {name} {made}";

        public T Add<T>(T unit) where T : Unit
        {
            unit.guid = NextId();
            graph.units.Add(unit);
            return unit;
        }

        public void Flow(ControlOutput source, ControlInput destination) =>
            graph.controlConnections.Add(new ControlConnection(source, destination) { guid = NextId() });

        // Some ports hold no value of their own, such as the first of a comparison: there a constant needs a node.
        public void Feed(object value, ValueInput destination)
        {
            if (value is ValueOutput output) graph.valueConnections.Add(new ValueConnection(output, destination) { guid = NextId() });
            else if (destination.hasDefaultValue && ValueInput.SupportsDefaultValue(destination.type)) destination.SetDefaultValue(value);
            else Feed(Add(new Literal(value.GetType(), value)).output, destination);
        }

        public ValueOutput Get(string name)
        {
            var unit = Add(new GetVariable { kind = VariableKind.Object });
            unit.name.SetDefaultValue(name);
            return unit.value;
        }

        // The same from another object's variables.
        public ValueOutput Get(string name, object owner)
        {
            var unit = Add(new GetVariable { kind = VariableKind.Object });
            unit.name.SetDefaultValue(name);
            Feed(owner, unit.@object);
            return unit.value;
        }

        public SetVariable Set(string name, object value)
        {
            var unit = Add(new SetVariable { kind = VariableKind.Object });
            unit.name.SetDefaultValue(name);
            Feed(value, unit.input);
            return unit;
        }

        // The same on another object's variables.
        public SetVariable Set(string name, object value, object owner)
        {
            var unit = Set(name, value);
            Feed(owner, unit.@object);
            return unit;
        }

        // A null target means the component on the graph's own object.
        public InvokeMember Call(Type type, string name, Type[] parameters, object target, params object[] arguments)
        {
            var unit = Add(new InvokeMember(new Member(type, name, parameters)));
            if (target != null) Feed(target, unit.target);
            for (var index = 0; index < arguments.Length; index++) Feed(arguments[index], unit.inputParameters[index]);
            return unit;
        }

        public ValueOutput Read(Type type, string name, object target = null)
        {
            var unit = Add(new GetMember(new Member(type, name)));
            if (target != null) Feed(target, unit.target);
            return unit.value;
        }

        public SetMember Write(Type type, string name, object target, object value)
        {
            var unit = Add(new SetMember(new Member(type, name)));
            if (target != null) Feed(target, unit.target);
            Feed(value, unit.input);
            return unit;
        }

        public If When(ValueOutput condition)
        {
            var unit = Add(new If());
            Feed(condition, unit.condition);
            return unit;
        }

        // Goes on only while the thing still exists.
        public ControlOutput WhenThere(ControlOutput from, ValueOutput thing)
        {
            var unit = Add(new NullCheck());
            Feed(thing, unit.input);
            Flow(from, unit.enter);
            return unit.ifNotNull;
        }

        public ValueOutput Choose(ValueOutput condition, object yes, object no)
        {
            var unit = Add(new SelectUnit());
            Feed(condition, unit.condition);
            Feed(yes, unit.ifTrue);
            Feed(no, unit.ifFalse);
            return unit.selection;
        }

        public ValueOutput Subtract(object from, object amount)
        {
            var unit = Add(new ScalarSubtract());
            Feed(from, unit.minuend);
            Feed(amount, unit.subtrahend);
            return unit.difference;
        }

        public ValueOutput Times(object value, float factor)
        {
            var unit = Add(new ScalarMultiply());
            Feed(value, unit.a);
            Feed(factor, unit.b);
            return unit.product;
        }

        public ValueOutput Plus(object first, object second)
        {
            var unit = Add(new ScalarSum { inputCount = 2 });
            Feed(first, unit.multiInputs[0]);
            Feed(second, unit.multiInputs[1]);
            return unit.sum;
        }

        public ValueOutput Product(object first, object second)
        {
            var unit = Add(new ScalarMultiply());
            Feed(first, unit.a);
            Feed(second, unit.b);
            return unit.product;
        }

        public ValueOutput Over(object amount, object share)
        {
            var unit = Add(new ScalarDivide());
            Feed(amount, unit.dividend);
            Feed(share, unit.divisor);
            return unit.quotient;
        }

        public ValueOutput IsMore(object value, object than)
        {
            var unit = Add(new Greater());
            Feed(value, unit.a);
            Feed(than, unit.b);
            return unit.comparison;
        }

        public ValueOutput Both(ValueOutput first, ValueOutput second)
        {
            var unit = Add(new And());
            Feed(first, unit.a);
            Feed(second, unit.b);
            return unit.result;
        }

        public ValueOutput Not(ValueOutput value)
        {
            var unit = Add(new Negate());
            Feed(value, unit.input);
            return unit.output;
        }

        public ValueOutput Either(ValueOutput first, ValueOutput second) => Not(Both(Not(first), Not(second)));

        public ValueOutput Dot(object first, object second) =>
            Call(typeof(Vector3), "Dot", new[] { typeof(Vector3), typeof(Vector3) }, null, first, second).result;

        public ValueOutput Sum(params object[] vectors)
        {
            var unit = Add(new Vector3Sum { inputCount = vectors.Length });
            for (var index = 0; index < vectors.Length; index++) Feed(vectors[index], unit.multiInputs[index]);
            return unit.sum;
        }

        // Has to be entered before its answers are read: `result` for whether it hit, `outputParameters[2]` for what.
        public InvokeMember RayDown(ValueOutput from, float reach, int layers) => Ray(from, Vector3.down, reach, layers);

        public InvokeMember Ray(ValueOutput from, object way, object reach, int layers)
        {
            var ray = Add(new InvokeMember(new Member(typeof(Physics), "Raycast",
                new[] { typeof(Vector3), typeof(Vector3), typeof(RaycastHit).MakeByRefType(), typeof(float), typeof(int), typeof(QueryTriggerInteraction) })));
            Feed(from, ray.inputParameters[0]);
            Feed(way, ray.inputParameters[1]);
            Feed(reach, ray.inputParameters[3]);
            Feed(layers, ray.inputParameters[4]);
            Feed(QueryTriggerInteraction.Ignore, ray.inputParameters[5]);
            return ray;
        }

        // A direction or speed made longer or shorter.
        public ValueOutput Scaled(object vector, object factor) =>
            Call(typeof(Vector3), "LerpUnclamped", new[] { typeof(Vector3), typeof(Vector3), typeof(float) }, null, Vector3.zero, vector, factor).result;

        public ValueOutput Less(object vector, object amount)
        {
            var unit = Add(new Vector3Subtract());
            Feed(vector, unit.minuend);
            Feed(amount, unit.subtrahend);
            return unit.difference;
        }

        public ValueOutput Length(ValueOutput vector) => Read(typeof(Vector3), "magnitude", vector);

        // Whole numbers, as a device's language may write a fraction with a comma.
        public ValueOutput Reading(string before, ValueOutput number, string after)
        {
            var whole = Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, number).result;
            var digits = Call(typeof(int), "ToString", new Type[0], whole).result;
            return Call(typeof(string), "Concat", new[] { typeof(string), typeof(string), typeof(string) }, null, before, digits, after).result;
        }

        // 13.94 reads as "13.9", put together from whole numbers for the same reason.
        public ValueOutput OneDecimal(ValueOutput number, string after)
        {
            var tenths = Call(typeof(Mathf), "Round", new[] { typeof(float) }, null, Times(number, 10f)).result;
            var whole = Call(typeof(Mathf), "Floor", new[] { typeof(float) }, null, Over(tenths, 10f)).result;
            var rest = Call(typeof(Mathf), "Repeat", new[] { typeof(float), typeof(float) }, null, tenths, 10f).result;
            return Call(typeof(string), "Concat", new[] { typeof(string), typeof(string) }, null, Reading("", whole, "."), Reading("", rest, after)).result;
        }

        // A variable held by another object's graph.
        public ValueOutput GetFrom(object holder, string name)
        {
            var unit = Add(new GetVariable { kind = VariableKind.Object });
            unit.name.SetDefaultValue(name);
            Feed(holder, unit.@object);
            return unit.value;
        }

        public ValueOutput IsSame(object value, object wanted)
        {
            var unit = Add(new Equal());
            Feed(value, unit.a);
            Feed(wanted, unit.b);
            return unit.comparison;
        }

        // Any of Mathf's functions that take fractions alone.
        public ValueOutput Maths(string function, params object[] numbers) =>
            Call(typeof(Mathf), function, Array.ConvertAll(numbers, _ => typeof(float)), null, numbers).result;

        public ValueOutput Item(ValueOutput list, object index)
        {
            var unit = Add(new GetListItem());
            Feed(list, unit.list);
            Feed(index, unit.index);
            return unit.item;
        }

        // The place after `at` in a list, and the first after the last.
        public ValueOutput PlaceAfter(string at, string list)
        {
            var count = Add(new CountItems());
            Feed(Get(list), count.collection);
            return Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, Maths("Repeat", Plus(Get(at), 1f), count.count)).result;
        }

        public SetListItem SetItem(ValueOutput list, object index, object value)
        {
            var unit = Add(new SetListItem());
            Feed(list, unit.list);
            Feed(index, unit.index);
            Feed(value, unit.item);
            return unit;
        }

        // Runs the steps one after the other, each through its first way in and out.
        public ControlOutput InOrder(ControlOutput from, params Unit[] steps)
        {
            foreach (var step in steps)
            {
                Flow(from, step.controlInputs[0]);
                from = step.controlOutputs[0];
            }
            return from;
        }

        Guid NextId()
        {
            using (var digest = System.Security.Cryptography.MD5.Create())
                return new Guid(digest.ComputeHash(System.Text.Encoding.UTF8.GetBytes($"{path}:{made++}")));
        }
    }
}
