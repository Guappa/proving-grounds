using System;
using System.Collections.Generic;
using System.Linq;
using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Push buttons, fixed holds and sliding doors.
    public static class ControlSounds
    {
        const string HolderName = "Control sound", Source = "soundSource", Takes = "soundTakes";
        const string Slide = "slide", Stop = "stop", StopTakes = "stopTakes", Was = "was", Pace = "pace", Moving = "moving";
        const string LeafName = "Leaf";
        const float DoorSpeed = 0.8f, MovesFrom = 0.15f, StopsBelow = 0.03f, PacePerSecond = 5f, JumpMetres = 1f, NearMetres = 20f;

        // A seat is pressed too, but sitting down is no click.
        public static int FitButtons(Scene scene) =>
            FitAll(scene, SoundFitter.All<BSObjectId>(scene).Where(item => item.gameObject.layer == LayerMask.NameToLayer("UI") && item.GetComponent<Collider>() != null && item.GetComponent<BSSeat>() == null),
                WorldSound.ButtonPress, "ButtonSound", writer => writer.Add(new OnClick()).trigger);

        // What a player holds on to and can't carry away.
        public static int FitHolds(Scene scene) =>
            FitAll(scene, SoundFitter.All<BSGrabHandle>(scene).Where(handle => handle.GetComponentInParent<Rigidbody>(true) == null),
                WorldSound.GripBar, "HoldSound", writer => writer.Add(new OnGrab()).trigger);

        static int FitAll(Scene scene, IEnumerable<Component> controls, WorldSound sound, string graphName, Func<GraphWriter, ControlOutput> heard)
        {
            var writer = SoundGraphs.Writer(graphName);
            SoundGraphs.Play(writer, heard(writer), Source, Takes, sound.Volume);
            var graph = writer.Save();
            var fitted = controls.ToArray();
            foreach (var control in fitted)
            {
                var variables = SoundGraphs.Attach(control.gameObject, graph);
                variables.Set(Source, sound.SourceOn(control.transform, HolderName, Vector3.zero));
                SoundGraphs.GiveTakes(variables, Takes, sound);
            }
            var kept = new HashSet<GameObject>(fitted.Select(control => control.gameObject));
            foreach (var machine in SoundFitter.All<ScriptMachine>(scene).Where(item => item.nest.macro == graph && !kept.Contains(item.gameObject)).ToArray()) TakeOff(machine);
            return fitted.Length;
        }

        static void TakeOff(ScriptMachine machine)
        {
            var control = machine.transform;
            UnityEngine.Object.DestroyImmediate(machine);
            if (control.GetComponent<ScriptMachine>() == null && control.TryGetComponent<Variables>(out var variables)) UnityEngine.Object.DestroyImmediate(variables);
            var holder = control.Find(HolderName);
            if (holder != null) UnityEngine.Object.DestroyImmediate(holder.gameObject);
        }

        public static int FitDoors(Scene scene)
        {
            var graph = DoorGraph();
            var leaves = SoundFitter.All<Transform>(scene).Where(item => item.name == LeafName).ToArray();
            foreach (var leaf in leaves)
            {
                var holder = SoundFitter.FindOrMake(leaf, "Door sounds");
                var variables = SoundGraphs.Attach(holder.gameObject, graph);
                variables.Set(Slide, WorldSound.DoorSlide.SourceOn(holder, "Slide", Vector3.up * 1.2f));
                variables.Set(Stop, WorldSound.DoorStop.SourceOn(holder, "Stop", Vector3.up * 1.2f));
                SoundGraphs.GiveTakes(variables, StopTakes, WorldSound.DoorStop);
                variables.Set(Was, Vector3.zero);
                variables.Set(Pace, 0f);
                variables.Set(Moving, false);
            }
            return leaves.Length;
        }

        static ScriptGraphAsset DoorGraph()
        {
            var writer = SoundGraphs.Writer("DoorSounds");
            var spot = writer.Read(typeof(Transform), "position");
            var speed = writer.Length(SoundGraphs.PaceOf(writer, writer.Less(spot, writer.Get(Was)), JumpMetres));
            var moving = writer.When(writer.Get(Moving));
            writer.Flow(writer.InOrder(Resting.Frames(writer, NearMetres, writer.Get(Moving)), SoundGraphs.Ease(writer, Pace, speed, PacePerSecond), writer.Set(Was, spot),
                SoundGraphs.Volume(writer, Slide, writer.Times(SoundGraphs.Share(writer, 0f, DoorSpeed, writer.Get(Pace)), WorldSound.DoorSlide.Volume))), moving.enter);
            var starts = writer.When(writer.IsMore(writer.Get(Pace), MovesFrom));
            writer.Flow(moving.ifFalse, starts.enter);
            writer.InOrder(starts.ifTrue, writer.Set(Moving, true));
            var stops = writer.When(writer.IsMore(StopsBelow, writer.Get(Pace)));
            writer.Flow(moving.ifTrue, stops.enter);
            SoundGraphs.Play(writer, writer.InOrder(stops.ifTrue, writer.Set(Moving, false)), Stop, StopTakes, WorldSound.DoorStop.Volume);
            return writer.Save();
        }
    }
}
