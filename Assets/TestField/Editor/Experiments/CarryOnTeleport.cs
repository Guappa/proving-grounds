using System;
using System.Linq;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // A graph that keeps held things in the hands however the player is teleported. It reads the player's own hands alone, so one object with it serves a whole world.
    public static class CarryOnTeleport
    {
        const string RootName = "CarryOnTeleport";
        internal const string Hand = "Hand";
        const float ArmsReach = 1.3f;
        const int HandLayer = 24;
        // Empty hands are looked at this often: less than it takes to pick a thing up and walk off with it.
        const float LooksEvery = 0.1f;

        static readonly (string name, string tag)[] Hands = { ("left", "BSLocalCharacterLeftHand"), ("right", "BSLocalCharacterRightHand") };

        // Run it again after changing the graph.
        [MenuItem("Tools/Test Field/Fit Carry On Teleport")]
        public static void Fit()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before fitting what is carried along: changes made while playing are thrown away.");
            var scene = SceneManager.GetActiveScene();
            Declare(SoundGraphs.Attach(Root(), Graph()));
            EditorSceneManager.MarkSceneDirty(scene);
        }

        internal static GameObject Root()
        {
            var root = GameObject.Find(RootName);
            return root != null ? root : new GameObject(RootName);
        }

        static void Declare(VariableDeclarations declarations)
        {
            foreach (var (name, _) in Hands)
            {
                foreach (var body in new[] { Hand, "Thing" }) declarations.Set(name + body, null);
                foreach (var part in new[] { "Spot", "Forward", "Up" }) declarations.Set(name + part, Vector3.zero);
            }
            declarations.Set("moved", null);
            declarations.Set("holds", false);
            declarations.Set("looksAt", 0f);
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/{RootName}.asset");
            var steps = writer.Add(new Sequence { outputCount = Hands.Length });
            var now = SoundGraphs.Now(writer);
            var isDue = writer.When(writer.Either(writer.Get("holds"), writer.IsMore(now, writer.Get("looksAt"))));
            writer.Flow(writer.Add(new FixedUpdate()).trigger, isDue.enter);
            writer.Flow(writer.InOrder(isDue.ifTrue, writer.Set("holds", false), writer.Set("looksAt", writer.Plus(now, LooksEvery))), steps.enter);
            var moves = writer.Add(new Sequence { outputCount = Hands.Length });
            // The event comes within the teleport itself, once the hands are across and before the physics step in which a grip would haul its thing after them.
            writer.Flow(writer.InOrder(writer.Add(new OnPlayerTeleported()).trigger, writer.Set("moved", writer.Add(new Null()).@null)), moves.enter);
            foreach (var ((name, tag), index) in Hands.Select((hand, index) => (hand, index)))
            {
                var isKnown = IsThere(writer, steps.multiOutputs[index], writer.Get(name + Hand));
                Find(writer, isKnown.ifNull, name, tag);
                Remember(writer, isKnown.ifNotNull, name);
                PutBack(writer, IsThere(writer, moves.multiOutputs[index], writer.Get(name + Hand)).ifNotNull, name);
            }
            return writer.Save();
        }

        static void Find(GraphWriter writer, ControlOutput from, string name, string tag)
        {
            var search = writer.Call(typeof(Physics), "OverlapSphere", new[] { typeof(Vector3), typeof(float), typeof(int) }, null, writer.Add(new GetLocalUserState()).userPosition, ArmsReach, 1 << HandLayer);
            var each = writer.Add(new ForEach());
            writer.Feed(search.result, each.collection);
            writer.Flow(writer.InOrder(from, search), each.enter);
            var isOwn = writer.When(writer.Call(typeof(Component), "CompareTag", new[] { typeof(string) }, each.currentItem, tag).result);
            writer.Flow(each.body, isOwn.enter);
            writer.InOrder(isOwn.ifTrue, writer.Set(name + Hand, writer.Read(typeof(Collider), "attachedRigidbody", each.currentItem)));
        }

        static void Remember(GraphWriter writer, ControlOutput from, string name)
        {
            var (looks, holds, thing) = LatchkeyGraphs.Held(writer, writer.Get(name + Hand));
            writer.Flow(from, looks);
            var toHand = writer.Read(typeof(Matrix4x4), "inverse", Frame(writer, name));
            var turn = writer.Call(typeof(Matrix4x4), "Rotate", new[] { typeof(Quaternion) }, null, writer.Read(typeof(Rigidbody), "rotation", thing)).result;
            writer.InOrder(holds, writer.Set("holds", true), writer.Set(name + "Thing", thing),
                writer.Set(name + "Spot", Apply(writer, "MultiplyPoint3x4", toHand, writer.Read(typeof(Rigidbody), "position", thing))),
                writer.Set(name + "Forward", Apply(writer, "MultiplyVector", toHand, Apply(writer, "MultiplyVector", turn, Vector3.forward))),
                writer.Set(name + "Up", Apply(writer, "MultiplyVector", toHand, Apply(writer, "MultiplyVector", turn, Vector3.up))));
        }

        static void PutBack(GraphWriter writer, ControlOutput from, string name)
        {
            var hand = writer.Get(name + Hand);
            var (looks, holds, thing) = LatchkeyGraphs.Held(writer, hand);
            writer.Flow(from, looks);
            // What was taken since the last step has no place in the hand yet, and a thing in both hands moves once. Only a loose body hangs on the hand: a kinematic one goes its own way.
            var isDue = writer.When(writer.Both(writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", thing)),
                writer.Both(writer.IsSame(thing, writer.Get(name + "Thing")), writer.Not(writer.IsSame(thing, writer.Get("moved"))))));
            writer.Flow(holds, isDue.enter);
            // What hangs from a joint of its own belongs where it hangs.
            var ownJoint = IsThere(writer, isDue.ifTrue, writer.Call(typeof(Component), "GetComponent", new[] { typeof(Type) }, thing, typeof(Joint)).result);
            var frame = Frame(writer, name);
            var turn = writer.Call(typeof(Quaternion), "LookRotation", new[] { typeof(Vector3), typeof(Vector3) }, null,
                Apply(writer, "MultiplyVector", frame, writer.Get(name + "Forward")), Apply(writer, "MultiplyVector", frame, writer.Get(name + "Up"))).result;
            writer.InOrder(ownJoint.ifNull,
                writer.Write(typeof(Rigidbody), "rotation", thing, turn),
                writer.Write(typeof(Rigidbody), "position", thing, Apply(writer, "MultiplyPoint3x4", frame, writer.Get(name + "Spot"))),
                writer.Write(typeof(Rigidbody), "linearVelocity", thing, writer.Read(typeof(Rigidbody), "linearVelocity", hand)),
                writer.Write(typeof(Rigidbody), "angularVelocity", thing, writer.Read(typeof(Rigidbody), "angularVelocity", hand)),
                writer.Set("moved", thing));
        }

        // From the hand's body and not its transform, which a teleport leaves behind until the next physics step.
        static ValueOutput Frame(GraphWriter writer, string name)
        {
            var hand = writer.Get(name + Hand);
            return writer.Call(typeof(Matrix4x4), "TRS", new[] { typeof(Vector3), typeof(Quaternion), typeof(Vector3) }, null,
                writer.Read(typeof(Rigidbody), "position", hand), writer.Read(typeof(Rigidbody), "rotation", hand), Vector3.one).result;
        }

        static ValueOutput Apply(GraphWriter writer, string function, ValueOutput matrix, object vector) =>
            writer.Call(typeof(Matrix4x4), function, new[] { typeof(Vector3) }, matrix, vector).result;

        static NullCheck IsThere(GraphWriter writer, ControlOutput from, ValueOutput thing)
        {
            var check = writer.Add(new NullCheck());
            writer.Feed(thing, check.input);
            writer.Flow(from, check.enter);
            return check;
        }
    }
}
