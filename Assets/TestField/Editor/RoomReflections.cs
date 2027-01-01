using System.Linq;
using Unity.VisualScripting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TestField.Building
{
    // An item built for Forward+ mirrors the world's one default picture instead of the nearest probe's, so on each player's device that picture follows the player from room to room.
    static class RoomReflections
    {
        const string RootName = "RoomReflections", Probes = "probes", OutdoorPicture = "outdoorPicture", Wanted = "wanted", Shown = "shown";
        const float LookSeconds = 0.25f;

        public static void Place()
        {
            var root = GameObject.Find(RootName);
            if (root == null) root = new GameObject(RootName);
            var variables = SoundGraphs.Attach(root, Graph());
            var outdoors = RenderSettings.customReflectionTexture;
            variables.Set(Probes, Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None).OrderBy(probe => probe.transform.root.name).ToList());
            foreach (var name in new[] { OutdoorPicture, Wanted, Shown }) variables.Set(name, outdoors);
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        static ScriptGraphAsset Graph()
        {
            var writer = SoundGraphs.Writer(RootName);
            var look = writer.InOrder(Resting.Every(writer, LookSeconds), writer.Set(Wanted, writer.Get(OutdoorPicture)));
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get(Probes), each.collection);
            writer.Flow(look, each.enter);
            var box = writer.Read(typeof(ReflectionProbe), "bounds", each.currentItem);
            var isInside = writer.When(writer.Call(typeof(Bounds), "Contains", new[] { typeof(Vector3) }, box, CourseGates.Head(writer)).result);
            writer.Flow(writer.WhenThere(each.body, each.currentItem), isInside.enter);
            writer.InOrder(isInside.ifTrue, writer.Set(Wanted, writer.Read(typeof(ReflectionProbe), "customBakedTexture", each.currentItem)));

            var changes = writer.When(writer.Not(writer.IsSame(writer.Get(Wanted), writer.Get(Shown))));
            writer.Flow(each.exit, changes.enter);
            writer.InOrder(changes.ifTrue, writer.Write(typeof(RenderSettings), "customReflectionTexture", null, writer.Get(Wanted)), writer.Set(Shown, writer.Get(Wanted)));
            return writer.Save();
        }
    }
}
