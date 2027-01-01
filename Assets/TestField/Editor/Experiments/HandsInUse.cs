using System;
using System.Linq;
using BS;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Whether a hand of this player's holds a gun, for whatever else listens to a click, a trigger or a grip. Read from the hand
    // itself each time: a note taken at a grab stays wrong for good when the letting go is never told.
    public static class HandsInUse
    {
        const string RootName = "HandsInUse", Hands = "hands", Guns = "guns", Finder = "finder";

        // Run it again after adding a gun.
        [MenuItem("Tools/Test Field/Fit Hands In Use")]
        public static void Fit()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before fitting the hands: changes made while playing are thrown away.");
            var scene = SceneManager.GetActiveScene();
            var root = Root();
            foreach (var machine in root.GetComponents<ScriptMachine>()) UnityEngine.Object.DestroyImmediate(machine);
            var variables = Variables.Object(root);
            variables.Clear();
            variables.Set(Guns, SoundFitter.All<BSHeldEvents>(scene).Where(held => held.name == GunGrips.FlatScreen).Select(held => held.GetComponentInParent<Rigidbody>(true)).ToList());
            variables.Set(Finder, CarryOnTeleport.Root());
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static GameObject Root()
        {
            var root = GameObject.Find(RootName);
            return root != null ? root : new GameObject(RootName);
        }

        internal static void Tell(VariableDeclarations variables) => variables.Set(Hands, Root());

        // Goes on to `then` when none of these hands holds a gun, and nowhere otherwise.
        internal static void WhenNoGun(GraphWriter writer, ControlOutput from, ControlInput then, params string[] sides)
        {
            foreach (var side in sides.Reverse()) then = PastHand(writer, side, then);
            writer.Flow(from, then);
        }

        static ControlInput PastHand(GraphWriter writer, string side, ControlInput then)
        {
            var hand = writer.GetFrom(writer.GetFrom(writer.Get(Hands), Finder), side + CarryOnTeleport.Hand);
            var joint = writer.Call(typeof(Component), "GetComponent", new[] { typeof(Type) }, hand, typeof(ConfigurableJoint)).result;
            var body = writer.Read(typeof(Joint), "connectedBody", joint);
            var known = Checked(hand);
            var tied = Checked(joint);
            var full = Checked(body);
            writer.Flow(known.ifNotNull, tied.enter);
            writer.Flow(tied.ifNotNull, full.enter);
            var has = writer.Add(new ListContainsItem());
            writer.Feed(writer.GetFrom(writer.Get(Hands), Guns), has.list);
            writer.Feed(body, has.item);
            var isGun = writer.When(has.contains);
            writer.Flow(full.ifNotNull, isGun.enter);
            writer.Flow(isGun.ifFalse, then);
            return known.enter;

            NullCheck Checked(ValueOutput thing)
            {
                var check = writer.Add(new NullCheck());
                writer.Feed(thing, check.input);
                writer.Flow(check.ifNull, then);
                return check;
            }
        }
    }
}
