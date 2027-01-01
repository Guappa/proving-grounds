using System;
using System.Collections.Generic;
using System.Linq;
using BS;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // The SDK counts resetAfterSeconds only on the copy of the player who let go, and stops when somebody else becomes the owner
    // or that player leaves. Every copy counts here too, and whoever owns the item by then puts it back.
    public static class LeftLying
    {
        const string RootName = "LeftLying";
        const string Bodies = "bodies", Syncs = "syncs", Homes = "homes", Turns = "turns", Limits = "limits", Spots = "spots", Since = "since";
        const string At = "at", Body = "body", Spot = "spot";
        // One item at a time, so a full round takes a few seconds and a frame costs one comparison.
        const float SecondsBetweenItems = 0.1f;
        // The SDK's own count goes first.
        const float Grace = 5f;
        const float Moved = 0.05f, Away = 0.25f;

        // Run it again after adding, removing or moving anything with a resetAfterSeconds.
        [MenuItem("Tools/Test Field/Fit Left Lying")]
        public static void Fit()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before fitting what goes home: changes made while playing are thrown away.");
            var scene = SceneManager.GetActiveScene();
            var items = SoundFitter.All<BSSyncedObject>(scene).Where(synced => synced.GetComponent<Rigidbody>() != null && Limit(synced) > 0f)
                .OrderBy(synced => synced.transform.root.name + "/" + synced.name, StringComparer.Ordinal).ToArray();
            var root = GameObject.Find(RootName);
            var variables = SoundGraphs.Attach(root != null ? root : new GameObject(RootName), Graph());
            variables.Set(Bodies, items.Select(synced => synced.GetComponent<Rigidbody>()).ToList());
            variables.Set(Syncs, items.ToList());
            variables.Set(Homes, items.Select(synced => synced.transform.position).ToList());
            variables.Set(Turns, items.Select(synced => synced.transform.rotation).ToList());
            variables.Set(Limits, items.Select(Limit).ToList());
            variables.Set(Spots, items.Select(synced => synced.transform.position).ToList());
            variables.Set(Since, items.Select(_ => 0f).ToList());
            variables.Set(At, 0);
            variables.Set(Body, items[0].GetComponent<Rigidbody>());
            variables.Set(Spot, Vector3.zero);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static float Limit(BSSyncedObject synced) => new SerializedObject(synced).FindProperty("resetAfterSeconds").floatValue;

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/{RootName}.asset");
            var now = SoundGraphs.Now(writer);
            ValueOutput Of(string list) => writer.Item(writer.Get(list), writer.Get(At));
            var moved = writer.When(writer.IsMore(writer.Length(writer.Less(writer.Get(Spot), Of(Spots))), Moved));
            writer.Flow(writer.InOrder(Resting.Every(writer, SecondsBetweenItems), writer.Set(At, writer.PlaceAfter(At, Bodies)),
                writer.Set(Body, Of(Bodies)), writer.Set(Spot, writer.Read(typeof(Rigidbody), "position", writer.Get(Body)))), moved.enter);
            writer.InOrder(moved.ifTrue, writer.SetItem(writer.Get(Spots), writer.Get(At), writer.Get(Spot)), writer.SetItem(writer.Get(Since), writer.Get(At), now));

            var isAway = writer.IsMore(writer.Length(writer.Less(writer.Get(Spot), Of(Homes))), Away);
            var isLate = writer.IsMore(writer.Subtract(now, Of(Since)), writer.Plus(Of(Limits), Grace));
            var late = writer.When(writer.Both(isAway, isLate));
            writer.Flow(moved.ifFalse, late.enter);
            // A hand that carries a body keeps it awake, however still it is held.
            var lies = writer.When(writer.Both(writer.Call(typeof(BSSyncedObject), "_DoIOwn", Type.EmptyTypes, Of(Syncs)).result, writer.Call(typeof(Rigidbody), "IsSleeping", Type.EmptyTypes, writer.Get(Body)).result));
            writer.Flow(late.ifTrue, lies.enter);
            writer.InOrder(lies.ifTrue, Homecoming.Place(writer, writer.Read(typeof(Component), "transform", writer.Get(Body)), writer.Get(Body), Of(Homes), Of(Turns)));
            return writer.Save();
        }
    }
}
