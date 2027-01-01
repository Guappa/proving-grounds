using System;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using BS;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Area 10: a one-seat boat on two floats, to try two of the kit's unproven claims: a ride that rights itself and one that stops at the shore.
    public static class TestBoat
    {
        internal const string BoatName = "Boat";
        const string RootName = "TestBoat", BoatModel = "TestBoat", FarModel = "TestBoatFar";
        // About 15 m on a Quest.
        const float FarFromHeight = 0.085f;
        const float WaterLevel = -0.15f, Signs = 81.4f;
        const int WaterLayer = 4;

        // The boat's own middle lies in the still water's surface.
        const float FloatRadius = 0.2f, FloatAcross = 0.5f, FloatHalf = 1.24f, Floor = 0.28f, DeckWidth = 1.3f, DeckLength = 2f;
        const float LiftAcross = 0.5f, LiftAlong = 0.85f, MostLift = 2.5f, BobDamping = 4.9f, DeepestLook = 3f;

        internal const float TopSpeed = 2.5f, BurstSpeed = 5f;
        const float BackSpeed = 1.2f, SpeedsUp = 1.6f, BurstsUp = 3f, Brake = 6f, SpeedGain = 12f, MostLag = 1f, SideHold = 3f, TurnRate = 0.8f, TurnGain = 4f;
        // The nose is felt for from above, as a ray that starts inside a volume does not see it.
        const float NoseAlong = 1.2f, NoseAbove = 1.5f, NoseReach = 2.5f;
        // Never faster than it can still stop from before the pool's edge.
        const float SeesAhead = 6f, StopsShort = 1.7f, ShoreBrake = 4f;

        const float RightsFrom = 4f, RightingPull = 28f, RightingDamping = 3f, FullPullFrom = 30f, TippedFrom = 60f, SlowTurn = 0.5f, SlowSeconds = 1f;
        const float TipHop = 3f, TipSpin = 5f, TipSeconds = 0.7f;
        const float ReadEverySeconds = 0.1f, CountsAsTipped = 30f, CountsAsLevel = 8f;

        internal static readonly OutlineShadows.Water Pool = new OutlineShadows.Water { Middle = new Vector2(-19f, 89f), HalfSize = new Vector2(14f, 6f), Level = WaterLevel };

        static int ShoreLayer => LayerMask.NameToLayer("UserLayer15");

        [MenuItem("Tools/Test Field/Experiments/Build Boat")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            var shore = ExperimentParts.Child(root, "Shore", new Vector3(-7.55f, -0.35f, 89f));
            shore.layer = ShoreLayer;
            var box = shore.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(5.1f, 1.3f, 12f);

            var variables = Boat(root);
            var (value, line) = ExperimentParts.Readout(root, "Tilt readout", new Vector3(-14.2f, 0f, Signs), 0f, "THE BOAT'S TILT", "0°", "Press TIP to turn it over");
            variables.Set("valueText", value);
            variables.Set("lineText", line);
            var console = ControlParts.Console(root, "TipConsole", new Vector3(-12.35f, 0f, Signs), 0.46f, new[] { 0f });
            var tip = ControlParts.Button(console, "Tip", "TIP THE BOAT", 0f, "amber", ControlMeshes.Icon.Reset);
            variables.Set("button", tip.Target);
            variables.Set("cap", tip.Cap);
            ExperimentParts.Note(root, "Note", new Vector3(-16.1f, 0f, Signs), 0f, "10 BOAT",
                "Space or jump to get off.\n" + Mounts.HowToDrive + "\n" +
                "It should stop by itself before the pool's edges and right itself when tipped.",
                ExperimentParts.NotProven,
                "Righting itself and stopping at the shore. Note a boat that stays over, spins, or runs aground.");
        });

        [MenuItem("Tools/Test Field/Experiments/Refresh Boat Graph")]
        public static void Refresh() => Graph();

        static VariableDeclarations Boat(Transform root)
        {
            var boat = Mounts.Body(root, BoatName, new Vector3(-12f, WaterLevel, 85.4f), RigidbodyConstraints.None);
            // Bow to the deep end.
            var turned = Quaternion.Euler(0f, 270f, 0f);
            boat.transform.localRotation = turned;
            root.Find(BoatName + "Home").localRotation = turned;
            foreach (var hand in new[] { -1f, 1f })
            {
                var side = boat.AddComponent<CapsuleCollider>();
                side.direction = 2;
                side.radius = FloatRadius;
                side.height = 2f * FloatHalf;
                side.center = Vector3.right * (hand * FloatAcross);
                side.sharedMaterial = Mounts.Sliding();
            }
            Box(new Vector3(0f, Floor - 0.04f, 0f), new Vector3(DeckWidth, 0.08f, DeckLength));
            Box(new Vector3(0f, Floor + 0.18f, -0.33f), new Vector3(0.5f, 0.36f, 0.5f));
            boat.GetComponent<Rigidbody>().centerOfMass = Vector3.zero;

            var look = ExperimentParts.Child(boat.transform, "Look", Vector3.zero).transform;
            VehicleModels.Add(look, BoatModel);
            FitLevels(look);
            OutlineShadows.AddTo(look.gameObject, water: Pool);

            var variables = boat.GetComponent<Variables>().declarations;
            // Over the pool's edge when moored beside it, over the water anywhere else.
            RiderPost.Fit(look, variables, BoatModel, BoatName, Floor, new Vector3(-1.25f, 0.3f, 0f), new Pose(new Vector3(-0.435f, 0.519f, -0.08f), Quaternion.Euler(6.5f, 90f, 0f)));
            variables.Set("overWater", true);
            foreach (var state in new[] { "wet", "shallow", "tip", "over" }) variables.Set(state, false);
            foreach (var number in new[] { "slowFor", "holdUntil", "overSince", "pace" }) variables.Set(number, 0f);
            variables.Set("ahead", Vector3.forward);
            ExperimentParts.Run(boat, Graph());
            return variables;

            void Box(Vector3 centre, Vector3 size)
            {
                var solid = boat.AddComponent<BoxCollider>();
                solid.center = centre;
                solid.size = size;
                solid.sharedMaterial = Mounts.Sliding();
            }
        }

        public static void FitLevels(Transform look)
        {
            var far = look.Find(FarModel);
            if (far == null) far = VehicleModels.Part(look, BoatModel, FarModel, FarModel);
            var near = look.Cast<Transform>().Where(part => part != far && part.name.StartsWith(BoatModel)).Select(part => part.GetComponent<Renderer>()).Where(part => part != null).ToArray();
            VehicleModels.SetLevels(look, FarFromHeight, near, far);
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/TestBoat.asset");
            Mounts.WriteRide(writer, BoatName);
            Steps(writer);
            HearTip(writer);
            Read(writer);
            ControlParts.SinkWhenPressed(writer, "button", "cap");
            return writer.Save();
        }

        // Wherever this copy moves by physics it floats, ridden and owned or not: a moment of neither, as the rider gets off, would let it sink.
        static void Steps(GraphWriter writer)
        {
            var step = writer.Add(new FixedUpdate());
            var moves = writer.When(writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", writer.Get("body"))));
            writer.Flow(step.trigger, moves.enter);
            var parts = writer.Add(new Sequence { outputCount = 4 });
            writer.Flow(moves.ifTrue, parts.enter);
            Float(writer, parts.multiOutputs[0]);
            Drive(writer, parts.multiOutputs[1]);
            TipOver(writer, parts.multiOutputs[2]);
            Right(writer, parts.multiOutputs[3]);
        }

        // Each corner is held up by how deep it lies in any water, so the boat sits, tips and comes to rest as the water lies.
        static void Float(GraphWriter writer, ControlOutput from)
        {
            ValueOutput body = writer.Get("body"), root = writer.Get("root");
            var weight = Mounts.Kilograms * 9.81f / 4f;
            var dry = writer.Set("wet", false);
            writer.Flow(from, dry.assign);
            var next = new[] { dry.assigned };
            foreach (var along in new[] { LiftAlong, -LiftAlong })
                foreach (var across in new[] { -LiftAcross, LiftAcross })
                {
                    var corner = writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(Vector3) }, root, new Vector3(across, 0f, along)).result;
                    var water = writer.RayDown(writer.Sum(corner, Vector3.up * DeepestLook), DeepestLook + FloatRadius, 1 << WaterLayer);
                    water.inputParameters[5].SetDefaultValue(QueryTriggerInteraction.Collide);
                    foreach (var way in next) writer.Flow(way, water.enter);
                    var lies = writer.When(water.result);
                    writer.Flow(water.exit, lies.enter);
                    var deep = writer.Subtract(Up(writer, writer.Read(typeof(RaycastHit), "point", water.outputParameters[2])), Up(writer, corner));
                    var held = Between(writer, writer.Plus(writer.Over(deep, FloatRadius), 1f), 0f, MostLift);
                    var falls = Up(writer, writer.Call(typeof(Rigidbody), "GetPointVelocity", new[] { typeof(Vector3) }, body, corner).result);
                    var lift = writer.Scaled(Vector3.up, writer.Subtract(writer.Times(held, weight), writer.Times(falls, BobDamping * Mounts.Kilograms / 4f)));
                    var push = writer.Call(typeof(Rigidbody), "AddForceAtPosition", new[] { typeof(Vector3), typeof(Vector3), typeof(ForceMode) }, body, lift, corner, ForceMode.Force);
                    next = new[] { writer.InOrder(lies.ifTrue, writer.Set("wet", true), push), lies.ifFalse };
                }
        }

        // Forward is cut while the nose is over the shore; turning and backing out stay free.
        // A seated rider's body hangs down to the floor in shallow water and drags, so the push follows a speed that builds up, not a set force.
        static void Drive(GraphWriter writer, ControlOutput from)
        {
            ValueOutput body = writer.Get("body"), root = writer.Get("root");
            var ahead = writer.Read(typeof(Vector3), "normalized", Flat(writer, writer.Read(typeof(Transform), "forward", root)));
            var nose = writer.Sum(writer.Read(typeof(Transform), "position", root), writer.Scaled(writer.Get("ahead"), writer.Times(Mounts.Scale(writer), NoseAlong)), Vector3.up * NoseAbove);
            var shore = writer.RayDown(nose, NoseReach, 1 << ShoreLayer);
            shore.inputParameters[5].SetDefaultValue(QueryTriggerInteraction.Collide);
            var afloat = writer.When(writer.Get("wet"));
            var edge = writer.Ray(writer.Read(typeof(Transform), "position", root), writer.Get("ahead"), SeesAhead, 1 | 1 << ShoreLayer);
            edge.inputParameters[5].SetDefaultValue(QueryTriggerInteraction.Collide);
            writer.Flow(writer.InOrder(from, writer.Set("ahead", ahead), shore, writer.Set("shallow", shore.result), edge), afloat.enter);

            var pull = Mounts.Forward(writer);
            var bursts = Mounts.SpeedingUp(writer);
            var room = writer.Subtract(writer.Read(typeof(RaycastHit), "distance", edge.outputParameters[2]), writer.Times(Mounts.Scale(writer), StopsShort));
            var most = writer.Choose(writer.Get("shallow"), 0f, writer.Choose(edge.result, writer.Maths("Sqrt", writer.Maths("Max", writer.Times(room, 2f * ShoreBrake), 0f)), BurstSpeed));
            var forward = writer.Maths("Min", writer.Product(pull, writer.Choose(bursts, BurstSpeed, TopSpeed)), most);
            var wanted = writer.Choose(writer.IsMore(pull, 0f), forward, writer.Times(pull, BackSpeed));
            var speed = writer.Read(typeof(Rigidbody), "linearVelocity", body);
            var right = writer.Call(typeof(Vector3), "Cross", new[] { typeof(Vector3), typeof(Vector3) }, null, Vector3.up, writer.Get("ahead")).result;
            var along = writer.Dot(speed, writer.Get("ahead"));
            var near = writer.Plus(along, Between(writer, writer.Subtract(writer.Get("pace"), along), -MostLag, MostLag));
            var stops = writer.Either(Mounts.Braking(writer), writer.IsMore(along, most));
            var change = writer.Choose(stops, Brake, writer.Choose(bursts, BurstsUp, SpeedsUp));
            var pace = writer.Call(typeof(Mathf), "MoveTowards", new[] { typeof(float), typeof(float), typeof(float) }, null, near, wanted, writer.Product(writer.Read(typeof(Time), "fixedDeltaTime"), change)).result;
            var drive = writer.Times(writer.Subtract(writer.Get("pace"), along), SpeedGain);
            var push = writer.Sum(writer.Scaled(writer.Get("ahead"), drive), writer.Scaled(right, writer.Times(writer.Dot(speed, right), -SideHold)));
            var turn = writer.Times(Mounts.Turn(writer), TurnRate);
            var yaw = writer.Times(writer.Subtract(turn, Up(writer, writer.Read(typeof(Rigidbody), "angularVelocity", body))), TurnGain);
            writer.InOrder(afloat.ifTrue, writer.Set("pace", pace), Force(writer, "AddForce", push, ForceMode.Acceleration), Force(writer, "AddTorque", writer.Scaled(Vector3.up, yaw), ForceMode.Acceleration));
        }

        static void TipOver(GraphWriter writer, ControlOutput from)
        {
            var asked = writer.When(writer.Get("tip"));
            writer.Flow(from, asked.enter);
            writer.InOrder(asked.ifTrue, writer.Set("tip", false), writer.Set("holdUntil", writer.Plus(writer.Read(typeof(Time), "time"), TipSeconds)),
                Force(writer, "AddForce", Vector3.up * TipHop, ForceMode.VelocityChange),
                Force(writer, "AddTorque", writer.Scaled(writer.Get("ahead"), TipSpin), ForceMode.VelocityChange));
        }

        // At full pull even upside down, where the floats hold a boat as steady as they do upright; if it still lies there, it is set upright on its heading.
        static void Right(GraphWriter writer, ControlOutput from)
        {
            ValueOutput body = writer.Get("body"), root = writer.Get("root");
            var tilt = Tilt(writer);
            var free = writer.IsMore(writer.Read(typeof(Time), "time"), writer.Get("holdUntil"));
            var leans = writer.When(writer.Both(free, writer.IsMore(tilt, RightsFrom)));
            writer.Flow(from, leans.enter);
            var spin = writer.Read(typeof(Rigidbody), "angularVelocity", body);
            var toward = writer.Call(typeof(Vector3), "Cross", new[] { typeof(Vector3), typeof(Vector3) }, null, writer.Read(typeof(Transform), "up", root), Vector3.up).result;
            var strength = Between(writer, writer.Times(tilt, RightingPull / FullPullFrom), 0f, RightingPull);
            var pull = writer.Sum(writer.Scaled(writer.Read(typeof(Vector3), "normalized", toward), strength), writer.Scaled(Flat(writer, spin), -RightingDamping));
            var stuck = writer.Both(writer.IsMore(tilt, TippedFrom), writer.IsMore(SlowTurn, writer.Length(spin)));
            var slowFor = writer.Choose(stuck, writer.Plus(writer.Get("slowFor"), writer.Read(typeof(Time), "fixedDeltaTime")), 0f);
            var stays = writer.When(writer.IsMore(writer.Get("slowFor"), SlowSeconds));
            writer.Flow(writer.InOrder(leans.ifTrue, Force(writer, "AddTorque", pull, ForceMode.Acceleration), writer.Set("slowFor", slowFor)), stays.enter);
            var upright = writer.Call(typeof(Quaternion), "LookRotation", new[] { typeof(Vector3), typeof(Vector3) }, null, writer.Get("ahead"), Vector3.up).result;
            writer.InOrder(stays.ifTrue, writer.Set("slowFor", 0f), writer.Call(typeof(Rigidbody), "MoveRotation", new[] { typeof(Quaternion) }, body, upright));
        }

        // Nobody is ever tipped out: with someone in the seat the button does nothing.
        static void HearTip(GraphWriter writer)
        {
            var click = writer.Add(new OnClick());
            writer.Feed(writer.Get("button"), click.banterPlayerEvents);
            var seat = writer.Get("seat");
            var taken = writer.Either(writer.Read(typeof(BSSeat), "IsOccupiedByLocalPlayer", seat), writer.Read(typeof(BSSeat), "IsOccupiedByOther", seat));
            var empty = writer.When(writer.Not(taken));
            writer.Flow(click.trigger, empty.enter);
            writer.InOrder(empty.ifTrue, writer.Call(typeof(BSSyncedObject), "_TakeOwnership", Type.EmptyTypes, writer.Get("sync")), writer.Set("tip", true));
        }

        // Read from how the boat lies, so every player's board shows the same.
        static void Read(GraphWriter writer)
        {
            var now = writer.Read(typeof(Time), "time");
            var tilt = Tilt(writer);
            var after = writer.Add(new Sequence { outputCount = 2 });
            writer.Flow(writer.InOrder(Resting.Every(writer, ReadEverySeconds), Say("valueText", writer.Reading("", tilt, "°"))), after.enter);
            var tips = writer.When(writer.Both(writer.Not(writer.Get("over")), writer.IsMore(tilt, CountsAsTipped)));
            writer.Flow(after.multiOutputs[0], tips.enter);
            writer.InOrder(tips.ifTrue, writer.Set("over", true), writer.Set("overSince", now), Say("lineText", "Tipped over"));
            var rights = writer.When(writer.Both(writer.Get("over"), writer.IsMore(CountsAsLevel, tilt)));
            writer.Flow(after.multiOutputs[1], rights.enter);
            var took = writer.Call(typeof(string), "Concat", new[] { typeof(string), typeof(string) }, null, "Righted itself in ", writer.OneDecimal(writer.Subtract(now, writer.Get("overSince")), " s")).result;
            writer.InOrder(rights.ifTrue, writer.Set("over", false), Say("lineText", took));

            Unit Say(string text, object words) => writer.Write(typeof(TMP_Text), "text", writer.Get(text), words);
        }

        static InvokeMember Force(GraphWriter writer, string kind, object force, ForceMode mode) =>
            writer.Call(typeof(Rigidbody), kind, new[] { typeof(Vector3), typeof(ForceMode) }, writer.Get("body"), force, mode);

        static ValueOutput Tilt(GraphWriter writer) =>
            writer.Call(typeof(Vector3), "Angle", new[] { typeof(Vector3), typeof(Vector3) }, null, writer.Read(typeof(Transform), "up", writer.Get("root")), Vector3.up).result;

        static ValueOutput Up(GraphWriter writer, ValueOutput vector) => writer.Read(typeof(Vector3), "y", vector);

        static ValueOutput Flat(GraphWriter writer, ValueOutput vector) =>
            writer.Call(typeof(Vector3), "ProjectOnPlane", new[] { typeof(Vector3), typeof(Vector3) }, null, vector, Vector3.up).result;

        static ValueOutput Between(GraphWriter writer, ValueOutput value, float low, float high) =>
            writer.Call(typeof(Mathf), "Clamp", new[] { typeof(float), typeof(float), typeof(float) }, null, value, low, high).result;
    }
}
