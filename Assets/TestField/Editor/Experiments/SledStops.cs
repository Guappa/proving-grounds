using System;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using BS;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TestField.Building
{
    // AltPlay's ice sleds are made for an open shore: here whatever is solid has to end the ride and set its rider on the ground.
    // Judged from the sled, as it moves for up to 0.7 s before its seat reports a rider.
    public static class SledStops
    {
        const string FrostName = "AltPlayFrost", LeadSled = "Ice sled 1", WatchName = "Watches the sleds", Seats = "seats", Sleds = "sleds";
        const float LookAheadSeconds = 0.1f, Clearance = 1.2f;
        // A ride may start straight at a wall.
        const float SecondsBetweenLooks = 0.05f;
        // A rider's body over the sled at their feet. Low kerbs pass under it.
        const float Knees = 0.55f, Chest = 1.35f, BodyRadius = 0.25f;
        // A cast misses what it starts in, so it starts behind the rider.
        const float StartBehind = 0.5f;
        // The sled stands still for its first frames, then leaves at this speed.
        const float StartSpeed = 9f, Moving = 0.5f;
        // How far ahead a dive is seen to end in a roof or the ground, and the height over it a sled skimming it may have.
        const float DiveSeconds = 0.03f, Skims = 0.3f;
        const float GroundReach = 1000f, OffGround = 0.05f;
        // Where the ground right below has no room, spots this far back along the ride are tried, as the sled has just flown through there.
        static readonly float[] StepsBack = { 0f, 1.5f, 3f, 5f, 8f };
        // The states in AltPlay's two sled graphs: riding starts at 2 and what follows the ride is one number for each graph.
        const float RidesFrom = 1.5f, LeadEnded = 4f, FollowerEnded = 5f;
        static readonly int Solid = 1 << ColliderRoles.LayerOf(ColliderRole.Wall) | 1 << ColliderRoles.LayerOf(ColliderRole.Prop) | 1 << ColliderRoles.LayerOf(ColliderRole.Bounds);
        const int Ground = 1;

        [MenuItem("Tools/Test Field/Experiments/Stop Ice Sleds At Walls")]
        public static void Fit()
        {
            var frost = GameObject.Find(FrostName);
            if (frost == null) throw new InvalidOperationException($"No {FrostName} in the open scene: open TestField.unity first.");
            var spawn = UnityEngine.Object.FindFirstObjectByType<BSSpawn>().transform.position;
            var graph = Graph();
            var seats = frost.GetComponentsInChildren<BSSeat>(true);
            foreach (var seat in seats)
            {
                Mounts.TieToBody(seat.gameObject);
                foreach (var machine in seat.GetComponents<ScriptMachine>()) UnityEngine.Object.DestroyImmediate(machine);
                UnityEngine.Object.DestroyImmediate(seat.GetComponent<Variables>());
                var sled = seat.GetComponentInParent<Rigidbody>(true);
                var variables = ExperimentParts.Run(seat.gameObject, graph);
                variables.Set("sled", sled.gameObject);
                variables.Set("body", sled);
                variables.Set("allIce", Variables.Object(sled.gameObject).Get("all ice"));
                variables.Set("ended", sled.name == LeadSled ? LeadEnded : FollowerEnded);
                variables.Set("start", spawn);
                variables.Set("way", Vector3.zero);
                variables.Set("last", Vector3.zero);
                variables.Set("from", Vector3.zero);
                variables.Set("putDown", false);
                variables.Set("landing", Vector3.zero);
            }
            var old = frost.transform.Find(WatchName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var watch = ExperimentParts.Run(ExperimentParts.Child(frost.transform, WatchName, Vector3.zero), WatchGraph());
            watch.Set(Seats, seats.Select(seat => seat.gameObject).ToList());
            watch.Set(Sleds, seats.Select(seat => seat.GetComponentInParent<Rigidbody>(true).gameObject).ToList());
            EditorSceneManager.MarkSceneDirty(frost.scene);
        }

        // One quick look at all sleds instead of nine.
        static ScriptGraphAsset WatchGraph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/SledWatch.asset");
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get(Sleds), each.collection);
            writer.Flow(Resting.Every(writer, SecondsBetweenLooks), each.enter);
            var rides = writer.When(writer.IsMore(writer.GetFrom(each.currentItem, "state"), RidesFrom));
            writer.Flow(each.body, rides.enter);
            writer.Flow(rides.ifTrue, Resting.Wake(writer, writer.Item(writer.Get(Seats), each.currentIndex)).enter);
            return writer.Save();
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/SledStops.asset");
            var steps = writer.Add(new Sequence { outputCount = 2 });
            writer.Flow(Resting.FramesOnceWoken(writer), steps.enter);
            Ride(writer, steps.multiOutputs[0]);
            PutDown(writer, steps.multiOutputs[1]);
            return writer.Save();
        }

        static void Ride(GraphWriter writer, ControlOutput from)
        {
            var state = writer.GetFrom(writer.Get("sled"), "state");
            var riding = writer.When(writer.Both(writer.IsMore(state, RidesFrom), writer.IsMore(writer.Subtract(writer.Get("ended"), 0.5f), state)));
            writer.Flow(from, riding.enter);
            writer.Flow(riding.ifFalse, writer.Set("last", Vector3.zero).assign);
            var velocity = writer.Read(typeof(Rigidbody), "linearVelocity", writer.Get("body"));
            var underWay = writer.IsMore(writer.Length(velocity), Moving);
            var ahead = writer.Scaled(writer.Read(typeof(Transform), "forward", writer.Read(typeof(GameObject), "transform", writer.Get("sled"))), StartSpeed);
            var known = writer.InOrder(riding.ifTrue, writer.Set("way", writer.Choose(underWay, velocity, ahead)));

            var spot = writer.Read(typeof(Rigidbody), "position", writer.Get("body"));
            var way = writer.Read(typeof(Vector3), "normalized", writer.Get("way"));
            var reach = writer.Plus(writer.Times(writer.Length(writer.Get("way")), LookAheadSeconds), Clearance);
            var behind = writer.Scaled(way, -StartBehind);
            var chest = writer.Sum(spot, Vector3.up * Chest);
            var wall = writer.Call(typeof(Physics), "CapsuleCast",
                new[] { typeof(Vector3), typeof(Vector3), typeof(float), typeof(Vector3), typeof(float), typeof(int), typeof(QueryTriggerInteraction) }, null,
                writer.Sum(spot, Vector3.up * Knees, behind), writer.Sum(spot, Vector3.up * Chest, behind), BodyRadius, way, writer.Plus(reach, StartBehind), Solid, QueryTriggerInteraction.Ignore).result;
            // Between two frames a fast sled can be through a thin roof or the ground; its rider belongs on the side it came from.
            var last = writer.Get("last");
            var crossed = writer.Both(writer.IsMore(writer.Length(last), 0f), Between(writer, last, chest, Solid | Ground));
            var start = writer.Set("from", writer.Choose(crossed, last, chest));
            // A rider set down while their body is in a roof is thrown high into the air, so a dive ends just before it.
            var dives = Between(writer, chest, writer.Sum(spot, Vector3.up * Skims, writer.Scaled(writer.Get("way"), DiveSeconds)), Ground);
            var over = writer.When(writer.Either(wall, writer.Either(crossed, dives)));
            writer.Flow(known, over.enter);
            writer.InOrder(over.ifFalse, writer.Set("last", chest), writer.Set("putDown", false), writer.Write(typeof(BSSeat), "UseExitPosition", null, false));
            var step = writer.InOrder(over.ifTrue, start, writer.Set("last", Vector3.zero), writer.Set("landing", writer.Get("start")));

            var chosen = writer.Set("putDown", true);
            foreach (var back in StepsBack)
            {
                var above = writer.Sum(writer.Get("from"), writer.Scaled(writer.Read(typeof(Vector3), "normalized", writer.Get("way")), -back));
                // The ice is switched off for its rider while they ride, so this finds the ground under it.
                var ground = writer.RayDown(above, GroundReach, Ground);
                writer.Flow(step, ground.enter);
                var below = writer.Sum(writer.Read(typeof(RaycastHit), "point", ground.outputParameters[2]), Vector3.up * OffGround);
                // Neither on nor under a wall or a prop, nor inside one.
                var within = writer.Call(typeof(Physics), "CheckCapsule", new[] { typeof(Vector3), typeof(Vector3), typeof(float), typeof(int), typeof(QueryTriggerInteraction) }, null,
                    writer.Sum(below, Vector3.up * Knees), writer.Sum(below, Vector3.up * Chest), BodyRadius, Solid, QueryTriggerInteraction.Ignore).result;
                var barred = writer.Either(Between(writer, writer.Get("from"), above, Solid | Ground), writer.Either(Between(writer, above, below, Solid), within));
                var fits = writer.When(writer.Both(ground.result, writer.Not(barred)));
                writer.Flow(ground.exit, fits.enter);
                writer.Flow(writer.InOrder(fits.ifTrue, writer.Set("landing", below)), chosen.assign);
                step = fits.ifFalse;
            }
            writer.Flow(step, chosen.assign);
            var now = writer.Read(typeof(Time), "time");
            writer.InOrder(chosen.assigned,
                SetOn(writer, writer.Get("sled"), "state", writer.Get("ended")), SetOn(writer, writer.Get("sled"), "since", now),
                writer.Write(typeof(Rigidbody), "linearVelocity", writer.Get("body"), Vector3.zero), writer.Write(typeof(Rigidbody), "angularVelocity", writer.Get("body"), Vector3.zero),
                writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get("allIce"), true),
                // AltPlay's own mark for "just got off", which keeps the ice from carrying them again at once.
                writer.Call(typeof(Shader), "SetGlobalFloat", new[] { typeof(string), typeof(float) }, null, "_QWIceOff", now));
        }

        // The seat leans on for a moment and can report its rider late, so both are asked for until they are off.
        static void PutDown(GraphWriter writer, ControlOutput from)
        {
            var due = writer.When(writer.Both(writer.Get("putDown"), writer.Read(typeof(BSSeat), "IsOccupiedByLocalPlayer")));
            writer.Flow(from, due.enter);
            var exit = writer.Call(typeof(Transform), "InverseTransformPoint", new[] { typeof(Vector3) }, null, writer.Get("landing")).result;
            writer.InOrder(due.ifTrue, writer.Write(typeof(BSSeat), "ExitPosition", null, exit), writer.Write(typeof(BSSeat), "UseExitPosition", null, true),
                writer.Call(typeof(BSSeat), "_Stand", Type.EmptyTypes, null));
        }

        static ValueOutput Between(GraphWriter writer, ValueOutput from, ValueOutput to, int layers) => writer.Call(typeof(Physics), "Linecast",
            new[] { typeof(Vector3), typeof(Vector3), typeof(int), typeof(QueryTriggerInteraction) }, null, from, to, layers, QueryTriggerInteraction.Ignore).result;

        static SetVariable SetOn(GraphWriter writer, ValueOutput holder, string name, object value)
        {
            var unit = writer.Set(name, value);
            writer.Feed(holder, unit.@object);
            return unit;
        }
    }
}
