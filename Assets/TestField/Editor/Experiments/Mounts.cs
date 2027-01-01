using System;
using System.Collections.Generic;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using BS;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // What every ridden thing shares, after the kit's make-grabbables-and-seats, Mounts: the synced body, its seat, what the
    // page's wireMounts (page/src/mounts.ts) says to its graph, and the rider's own controller.
    public static class Mounts
    {
        const string SlidingPath = "Assets/TestField/Materials/BubbleSurface.physicMaterial";
        const float StickDeadzone = 0.15f, HalfPressed = 0.5f;
        // On their way home: how near and how straight counts as there, how often a called one tries, and how near its place another is in the way. The carts' places lie 4 m apart.
        const float AtHome = 0.3f, StandsStraight = 15f, HomeEvery = 0.5f, MostHomeTries = 4f, PlaceTaken = 2.6f;
        const string HomeTries = "homeTries", Others = "others", Rides = "rides";
        // Everything that can be driven off. The toy train never leaves its track.
        internal static readonly string[] Vehicles = HillCart.Names.Append(TestBoat.BoatName).ToArray();
        // A seated player's hidden body strikes what carries it: a light mount is thrown by the blow, one this heavy hardly moves. The drives push by acceleration, so weight costs the ride nothing.
        public const float Kilograms = 8000f;
        // A rider set down beside a mount: where their body has to fit, and how far below the exit the ground may lie.
        const int Exits = 4;
        const float KneesAbove = 0.5f, HeadAbove = 1.45f, BodyRadius = 0.22f, StepUp = 0.6f, ExitCheckSeconds = 0.1f, DropsAtMost = 0.7f, OffGround = 0.03f;
        static readonly int Solid = 1 << ColliderRoles.LayerOf(ColliderRole.Wall) | 1 << ColliderRoles.LayerOf(ColliderRole.Prop);
        // The page's intents for the keys, then each hand's own controls.
        static readonly string[] Intents = { "moveY", "turn", "jump", "action" };
        static readonly string[] Calls = Intents.Concat(new[] { "ride", "claim", "home", "label", "left" }).ToArray();
        internal static readonly string[] Inputs = { "moveY", "turn", "jump", "action", "leftStickX", "leftStickY", "rightStickX", "rightStickY", "leftTrigger", "rightTrigger", "leftGrip", "rightGrip" };

        // For the boards.
        public const string HowToDrive = "VR: stick drives, trigger boosts, grip brakes.\nPC: W A S D, Shift boosts, Ctrl brakes.";

        public static GameObject Body(Transform parent, string name, Vector3 spot, RigidbodyConstraints held)
        {
            var home = ExperimentParts.Child(parent, name + "Home", spot);
            var body = ExperimentParts.Child(parent, name, spot);
            body.layer = ColliderRoles.LayerOf(ColliderRole.Prop);
            body.AddComponent<BSObjectId>();
            var rigid = body.AddComponent<Rigidbody>();
            rigid.mass = Kilograms;
            rigid.interpolation = RigidbodyInterpolation.Interpolate;
            rigid.constraints = held;
            rigid.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.AddComponent<BSWorldObject>();
            FacilityBuilder.Set(body.AddComponent<BSSyncedObject>(), synced =>
            {
                foreach (var way in new[] { "takeOwnershipOnCollision", "takeOwnershipOnProximity", "takeOwnershipOnGrab" }) synced.FindProperty(way).boolValue = false;
                synced.FindProperty("kinematicIfNotOwned").boolValue = true;
                synced.FindProperty("resetAfterSeconds").floatValue = 0f;
            });
            var variables = body.AddComponent<Variables>().declarations;
            variables.Set("body", rigid);
            variables.Set("sync", body.GetComponent<BSSyncedObject>());
            variables.Set("root", body.transform);
            variables.Set("home", home.transform);
            variables.Set("riding", false);
            variables.Set("seated", false);
            variables.Set("overWater", false);
            variables.Set("landing", Vector3.zero);
            variables.Set("exitDue", 0f);
            variables.Set(HomeTries, 0f);
            foreach (var input in Inputs) variables.Set(input, 0f);
            NameCalls(body);
            return body;
        }

        // For a graph that several bodies share.
        public static void NameCalls(GameObject body)
        {
            foreach (var call in Calls) body.GetComponent<Variables>().declarations.Set(call + "Call", $"{body.name}:{call}");
        }

        // What the page and the body called `name` say to each other. Without a name each body reads its own.
        static object CallOf(GraphWriter writer, string name, string message) => name == null ? writer.Get(message + "Call") : $"{name}:{message}";

        // Slides freely: the drive's own sideways hold and brake do the gripping.
        public static PhysicsMaterial Sliding() => AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(SlidingPath);

        const float EndExit = 1.9f;
        const string ClickGuard = "Not clickable";

        // The graph alone sits and stands the rider, so the seat itself has nothing to click.
        public static BSSeat Seat(Transform holder, VariableDeclarations variables, string name, Vector3 spot, Vector3 exit, SeatPose pose)
        {
            var item = ExperimentParts.Child(holder, name, spot);
            item.AddComponent<BSObjectId>();
            TieToBody(item);
            var seat = SeatOn(item, exit, pose, jumpsOff: true);
            variables.Set("seat", seat);
            // Either side, then behind and ahead.
            variables.Set("exits", new List<Vector3> { exit, new Vector3(-exit.x, exit.y, exit.z), new Vector3(0f, exit.y, -EndExit), new Vector3(0f, exit.y, EndExit) });
            return seat;
        }

        // A seat with no collider of its own is given a loose body when someone sits, and falls out of what carries it.
        public static void TieToBody(GameObject seat)
        {
            if (seat.GetComponent<Collider>() != null) return;
            seat.layer = LayerMask.NameToLayer("Ignore Raycast");
            var tie = seat.AddComponent<BoxCollider>();
            tie.isTrigger = true;
            tie.size = Vector3.one * 0.05f;
        }

        // The SDK's checklist asks every seat for a collider on a clickable layer. A graph seats the player here, so this one is
        // switched off: no pointer meets it and nobody can click their way on.
        public static void KeepUnclickable(BSSeat seat)
        {
            if (seat.transform.Find(ClickGuard) != null) return;
            var guard = ExperimentParts.Child(seat.transform, ClickGuard, Vector3.zero);
            guard.layer = LayerMask.NameToLayer("UI");
            var box = guard.AddComponent<BoxCollider>();
            (box.isTrigger, box.enabled, box.size) = (true, false, Vector3.one * 0.05f);
        }

        [MenuItem("Tools/Test Field/Experiments/Keep Graph Seats Unclickable")]
        static void KeepAllUnclickable()
        {
            foreach (var seat in EverySeat().Where(seat => !seat.GetComponentsInChildren<Collider>(true).Any(part => part.gameObject.layer == LayerMask.NameToLayer("UI")))) KeepUnclickable(seat);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        // For graphs that ask whether this player sits anywhere: build those again after adding a seat.
        public static List<BSSeat> EverySeat() =>
            UnityEngine.Object.FindObjectsByType<BSSeat>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(seat => seat.transform.parent.name).ToList();

        public static BSSeat SeatOn(GameObject item, Vector3 exit, SeatPose pose, bool jumpsOff)
        {
            var seat = item.AddComponent<BSSeat>();
            seat.UnseatOnMove = false;
            seat.UnseatOnJump = jumpsOff;
            seat.UseExitPosition = true;
            seat.ExitPosition = exit;
            seat.ViewMode = SeatViewMode.UprightFollowYaw;
            seat.PersonalPoseMode = SeatPersonalPoseMode.UseSeatPose;
            seat.ShowRuntimeVisual = false;
            seat.Pose = pose;
            KeepUnclickable(seat);
            return seat;
        }

        // The page hears its click.
        public static GameObject Target(Transform holder, string name, Vector3 spot, Quaternion turn, Vector3 size)
        {
            var target = ExperimentParts.Child(holder, name, spot);
            target.transform.localRotation = turn;
            target.layer = LayerMask.NameToLayer("UI");
            target.AddComponent<BSObjectId>();
            var box = target.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            return target;
        }

        // Everything but the drive itself.
        public static void WriteRide(GraphWriter writer, string name = null)
        {
            foreach (var intent in Intents) HearIntent(writer, name, intent);
            HearRide(writer, name);
            HearClaim(writer, name);
            HearHome(writer, name);
            GoHome(writer);
            HearLabel(writer, name);
            HearSticks(writer);
            HearTriggers(writer);
            HearGrips(writer);
            var frame = writer.Add(new Sequence { outputCount = 2 });
            writer.Flow(Resting.FramesWhile(writer, Rides, writer.Get("riding")), frame.enter);
            NoticeLeaving(writer, name, frame.multiOutputs[0]);
            KeepExitSafe(writer, frame.multiOutputs[1]);
        }

        // The brake beats the stick and the keys.
        public static ValueOutput Forward(GraphWriter writer) => writer.Choose(Braking(writer), 0f, Pull(writer, "moveY", "StickY"));

        public static ValueOutput Turn(GraphWriter writer) => Pull(writer, "turn", "StickX");

        public static ValueOutput Braking(GraphWriter writer) => Pressed(writer, "jump", "Grip");

        public static ValueOutput SpeedingUp(GraphWriter writer) => Pressed(writer, "action", "Trigger");

        // Whichever of the page's keys and the two sticks is pushed furthest, and nothing while nobody rides here.
        static ValueOutput Pull(GraphWriter writer, string intent, string stick) =>
            writer.Choose(writer.Get("riding"), Stronger(writer, writer.Get(intent), Stronger(writer, Pushed(writer, "left" + stick), Pushed(writer, "right" + stick))), 0f);

        // A resting stick reads a little off centre.
        static ValueOutput Pushed(GraphWriter writer, string stick) =>
            writer.Choose(writer.IsMore(Size(writer, writer.Get(stick)), StickDeadzone), writer.Get(stick), 0f);

        static ValueOutput Stronger(GraphWriter writer, ValueOutput first, ValueOutput second) =>
            writer.Choose(writer.IsMore(Size(writer, second), Size(writer, first)), second, first);

        static ValueOutput Pressed(GraphWriter writer, string intent, string control) => writer.Both(writer.Get("riding"),
            writer.IsMore(writer.Maths("Max", writer.Get(intent), writer.Maths("Max", writer.Get("left" + control), writer.Get("right" + control))), HalfPressed));

        // Free to be pushed here: ridden by this player, or left standing in this player's care.
        public static ValueOutput IsDriven(GraphWriter writer) => writer.Both(
            writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", writer.Get("body"))),
            writer.Either(writer.Get("riding"), writer.Call(typeof(BSSyncedObject), "_DoIOwn", Type.EmptyTypes, writer.Get("sync")).result));

        // How big the Resizer has made it.
        internal static ValueOutput Scale(GraphWriter writer) => writer.Read(typeof(Vector3), "x", writer.Read(typeof(Transform), "lossyScale", writer.Get("root")));

        public static ValueOutput Size(GraphWriter writer, ValueOutput number) => writer.Call(typeof(Mathf), "Abs", new[] { typeof(float) }, null, number).result;

        static OnJsReturnValue Hear(GraphWriter writer, string name, string message) => HearId(writer, CallOf(writer, name, message));

        // An id written out is looked up; one from a variable is compared at every page message.
        internal static OnJsReturnValue HearId(GraphWriter writer, object id)
        {
            var heard = writer.Add(new OnJsReturnValue());
            writer.Feed(id, heard.id);
            return heard;
        }

        static ValueOutput Unquoted(GraphWriter writer, OnJsReturnValue heard) =>
            writer.Call(typeof(string), "Replace", new[] { typeof(string), typeof(string) }, heard.result, "\"", "").result;

        internal static ValueOutput Number(GraphWriter writer, OnJsReturnValue heard)
        {
            var number = writer.Add(new ParseStringInvariant());
            writer.Feed(Unquoted(writer, heard), number.stringInput);
            return number.floatOutput;
        }

        public static void HearIntent(GraphWriter writer, string name, string intent)
        {
            var heard = Hear(writer, name, intent);
            writer.Flow(heard.trigger, writer.Set(intent, Number(writer, heard)).assign);
        }

        static ControlOutput Neutral(GraphWriter writer, ControlOutput from) =>
            writer.InOrder(from, Array.ConvertAll(Inputs, input => (Unit)writer.Set(input, 0f)));

        static void HearRide(GraphWriter writer, string name)
        {
            var heard = Hear(writer, name, "ride");
            var on = writer.When(writer.IsMore(Number(writer, heard), 0.5f));
            writer.Flow(heard.trigger, on.enter);
            writer.InOrder(Neutral(writer, on.ifTrue), TakeOwnership(writer), writer.Call(typeof(BSSeat), "_Sit", Type.EmptyTypes, writer.Get("seat")), writer.Set("seated", false), writer.Set("riding", true), Resting.Begin(writer, Rides));
            GetOff(writer, on.ifFalse);
        }

        // Standing up works on the player, not the seat, so a rider who already sits somewhere else is left there.
        static ControlOutput GetOff(GraphWriter writer, ControlOutput from)
        {
            var steps = writer.Add(new Sequence { outputCount = 2 });
            writer.Flow(writer.InOrder(from, writer.Set("riding", false)), steps.enter);
            var here = writer.When(writer.Read(typeof(BSSeat), "IsOccupiedByLocalPlayer", writer.Get("seat")));
            writer.Flow(steps.multiOutputs[0], here.enter);
            var stand = writer.Call(typeof(BSSeat), "_Stand", Type.EmptyTypes, writer.Get("seat"));
            writer.Flow(here.ifTrue, stand.enter);
            return Neutral(writer, steps.multiOutputs[1]);
        }

        // The first exit with room for a standing body and nothing solid on the way to it. With none, the seat lifts its rider straight up.
        static void ChooseExit(GraphWriter writer, ControlOutput from)
        {
            var seat = writer.Read(typeof(BSSeat), "transform", writer.Get("seat"));
            var head = writer.Sum(writer.Read(typeof(Transform), "position", writer.Get("root")), Vector3.up * HeadAbove);
            for (var index = 0; index < Exits; index++)
            {
                var beside = writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(Vector3) }, seat, writer.Item(writer.Get("exits"), index)).result;
                var ground = writer.RayDown(writer.Sum(beside, Vector3.up * StepUp), StepUp + DropsAtMost, 1 << ColliderRoles.LayerOf(ColliderRole.Floor));
                writer.Flow(from, ground.enter);
                // A boat's rider may step into the water, a cart's may not.
                var found = writer.When(writer.Either(ground.result, writer.Get("overWater")));
                writer.Flow(ground.exit, found.enter);
                var landing = writer.Set("landing", writer.Choose(ground.result, writer.Sum(writer.Read(typeof(RaycastHit), "point", ground.outputParameters[2]), Vector3.up * OffGround), beside));
                var feet = writer.Get("landing");
                ValueOutput knees = writer.Sum(feet, Vector3.up * KneesAbove), top = writer.Sum(feet, Vector3.up * HeadAbove);
                var blocked = writer.Call(typeof(Physics), "CheckCapsule", new[] { typeof(Vector3), typeof(Vector3), typeof(float), typeof(int), typeof(QueryTriggerInteraction) }, null,
                    knees, top, BodyRadius, 1 | Solid, QueryTriggerInteraction.Ignore).result;
                var parted = writer.Call(typeof(Physics), "Linecast", new[] { typeof(Vector3), typeof(Vector3), typeof(int), typeof(QueryTriggerInteraction) }, null,
                    head, top, 1 | Solid, QueryTriggerInteraction.Ignore).result;
                var clear = writer.When(writer.Not(writer.Either(blocked, parted)));
                writer.Flow(writer.InOrder(found.ifTrue, landing), clear.enter);
                var local = writer.Call(typeof(Transform), "InverseTransformPoint", new[] { typeof(Vector3) }, seat, feet).result;
                writer.InOrder(clear.ifTrue, writer.Write(typeof(BSSeat), "ExitPosition", writer.Get("seat"), local), writer.Write(typeof(BSSeat), "UseExitPosition", writer.Get("seat"), true));
                var next = writer.Set("landing", Vector3.zero);
                writer.Flow(found.ifFalse, next.assign);
                writer.Flow(clear.ifFalse, next.assign);
                from = next.assigned;
            }
            writer.InOrder(from, writer.Write(typeof(BSSeat), "UseExitPosition", writer.Get("seat"), false));
        }

        static InvokeMember TakeOwnership(GraphWriter writer) => writer.Call(typeof(BSSyncedObject), "_TakeOwnership", Type.EmptyTypes, writer.Get("sync"));

        static void HearClaim(GraphWriter writer, string name)
        {
            var riding = writer.When(writer.Get("riding"));
            writer.Flow(Hear(writer, name, "claim").trigger, riding.enter);
            writer.Flow(riding.ifTrue, TakeOwnership(writer).enter);
        }

        // The page calls it after five minutes, and the Cart Trial's RESET on the copy of whoever pressed it.
        static void HearHome(GraphWriter writer, string name) => writer.Flow(Hear(writer, name, "home").trigger, CallHome(writer).assign);

        // With `vehicle`, the call goes to that one's graph on the same copy.
        internal static SetVariable CallHome(GraphWriter writer, ValueOutput vehicle = null) =>
            vehicle == null ? writer.Set(HomeTries, MostHomeTries) : writer.Set(HomeTries, MostHomeTries, vehicle);

        internal static ValueOutput IsTaken(GraphWriter writer, ValueOutput seat) =>
            writer.Either(writer.Read(typeof(BSSeat), "IsOccupiedByLocalPlayer", seat), writer.Read(typeof(BSSeat), "IsOccupiedByOther", seat));

        // A called vehicle waits while another stands on its place, and drops the call once someone sits in it. Two that stand on each other's places go together.
        static void GoHome(GraphWriter writer)
        {
            var isCalled = writer.When(writer.IsMore(writer.Get(HomeTries), 0f));
            writer.Flow(Resting.Every(writer, HomeEvery), isCalled.enter);
            ValueOutput root = writer.Get("root"), body = writer.Get("body");
            var spot = writer.Read(typeof(Transform), "position", writer.Get("home"));
            var turn = writer.Read(typeof(Transform), "rotation", writer.Get("home"));
            var turned = writer.Call(typeof(Quaternion), "Angle", new[] { typeof(Quaternion), typeof(Quaternion) }, null, writer.Read(typeof(Transform), "rotation", root), turn).result;
            var isHome = writer.Both(writer.IsMore(AtHome, Apart(root)), writer.IsMore(StandsStraight, turned));
            var over = writer.When(writer.Either(IsTaken(writer, writer.Get("seat")), isHome));
            writer.Flow(isCalled.ifTrue, over.enter);
            writer.InOrder(over.ifTrue, writer.Set(HomeTries, 0f));

            var blocked = writer.When(Enumerable.Range(0, Vehicles.Length - 1).Select(index => writer.Item(writer.Get(Others), index))
                .Select(other => writer.Both(writer.IsMore(PlaceTaken, Apart(writer.Read(typeof(GameObject), "transform", other))), writer.Not(writer.IsMore(writer.GetFrom(other, HomeTries), 0f))))
                .Aggregate(writer.Either));
            writer.Flow(over.ifFalse, blocked.enter);
            var free = writer.When(writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", body)));
            writer.Flow(writer.InOrder(blocked.ifFalse, writer.Set(HomeTries, writer.Subtract(writer.Get(HomeTries), 1f)), TakeOwnership(writer)), free.enter);
            var still = writer.InOrder(free.ifTrue, writer.Write(typeof(Rigidbody), "linearVelocity", body, Vector3.zero), writer.Write(typeof(Rigidbody), "angularVelocity", body, Vector3.zero));
            writer.InOrder(Resting.Joined(writer, still, free.ifFalse), Homecoming.Place(writer, root, body, spot, turn));

            ValueOutput Apart(ValueOutput place) => writer.Length(writer.Less(writer.Read(typeof(Transform), "position", place), spot));
        }

        [MenuItem("Tools/Test Field/Experiments/Fit Way Home")]
        public static void FitWayHome()
        {
            var scene = SceneManager.GetActiveScene();
            var vehicles = InScene(scene);
            foreach (var vehicle in vehicles)
            {
                var variables = vehicle.GetComponent<Variables>().declarations;
                variables.Set(Others, vehicles.Where(other => other != vehicle).ToList());
                variables.Set(HomeTries, 0f);
                EditorUtility.SetDirty(vehicle);
            }
            CartTrial.NoticeVehicles(vehicles);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static List<GameObject> InScene(Scene scene)
        {
            var found = SoundFitter.All<BSSyncedObject>(scene).Select(synced => synced.gameObject).Where(item => Vehicles.Contains(item.name)).OrderBy(item => item.name).ToList();
            if (found.Count != Vehicles.Length) throw new InvalidOperationException($"Found {found.Count} of the {Vehicles.Length} vehicles ({string.Join(", ", Vehicles)}). Run Park Carts and Build Boat first, or correct their names.");
            return found;
        }

        // Who rides, or how to get on: worked out on the page.
        static void HearLabel(GraphWriter writer, string name)
        {
            var heard = Hear(writer, name, "label");
            writer.Flow(heard.trigger, writer.Write(typeof(TMP_Text), "text", writer.Get("label"), Unquoted(writer, heard)).assign);
        }

        static void HearSticks(GraphWriter writer)
        {
            var stick = writer.Add(new OnControllerAxisUpdate());
            foreach (var (hand, way) in ByHand(writer, stick.trigger, stick.handSide))
                writer.InOrder(way, writer.Set(hand + "StickX", stick.xAxis), writer.Set(hand + "StickY", stick.yAxis));
        }

        static void HearTriggers(GraphWriter writer)
        {
            var trigger = writer.Add(new OnTriggerAxisUpdate());
            foreach (var (hand, way) in ByHand(writer, trigger.trigger, trigger.handSide)) writer.InOrder(way, writer.Set(hand + "Trigger", trigger.triggerValue));
        }

        static void HearGrips(GraphWriter writer)
        {
            var pressed = writer.Add(new OnControllerButtonPressed());
            Grip(pressed.trigger, pressed.buttonType, pressed.handSide, 1f);
            var released = writer.Add(new OnControllerButtonReleased());
            Grip(released.trigger, released.buttonType, released.handSide, 0f);

            // A controller's grip, or the grab action any device sends.
            void Grip(ControlOutput heard, ValueOutput button, ValueOutput side, float held)
            {
                var grips = writer.When(writer.Either(writer.IsSame(button, (int)ButtonType.GRIP), writer.IsSame(button, (int)ButtonType.GRAB_ACTION)));
                writer.Flow(heard, grips.enter);
                foreach (var (hand, way) in ByHand(writer, grips.ifTrue, side)) writer.InOrder(way, writer.Set(hand + "Grip", held));
            }
        }

        // Every copy hears its own player's controller, so only the ridden one listens.
        static (string Hand, ControlOutput Way)[] ByHand(GraphWriter writer, ControlOutput from, ValueOutput side)
        {
            var mine = writer.When(writer.Get("riding"));
            writer.Flow(from, mine.enter);
            return Sides(writer, mine.ifTrue, side);
        }

        internal static (string Hand, ControlOutput Way)[] Sides(GraphWriter writer, ControlOutput from, ValueOutput side)
        {
            var left = writer.When(writer.IsSame(side, (int)HandSide.LEFT));
            writer.Flow(from, left.enter);
            return new[] { ("left", left.ifTrue), ("right", left.ifFalse) };
        }

        // A jump or a teleport takes the rider off without a word to the graph: the seat was taken and is empty again.
        static void NoticeLeaving(GraphWriter writer, string name, ControlOutput from)
        {
            var here = writer.Read(typeof(BSSeat), "IsOccupiedByLocalPlayer", writer.Get("seat"));
            var left = writer.When(writer.Both(writer.Get("riding"), writer.Both(writer.Get("seated"), writer.Not(here))));
            writer.Flow(from, left.enter);
            writer.Flow(left.ifFalse, writer.Set("seated", here).assign);
            TellLeft(writer, name, Neutral(writer, writer.InOrder(left.ifTrue, writer.Set("riding", false), writer.Set("seated", false))));
        }

        // The seat uses its exit however a rider leaves, a jump or a stun included, so it holds a checked spot all through the ride.
        static void KeepExitSafe(GraphWriter writer, ControlOutput from)
        {
            var now = writer.Read(typeof(Time), "time", null);
            var due = writer.When(writer.Both(writer.Get("seated"), writer.IsMore(now, writer.Get("exitDue"))));
            writer.Flow(from, due.enter);
            ChooseExit(writer, writer.InOrder(due.ifTrue, writer.Set("exitDue", writer.Plus(now, ExitCheckSeconds))));
        }

        static void TellLeft(GraphWriter writer, string name, ControlOutput from)
        {
            var tell = writer.Add(new SendPageMessage());
            writer.Feed(CallOf(writer, name, "left"), tell.message);
            writer.Flow(from, tell.inputTrigger);
        }
    }
}
