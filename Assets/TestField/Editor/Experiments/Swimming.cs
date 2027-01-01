using System;
using System.Linq;
using BS;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TestField.Building
{
    // Swimming in any box of water: one graph on each player's own machine floats them, lets them hang at any depth, swims them by hand, stick or keys and lifts them out at an edge when they ask.
    public static class Swimming
    {
        internal const string RootName = "Swimming", Wet = "wet";
        const string VolumeName = "Water", Player = "player", Size = "size";
        const int WaterLayer = 4;
        // The box ends at the still water's surface: that is where the graph finds it.
        static readonly Bounds PoolWater = Box(new Vector3(-33f, -2.65f, 83f), new Vector3(-5f, -0.15f, 95f));
        // From the pool's middle: past its corners by more than anyone runs between two looks.
        const float NearMetres = 26f;

        // Every length, speed and push here is a full-size player's. The SDK gives a player gravity, reach and speed in step with their size, so all of it goes with that too.
        // How far above and below the head water is looked for, and the most of a player that may stand out of it while it carries them.
        const float LookUp = 10f, LookDown = 1.3f, Wading = 0.65f;
        // Eyes float this far over the water. The speeds are metres a second, the springs and brakes shares a second.
        const float EyesOver = 0.2f, FloatSpring = 3f, RiseBrake = 2.5f, SinkSpring = 30f, LeapBrake = 6f, MostLift = 25f;
        // The surface holds a player down to the first depth and lets go of them by the second.
        const float HeldTo = 0.15f, FreeFrom = 0.4f, DriftUp = 0.015f;
        // One drag every way, so a stroke glides alike up, down and along: gentle when slow, firm when fast.
        const float SlowDrag = 0.3f, FastDrag = 0.3f;
        // Falling in carries a player under, and the water brings them back up once unless they swim.
        const float PlungeDrag = 3f, PlungeEnds = -0.3f, SurfacingRise = 0.7f, SurfacingShare = 2f;
        // The stick and the keys push where the player looks. The aim lies over the 2 m/s they settle at, as the drag takes the rest. Near the surface only a look well down dives.
        const float DriveAim = 2.3f, DriveShare = 6f, MostDrive = 3.6f, DriveFrom = 0.2f, SideBrake = 1f, DivesBelow = -0.4f, UnderFrom = 0.15f;
        const float RiseAim = 1.4f, RiseShare = 4f, MostRise = 5f;
        // A hand pushes with the way it moves back and down past the body, and its sweep outwards drives forward as a slanted palm does. Forwards, upwards and inwards it comes back for nothing.
        const float SlowestPull = 0.25f, FullPull = 0.75f, PushForPull = 2.2f, DownShare = 0.5f, SweepShare = 0.6f, FastestStroke = 2.6f, StrokeFades = 1f;
        // Feet on the floor grip it and stop a swimmer, so the water lifts them off it. With the eyes this far over the water the floor carries the player, who walks.
        const float FloorReach = 0.15f, WalksOver = 0.25f, OffFloor = 0.3f, OffFloorShare = 8f, MostOffFloor = 8f;
        const string Torso = "torso", Ball = "ball", WalkingBall = "LocoBall", Takes = "takes", Plunges = "plunges", Surfaces = "surfaces";
        const string StickX = "stickX", StickZ = "stickZ", KeyX = "keyX", KeyZ = "keyZ", Rises = "rises", JumpedAt = "jumpedAt", Steers = "steers", AtRim = "atRim", OnFloor = "onFloor", StepFor = "stepFor";
        // PlayerSounds.cs reads these.
        internal const string Drive = "drive", Under = "under", Speed = "speed", Effort = "Effort";
        // page/src/swimKeys.ts sends these: no graph hears a keyboard.
        const string KeyXMessage = "Swim:x", KeyZMessage = "Swim:z", KeyUpMessage = "Swim:up";
        const string BodyTag = "BSLocalCharacter";
        const int BodyLayer = 23;
        const float BodyReach = 2f;
        // Getting off a seat swings the hands and jerks the head, which is no stroke and no swimming at an edge.
        const float SettlesIn = 0.5f;
        // Getting out is asked for: by swimming on at the edge this long, by a jump there or by a hand that keeps hold of it.
        // A small player looks for the edge from over the deck too, so the least is in metres.
        const float EdgeAhead = 0.9f, EdgeAbove = 0.6f, EdgeAboveLeast = 0.3f, KeepsOnSeconds = 0.4f, JumpCounts = 0.3f, GripSeconds = 0.25f, GripReach = 0.15f;
        const int GrabbableLayer = 20;
        // One even lift until the feet are this far over the edge, in metres at every size as the deck grips feet that touch it, so the eyes stay near standing height.
        const float ClimbSeconds = 3f, ClimbSpeed = 1.2f, ClimbShare = 6f, ClimbBrake = 15f, StepShare = 10f, FeetClear = 0.02f, StepSpeed = 1.6f, StepSeconds = 0.9f, StepPastHand = 0.5f;
        // Only eyes this near the surface ask to get out: a diver at a wall stays down, and can go through a doorway in it.
        const float ClimbsUnder = 0.4f;
        // A longer step than this at once is a teleport, for the body and for a hand: neither may push.
        const float TeleportMetres = 0.5f, Smoothing = 0.35f;
        // Every layer players can stand on (the SDK's layers page).
        const int Ground = 1 << 0 | 1 << 3 | 0x7F << 6;
        const string Grips = "Grips", GripsSince = "GripsSince";
        static readonly string[] Hands = { "left", "right" };

        [MenuItem("Tools/Test Field/Experiments/Build Swimming")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            var volume = ExperimentParts.Child(root, VolumeName, PoolWater.center);
            volume.layer = WaterLayer;
            var box = volume.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = PoolWater.size;
            Fill(ExperimentParts.Run(root.gameObject, Graph()));
            ExperimentParts.Note(root, "Note", new Vector3(-10.5f, 0f, 81.4f), 0f, "10 SWIMMING", Words, ExperimentParts.NotProven, OpenWords);
        });

        const string Words = "Swim where you look, with your hands, the stick or W, A, S and D. Stop and you stay at that depth.\n" +
            "Hold jump to rise. To get out, hold on to the edge, jump there or keep swimming at it.";
        const string OpenWords = "How strokes, glide and staying at a depth feel in a headset. Note a drift, a jerk, or a stroke that does nothing.";

        // Run after adding a seat: nobody floats out of one they sit in.
        [MenuItem("Tools/Test Field/Experiments/Refresh Swimming")]
        public static void Refresh()
        {
            var root = GameObject.Find(RootName);
            if (root == null) throw new InvalidOperationException($"No {RootName} in the open scene: run Build Swimming first.");
            Graph();
            Fill(Variables.Object(root));
            Tell(root, "Text", Words);
            Tell(root, "Open", OpenWords);
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        static void Tell(GameObject root, string part, string words)
        {
            var text = root.transform.Find($"Note/{part}").GetComponent<TextMeshPro>();
            text.text = words;
            EditorUtility.SetDirty(text);
        }

        // Run it again after adding a seat.
        internal static void KnowSeats()
        {
            var root = GameObject.Find(RootName);
            KnowSeats(Variables.Object(root));
            EditorUtility.SetDirty(root.GetComponent<Variables>());
        }

        static void KnowSeats(VariableDeclarations variables) => variables.Set("seats", Mounts.EverySeat());

        static void Fill(VariableDeclarations variables)
        {
            KnowSeats(variables);
            foreach (var state in new[] { Wet, "seated", "swims", Plunges, Surfaces, Rises, Steers, Takes, OnFloor }) variables.Set(state, false);
            variables.Set(Player, GameObject.Find(PlayerSize.Root));
            variables.Set(Size, PlayerSize.OwnSize);
            variables.Set(Torso, null);
            variables.Set(Ball, null);
            foreach (var number in new[] { "surface", "climbLeft", "edge", "settledAt", StickX, StickZ, KeyX, KeyZ, JumpedAt, AtRim, StepFor, Under }) variables.Set(number, 0f);
            foreach (var vector in new[] { "lastHead", Speed, "way", Drive }) variables.Set(vector, Vector3.zero);
            foreach (var hand in Hands)
            {
                variables.Set(hand, Hand(hand));
                variables.Set(hand + "Was", Vector3.zero);
                variables.Set(hand + "WasSeen", Vector3.zero);
                variables.Set(hand + Grips, false);
                foreach (var number in new[] { GripsSince, Effort }) variables.Set(hand + number, 0f);
            }
        }

        // The hands that already stir the pool.
        static Transform Hand(string side)
        {
            var name = side == "left" ? "Left hand" : "Right hand";
            var hand = GameObject.Find("AltPlayPlayers/" + name);
            if (hand == null) throw new InvalidOperationException($"No '{name}' under AltPlayPlayers: swimming needs it to feel a stroke.");
            return hand.transform;
        }

        static Bounds Box(Vector3 low, Vector3 high)
        {
            var box = new Bounds();
            box.SetMinMax(low, high);
            return box;
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/Swimming.asset");
            HearStick(writer);
            HearKeys(writer);
            HearButtons(writer);
            Float(writer);
            Stroke(writer);
            return writer.Save();
        }

        // The sounds of the water rest and wake with the swimmer.
        internal static ControlOutput FramesByWater(GraphWriter writer, ValueOutput goesOn) => Resting.Frames(writer, NearMetres, goesOn, PoolWater.center);

        static ValueOutput Settled(GraphWriter writer) => writer.IsMore(writer.Read(typeof(Time), "time"), writer.Get("settledAt"));

        static ValueOutput InOwnSize(GraphWriter writer, ValueOutput vector) => writer.Scaled(vector, writer.Over(1f, writer.Get(Size)));

        static ValueOutput Sized(GraphWriter writer, object length) => writer.Product(writer.Get(Size), length);

        static void HearStick(GraphWriter writer)
        {
            var stick = writer.Add(new OnControllerAxisUpdate());
            var isWalking = writer.When(writer.IsSame(stick.handSide, (int)HandSide.LEFT));
            writer.Flow(stick.trigger, isWalking.enter);
            writer.InOrder(isWalking.ifTrue, writer.Set(StickX, stick.xAxis), writer.Set(StickZ, stick.yAxis));
        }

        static void HearKeys(GraphWriter writer)
        {
            foreach (var (message, key) in new[] { (KeyXMessage, KeyX), (KeyZMessage, KeyZ) })
            {
                var heard = Mounts.HearId(writer, message);
                writer.InOrder(heard.trigger, writer.Set(key, Mounts.Number(writer, heard)));
            }
            var up = Mounts.HearId(writer, KeyUpMessage);
            var isDown = writer.When(writer.IsMore(Mounts.Number(writer, up), 0.5f));
            writer.Flow(up.trigger, isDown.enter);
            Jump(writer, isDown.ifTrue);
            writer.InOrder(isDown.ifFalse, writer.Set(Rises, false));
        }

        static void Jump(GraphWriter writer, ControlOutput from) => writer.InOrder(from, writer.Set(Rises, true), writer.Set(JumpedAt, writer.Read(typeof(Time), "time")));

        // The jump is A in VR and on a gamepad, and comes from either side; a grip comes from any kind of hand.
        static void HearButtons(GraphWriter writer)
        {
            var pressed = writer.Add(new OnControllerButtonPressed());
            var released = writer.Add(new OnControllerButtonReleased());
            var jumps = writer.When(writer.IsSame(pressed.buttonType, (int)ButtonType.PRIMARY));
            writer.Flow(pressed.trigger, jumps.enter);
            Jump(writer, jumps.ifTrue);
            var stops = writer.When(writer.IsSame(released.buttonType, (int)ButtonType.PRIMARY));
            writer.Flow(released.trigger, stops.enter);
            writer.InOrder(stops.ifTrue, writer.Set(Rises, false));
            var (otherPress, otherRelease) = (jumps.ifFalse, stops.ifFalse);
            foreach (var hand in Hands)
            {
                var side = (int)(hand == "left" ? HandSide.LEFT : HandSide.RIGHT);
                var grips = writer.When(writer.Both(writer.IsSame(pressed.buttonType, (int)ButtonType.GRAB_ACTION), writer.IsSame(pressed.handSide, side)));
                writer.Flow(otherPress, grips.enter);
                writer.InOrder(grips.ifTrue, writer.Set(hand + Grips, true), writer.Set(hand + GripsSince, writer.Read(typeof(Time), "time")));
                var letsGo = writer.When(writer.Both(writer.IsSame(released.buttonType, (int)ButtonType.GRAB_ACTION), writer.IsSame(released.handSide, side)));
                writer.Flow(otherRelease, letsGo.enter);
                writer.InOrder(letsGo.ifTrue, writer.Set(hand + Grips, false));
                (otherPress, otherRelease) = (grips.ifFalse, letsGo.ifFalse);
            }
        }

        static ValueOutput IsFlatScreen(GraphWriter writer) =>
            writer.Read(typeof(GameObject), "activeInHierarchy", writer.GetFrom(writer.Get(Player), PlayerSize.FlatScreen));

        // The body's own speed, as a head nods and ducks without swimming anywhere. Until the body is found the head's has to do.
        static ControlOutput ReadSpeed(GraphWriter writer, ControlOutput from, ValueOutput head, ValueOutput byHead)
        {
            var isKnown = writer.Add(new NullCheck());
            writer.Feed(writer.Get(Torso), isKnown.input);
            writer.Flow(from, isKnown.enter);
            var byBody = writer.Set(Speed, InOwnSize(writer, writer.Read(typeof(Rigidbody), "linearVelocity", writer.Get(Torso))));
            writer.Flow(isKnown.ifNotNull, byBody.assign);

            var isWet = writer.When(writer.Get(Wet));
            writer.Flow(writer.InOrder(isKnown.ifNull, writer.Set(Speed, byHead)), isWet.enter);
            var search = writer.Call(typeof(Physics), "OverlapSphere", new[] { typeof(Vector3), typeof(float), typeof(int) }, null, head, Sized(writer, BodyReach), 1 << BodyLayer);
            var part = writer.Add(new ForEach());
            writer.Feed(search.result, part.collection);
            writer.Flow(writer.InOrder(isWet.ifTrue, search), part.enter);
            var isBall = writer.When(writer.IsSame(writer.Read(typeof(Collider), "name", part.currentItem), WalkingBall));
            var isBody = writer.When(writer.Call(typeof(Component), "CompareTag", new[] { typeof(string) }, part.currentItem, BodyTag).result);
            writer.Flow(part.body, isBall.enter);
            writer.Flow(Resting.Joined(writer, writer.InOrder(isBall.ifTrue, writer.Set(Ball, part.currentItem)), isBall.ifFalse), isBody.enter);
            var body = writer.Read(typeof(Collider), "attachedRigidbody", part.currentItem);
            var moves = writer.Add(new NullCheck());
            writer.Feed(body, moves.input);
            writer.Flow(isBody.ifTrue, moves.enter);
            writer.InOrder(moves.ifNotNull, writer.Set(Torso, body));
            return Resting.Joined(writer, byBody.assigned, isWet.ifFalse, part.exit);
        }

        static void Float(GraphWriter writer)
        {
            var tick = TakeSteering(writer, Resting.TicksToo(writer, writer.Add(new FixedUpdate()).trigger));
            var eyes = writer.Add(new GetLocalUserState());
            var head = eyes.userPosition;
            var moved = InOwnSize(writer, writer.Less(head, writer.Get("lastHead")));
            var pace = writer.Call(typeof(Vector3), "Lerp", new[] { typeof(Vector3), typeof(Vector3), typeof(float) }, null, writer.Get(Speed),
                writer.Scaled(moved, writer.Over(1f, writer.Read(typeof(Time), "fixedDeltaTime"))), Smoothing).result;
            var byHead = writer.Choose(writer.IsMore(writer.Length(moved), TeleportMetres), Vector3.zero, pace);
            var sized = writer.InOrder(tick, writer.Set(Size, writer.GetFrom(writer.Get(Player), PlayerSize.Size)));
            var known = writer.InOrder(ReadSpeed(writer, sized, head, byHead), writer.Set("lastHead", head));

            var water = writer.Ray(writer.Sum(head, Vector3.up * LookUp), Vector3.down, writer.Plus(Sized(writer, LookDown), LookUp), 1 << WaterLayer);
            water.inputParameters[5].SetDefaultValue(QueryTriggerInteraction.Collide);
            writer.Flow(known, water.enter);
            var found = writer.When(writer.Get(Wet));
            writer.Flow(writer.InOrder(water.exit, writer.Set(Wet, water.result), writer.Set("seated", false),
                writer.Set("surface", writer.Read(typeof(Vector3), "y", writer.Read(typeof(RaycastHit), "point", water.outputParameters[2])))), found.enter);

            var seats = writer.Add(new ForEach());
            writer.Feed(writer.Get("seats"), seats.collection);
            writer.Flow(found.ifTrue, seats.enter);
            var sits = writer.When(writer.Read(typeof(BSSeat), "IsOccupiedByLocalPlayer", seats.currentItem));
            writer.Flow(seats.body, sits.enter);
            writer.InOrder(sits.ifTrue, writer.Set("seated", true), writer.Set("settledAt", writer.Plus(writer.Read(typeof(Time), "time"), SettlesIn)));

            var climbs = writer.When(writer.Both(writer.IsMore(writer.Get("climbLeft"), 0f), writer.Not(writer.Get("seated"))));
            writer.Flow(found.ifFalse, climbs.enter);
            writer.Flow(seats.exit, climbs.enter);
            Climb(writer, climbs.ifTrue);

            var under = writer.Over(writer.Subtract(writer.Get("surface"), Up(writer, head)), writer.Get(Size));
            var carried = writer.Both(writer.Get(Wet), writer.Both(writer.Not(writer.Get("seated")), writer.IsMore(under, -Wading)));
            var swims = writer.When(writer.Get("swims"));
            var fallsIn = writer.When(writer.Both(carried, writer.Not(writer.Get("swims"))));
            writer.Flow(climbs.ifFalse, fallsIn.enter);
            writer.Flow(writer.InOrder(Resting.Joined(writer, writer.InOrder(fallsIn.ifTrue, writer.Set(Plunges, true), writer.Set(Surfaces, true), writer.Set(Rises, false)), fallsIn.ifFalse), writer.Set("swims", carried)), swims.enter);

            var look = writer.Call(typeof(Quaternion), "op_Multiply", new[] { typeof(Quaternion), typeof(Vector3) }, null, eyes.userRotation, Vector3.forward).result;
            var ahead = writer.Read(typeof(Vector3), "normalized", Flat(writer, look));
            var aimed = Aim(writer, writer.Set(Under, under), swims.ifTrue, eyes.userRotation);
            var drive = Driven(writer);
            var push = Push(writer, writer.Sum(writer.Scaled(Vector3.up, Lift(writer, Up(writer, drive))), Flat(writer, writer.Sum(Drag(writer), drive))));
            var asks = writer.Either(writer.Get(Steers), writer.Get(Rises));
            var plunge = writer.Both(writer.Get(Plunges), writer.IsMore(PlungeEnds, Up(writer, writer.Get(Speed))));
            var surfacing = writer.Both(writer.Get(Surfaces), writer.Both(writer.Not(asks), writer.Either(writer.Get(Plunges), writer.IsMore(writer.Get(Under), HeldTo))));
            writer.Flow(writer.InOrder(aimed, writer.Set(Plunges, plunge), writer.Set(Surfaces, surfacing)), push.inputTrigger);
            AskOut(writer, push.outputTrigger, head, ahead);
        }

        // In the water the graph steers alone: the app's own steering would start and stop a swimmer at once, and its jump would answer the button that rises.
        static ControlOutput TakeSteering(GraphWriter writer, ControlOutput from)
        {
            var mine = writer.Either(writer.Both(writer.Get("swims"), writer.Not(Walks(writer))), writer.IsMore(writer.Get("climbLeft"), 0f));
            var changes = writer.When(writer.Not(writer.IsSame(mine, writer.Get(Takes))));
            writer.Flow(from, changes.enter);
            var walks = writer.Add(new SetCanMove());
            writer.Feed(writer.Not(writer.Get(Takes)), walks.canMove);
            var jumps = writer.Add(new SetCanJump());
            writer.Feed(writer.Not(writer.Get(Takes)), jumps.canJump);
            return Resting.Joined(writer, writer.InOrder(changes.ifTrue, writer.Set(Takes, mine), walks, jumps), changes.ifFalse);
        }

        static ValueOutput Walks(GraphWriter writer) => writer.Both(writer.Get(OnFloor), writer.IsMore(-WalksOver, writer.Get(Under)));

        static ControlOutput FeelFloor(GraphWriter writer, ControlOutput from)
        {
            var hasFeet = writer.Add(new NullCheck());
            writer.Feed(writer.Get(Ball), hasFeet.input);
            writer.Flow(from, hasFeet.enter);
            var body = writer.Read(typeof(Collider), "bounds", writer.Get(Ball));
            var sole = writer.Less(writer.Read(typeof(Bounds), "center", body), writer.Scaled(Vector3.up, Up(writer, writer.Read(typeof(Bounds), "extents", body))));
            var touches = writer.Call(typeof(Physics), "CheckSphere", new[] { typeof(Vector3), typeof(float), typeof(int) }, null, sole, Sized(writer, FloorReach), Ground).result;
            return Resting.Joined(writer, writer.InOrder(hasFeet.ifNotNull, writer.Set(OnFloor, touches)), hasFeet.ifNull);
        }

        // Where the stick or the keys ask to go, as long as they are pushed. At the surface it lies flat unless it points well down, so nobody dives by looking about, and on the floor it runs along it.
        static ControlOutput Aim(GraphWriter writer, SetVariable underNow, ControlOutput from, ValueOutput turn)
        {
            ValueOutput Asked(string stick, string key) => writer.Maths("Clamp", writer.Plus(writer.Get(stick), writer.Get(key)), -1f, 1f);
            var asked = writer.Call(typeof(Vector3), "ClampMagnitude", new[] { typeof(Vector3), typeof(float) }, null,
                writer.Sum(writer.Scaled(Vector3.right, Asked(StickX, KeyX)), writer.Scaled(Vector3.forward, Asked(StickZ, KeyZ))), 1f).result;
            var way = Turned(writer, turn, asked);
            var isFlat = writer.Either(writer.Both(writer.IsMore(UnderFrom, writer.Get(Under)), writer.IsMore(Up(writer, way), DivesBelow)),
                writer.Both(writer.Get(OnFloor), writer.IsMore(0f, Up(writer, way))));
            var level = writer.Scaled(writer.Read(typeof(Vector3), "normalized", Flat(writer, way)), writer.Length(way));
            return writer.InOrder(FeelFloor(writer, from), underNow, writer.Set(Drive, writer.Choose(isFlat, level, way)), writer.Set(Steers, writer.IsMore(writer.Length(writer.Get(Drive)), DriveFrom)));
        }

        // It builds up along the way asked for and lets a turn wash the old way out. Whoever swims faster by hand is not held back.
        static ValueOutput Driven(GraphWriter writer)
        {
            var drive = writer.Get(Drive);
            var speed = writer.Get(Speed);
            var way = writer.Read(typeof(Vector3), "normalized", drive);
            var along = writer.Dot(speed, way);
            var pushed = writer.Maths("Clamp", writer.Times(writer.Subtract(writer.Times(writer.Length(drive), DriveAim), along), DriveShare), 0f, MostDrive);
            var aside = writer.Scaled(writer.Less(speed, writer.Scaled(way, along)), -SideBrake);
            return writer.Choose(writer.Both(writer.Get(Steers), writer.Not(Walks(writer))), writer.Sum(writer.Scaled(way, pushed), writer.Choose(writer.IsMore(UnderFrom, writer.Get(Under)), Flat(writer, aside), aside)), Vector3.zero);
        }

        // The surface carries a player and below it they weigh nothing and stay where they stop. Holding the jump rises, and a dive isn't held back by the surface.
        static ValueOutput Lift(GraphWriter writer, ValueOutput driven)
        {
            var under = writer.Get(Under);
            var rising = Up(writer, writer.Get(Speed));
            var upwards = writer.Maths("Max", 0f, rising);
            var low = writer.Plus(under, EyesOver);
            var held = writer.Maths("InverseLerp", FreeFrom, HeldTo, under);
            var afloat = writer.Product(held, writer.Subtract(writer.Times(low, FloatSpring), writer.Times(upwards, RiseBrake)));
            var leaping = writer.Subtract(writer.Times(low, SinkSpring), writer.Times(upwards, LeapBrake));
            var surfacing = writer.Choose(writer.Both(writer.Get(Surfaces), writer.Not(writer.Get(Plunges))), writer.Times(writer.Subtract(SurfacingRise, rising), SurfacingShare), 0f);
            var sunk = writer.Plus(afloat, writer.Choose(writer.IsMore(under, HeldTo), writer.Plus(surfacing, DriftUp), 0f));
            var dives = writer.Both(writer.Get(Steers), writer.IsMore(DivesBelow, Up(writer, writer.Get(Drive))));
            var carried = writer.Choose(writer.IsMore(low, 0f), writer.Choose(dives, 0f, sunk), leaping);
            var braked = writer.Choose(writer.Get(Plunges), writer.Times(writer.Maths("Min", 0f, rising), -PlungeDrag), 0f);
            var risen = writer.Choose(writer.Both(writer.Get(Rises), writer.IsMore(under, HeldTo)), writer.Maths("Clamp", writer.Times(writer.Subtract(RiseAim, rising), RiseShare), 0f, MostRise), 0f);
            var freed = writer.Choose(writer.Both(writer.Get(OnFloor), writer.Not(Walks(writer))), writer.Maths("Clamp", writer.Times(writer.Subtract(OffFloor, rising), OffFloorShare), 0f, MostOffFloor), 0f);
            var weight = Up(writer, writer.Read(typeof(Physics), "gravity"));
            var all = writer.Plus(writer.Plus(writer.Plus(carried, Up(writer, Drag(writer))), braked), writer.Plus(writer.Plus(risen, freed), driven));
            return Between(writer, writer.Subtract(all, weight), 0f, MostLift);
        }

        static ValueOutput Drag(GraphWriter writer)
        {
            var speed = writer.Get(Speed);
            return writer.Scaled(speed, writer.Times(writer.Plus(writer.Times(writer.Length(speed), FastDrag), SlowDrag), -1f));
        }

        // Nobody is lifted out without asking, and only from near the surface. Three asks: swimming on at the edge, a jump there, a hand that keeps hold of it.
        static void AskOut(GraphWriter writer, ControlOutput from, ValueOutput head, ValueOutput ahead)
        {
            var now = writer.Read(typeof(Time), "time");
            var near = writer.When(writer.Both(Settled(writer), writer.IsMore(ClimbsUnder, writer.Get(Under))));
            writer.Flow(from, near.enter);
            var steps = writer.Add(new Sequence { outputCount = 1 + Hands.Length });
            writer.Flow(near.ifTrue, steps.enter);
            for (var index = 0; index < Hands.Length; index++) AskByHand(writer, steps.multiOutputs[1 + index], Hands[index], head, now);

            var jumped = writer.IsMore(JumpCounts, writer.Subtract(now, writer.Get(JumpedAt)));
            var asks = writer.When(writer.Either(writer.Get(Steers), jumped));
            writer.Flow(steps.multiOutputs[0], asks.enter);
            var way = writer.Choose(writer.Get(Steers), writer.Read(typeof(Vector3), "normalized", Flat(writer, writer.Get(Drive))), ahead);
            var over = writer.Maths("Max", Sized(writer, EdgeAbove), EdgeAboveLeast);
            var above = writer.Call(typeof(Vector3), "op_Addition", new[] { typeof(Vector3), typeof(Vector3) }, null, Flat(writer, writer.Sum(head, writer.Scaled(way, Sized(writer, EdgeAhead)))),
                writer.Scaled(Vector3.up, writer.Plus(writer.Get("surface"), over))).result;
            var edge = writer.Ray(above, Vector3.down, over, Ground);
            writer.Flow(asks.ifTrue, edge.enter);
            var found = writer.When(writer.Both(edge.result, IsLevel(writer, edge)));
            writer.Flow(edge.exit, found.enter);
            var forgets = writer.Set(AtRim, 0f);
            foreach (var none in new[] { near.ifFalse, asks.ifFalse, found.ifFalse }) writer.Flow(none, forgets.assign);
            var kept = writer.When(writer.Either(jumped, writer.IsMore(writer.Get(AtRim), KeepsOnSeconds)));
            writer.Flow(writer.InOrder(found.ifTrue, writer.Set(AtRim, writer.Plus(writer.Get(AtRim), writer.Read(typeof(Time), "fixedDeltaTime")))), kept.enter);
            StartClimb(writer, kept.ifTrue, way, edge, StepSeconds);
        }

        // The deck stops the hand a graph can see, so how far the player pulls can't be told: holding on is the ask. A hand at something loose is picking that up.
        static void AskByHand(GraphWriter writer, ControlOutput from, string hand, ValueOutput head, ValueOutput now)
        {
            var spot = writer.Read(typeof(Transform), "position", writer.Get(hand));
            var reach = Sized(writer, GripReach);
            var holds = writer.When(writer.Both(writer.Both(writer.Get(hand + Grips), writer.Not(writer.IsMore(writer.Get("climbLeft"), 0f))), writer.IsMore(writer.Subtract(now, writer.Get(hand + GripsSince)), GripSeconds)));
            writer.Flow(from, holds.enter);
            var edge = writer.Ray(writer.Sum(spot, writer.Scaled(Vector3.up, reach)), Vector3.down, writer.Times(reach, 2f), Ground);
            writer.Flow(holds.ifTrue, edge.enter);
            var loose = writer.Call(typeof(Physics), "CheckSphere", new[] { typeof(Vector3), typeof(float), typeof(int) }, null, spot, reach, 1 << GrabbableLayer).result;
            var isRim = writer.Both(writer.Both(edge.result, IsLevel(writer, edge)), writer.IsMore(EdgeHeight(writer, edge), writer.Get("surface")));
            var starts = writer.When(writer.Both(isRim, writer.Not(loose)));
            writer.Flow(edge.exit, starts.enter);
            var aside = Flat(writer, writer.Less(spot, head));
            StartClimb(writer, starts.ifTrue, writer.Read(typeof(Vector3), "normalized", aside), edge,
                writer.Times(writer.Plus(writer.Over(writer.Length(aside), writer.Get(Size)), StepPastHand), 1f / StepSpeed));
        }

        static ValueOutput IsLevel(GraphWriter writer, InvokeMember edge) => writer.IsMore(Up(writer, writer.Read(typeof(RaycastHit), "normal", edge.outputParameters[2])), 0.7f);

        static ValueOutput EdgeHeight(GraphWriter writer, InvokeMember edge) => Up(writer, writer.Read(typeof(RaycastHit), "point", edge.outputParameters[2]));

        static void StartClimb(GraphWriter writer, ControlOutput from, ValueOutput way, InvokeMember edge, object stepSeconds)
        {
            var hasFeet = writer.WhenThere(from, writer.Get(Ball));
            writer.InOrder(hasFeet, writer.Set("way", way), writer.Set("edge", EdgeHeight(writer, edge)), writer.Set(StepFor, stepSeconds), writer.Set(AtRim, 0f), writer.Set("climbLeft", ClimbSeconds));
        }

        // Straight up until the player's own feet clear the edge, whatever their height or if they sit, then a step onto the ground: pressed against the wall on the way, a player wedges in a corner.
        static void Climb(GraphWriter writer, ControlOutput from)
        {
            var speed = writer.Get(Speed);
            var feet = Up(writer, writer.Read(typeof(Bounds), "min", writer.Read(typeof(Collider), "bounds", writer.Get(Ball))));
            var over = writer.Over(writer.Subtract(feet, writer.Get("edge")), writer.Get(Size));
            var low = writer.IsMore(0f, over);
            var weight = Up(writer, writer.Read(typeof(Physics), "gravity"));
            var wanted = Between(writer, writer.Times(writer.Subtract(writer.Over(FeetClear, writer.Get(Size)), over), ClimbShare), 0f, ClimbSpeed);
            var rise = Between(writer, writer.Subtract(writer.Times(writer.Subtract(wanted, Up(writer, speed)), ClimbBrake), weight), 0f, MostLift);
            var step = writer.Times(writer.Subtract(StepSpeed, writer.Dot(speed, writer.Get("way"))), StepShare);
            var push = Push(writer, writer.Sum(writer.Scaled(Vector3.up, rise), writer.Scaled(writer.Get("way"), writer.Choose(low, 0f, step))));
            var left = writer.Subtract(writer.Get("climbLeft"), writer.Read(typeof(Time), "fixedDeltaTime"));
            writer.InOrder(from, writer.Set("swims", false), push, writer.Set("climbLeft", writer.Choose(low, left, writer.Maths("Min", left, writer.Get(StepFor)))));
        }

        // A hand turned with the view stands still to the eyes, and one held still while the head turns stands still in the room: only a pull moves in both.
        static void Stroke(GraphWriter writer)
        {
            var inWater = writer.Either(writer.Get(Wet), writer.Either(writer.Get(Takes), writer.IsMore(writer.Get("climbLeft"), 0f)));
            var frame = FramesByWater(writer, inWater);
            var eyes = writer.Add(new GetLocalUserState());
            var turns = writer.Add(new Sequence { outputCount = Hands.Length });
            writer.Flow(frame, turns.enter);
            for (var index = 0; index < Hands.Length; index++)
            {
                var hand = Hands[index];
                var spot = writer.Read(typeof(Transform), "position", writer.Get(hand));
                var reach = InOwnSize(writer, writer.Less(spot, eyes.userPosition));
                var back = writer.Call(typeof(Quaternion), "Inverse", new[] { typeof(Quaternion) }, null, eyes.userRotation).result;
                var seen = Turned(writer, back, reach);
                var moved = writer.Less(reach, writer.Get(hand + "Was"));
                var pace = writer.Over(Least(writer, writer.Length(moved), writer.Length(writer.Less(seen, writer.Get(hand + "WasSeen")))),
                    writer.Maths("Max", writer.Read(typeof(Time), "deltaTime"), 0.004f));
                var strength = writer.Maths("InverseLerp", SlowestPull, FullPull, pace);
                var pushes = writer.When(writer.Both(writer.Both(writer.Get("swims"), writer.Not(IsFlatScreen(writer))), writer.Both(Settled(writer),
                    writer.Both(writer.IsMore(TeleportMetres, writer.Length(moved)), writer.IsMore(writer.Get("surface"), Up(writer, spot))))));
                writer.Flow(turns.multiOutputs[index], pushes.enter);

                var thrust = writer.Scaled(Turned(writer, eyes.userRotation, Thrust(writer, Turned(writer, back, moved), hand)), writer.Times(strength, PushForPull));
                var way = writer.Read(typeof(Vector3), "normalized", thrust);
                var room = writer.Maths("Clamp01", writer.Times(writer.Subtract(FastestStroke, writer.Dot(writer.Get(Speed), way)), 1f / StrokeFades));
                var push = writer.Add(new AddPlayerForce());
                writer.Feed(writer.Scaled(thrust, Sized(writer, room)), push.force);
                push.forceMode.SetDefaultValue(ForceMode.VelocityChange);
                var isStroke = writer.When(writer.IsMore(writer.Length(thrust), 0f));
                writer.Flow(pushes.ifTrue, isStroke.enter);
                writer.Flow(writer.InOrder(isStroke.ifTrue, writer.Set(Surfaces, writer.Both(writer.Get(Surfaces), writer.Get(Plunges)))), push.inputTrigger);
                var stroked = writer.InOrder(push.outputTrigger, writer.Set(hand + Effort, writer.Product(strength, room)));
                var idle = writer.InOrder(Resting.Joined(writer, isStroke.ifFalse, pushes.ifFalse), writer.Set(hand + Effort, 0f));
                writer.InOrder(Resting.Joined(writer, stroked, idle), writer.Set(hand + "Was", reach), writer.Set(hand + "WasSeen", seen));
            }
        }

        // What a hand's move, seen from the eyes, drives the body with, seen from there too.
        static ValueOutput Thrust(GraphWriter writer, ValueOutput moved, string hand)
        {
            ValueOutput Along(string axis, float sign) => writer.Maths("Max", 0f, writer.Times(writer.Read(typeof(Vector3), axis, moved), sign));
            var ahead = writer.Plus(Along("z", -1f), writer.Times(Along("x", hand == "left" ? -1f : 1f), SweepShare));
            return writer.Sum(writer.Scaled(Vector3.forward, ahead), writer.Scaled(Vector3.up, writer.Times(Along("y", -1f), DownShare)));
        }

        static ValueOutput Turned(GraphWriter writer, ValueOutput turn, ValueOutput vector) =>
            writer.Call(typeof(Quaternion), "op_Multiply", new[] { typeof(Quaternion), typeof(Vector3) }, null, turn, vector).result;

        static AddPlayerForce Push(GraphWriter writer, ValueOutput force)
        {
            var push = writer.Add(new AddPlayerForce());
            writer.Feed(writer.Scaled(force, writer.Get(Size)), push.force);
            push.forceMode.SetDefaultValue(ForceMode.Acceleration);
            return push;
        }

        static ValueOutput Up(GraphWriter writer, ValueOutput vector) => writer.Read(typeof(Vector3), "y", vector);

        static ValueOutput Flat(GraphWriter writer, ValueOutput vector) =>
            writer.Call(typeof(Vector3), "ProjectOnPlane", new[] { typeof(Vector3), typeof(Vector3) }, null, vector, Vector3.up).result;

        static ValueOutput Least(GraphWriter writer, object first, object second) =>
            writer.Call(typeof(Mathf), "Min", new[] { typeof(float), typeof(float) }, null, first, second).result;

        static ValueOutput Between(GraphWriter writer, ValueOutput value, float low, float high) =>
            writer.Call(typeof(Mathf), "Clamp", new[] { typeof(float), typeof(float), typeof(float) }, null, value, low, high).result;
    }
}
