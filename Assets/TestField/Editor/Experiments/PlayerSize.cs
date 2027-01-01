using AltspaceVRKit.SceneColliders;
using BS;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TestField.Building
{
    // The one place that sets how big this player is. The Resizer says how big they should be, the toy train that they ride it, and
    // whoever isn't their own size gets a button of their own that brings it back.
    static class PlayerSize
    {
        internal const string Root = "PlayerSize", Wanted = "wanted", Riding = "riding", SafeUntil = "safeUntil", Rests = "rests", Size = "size", FlatScreen = "flatScreen", Leaving = "leaving", Step = "step", BallsFound = "ballsFound", Carry = "carry";
        internal const float OwnSize = 1f, Smallest = 0.25f, Largest = 4f, RidingSize = Smallest, SafeSeconds = 3f;
        const string Next = "next", FramesLost = "framesLost", Ball = "ball", Settings = "sceneSettings", Seats = "seats", Sits = "sits", LookAtSeatsAt = "lookAtSeatsAt";
        const string IsPlaced = "isPlaced", Yaw = "yaw", Panel = "panel", Button = "button", Line = "line", Sound = "sizeSound";

        // A change is over once the walking ball is as big as it should be. The SDK keeps a player small until there is room for them, so that can take a while.
        const float Begins = 1f, AsksOnStep = 2f, NoRoomFromStep = 45f, AsksAgainAfter = 90f, SameSize = 0.02f;
        // The ball can't be found while its player sits, for a moment after, and under somebody who arrives four times their size. Whoever doesn't sit is asked all the same.
        const float AsksOnFrameLost = 30f, FramesLostAtMost = 600f, LooksAtSeatsEvery = 0.25f;
        const int PlayerBodyLayer = 23;
        const string WalkingBall = "LocoBall";
        const float BodyReach = 2.5f;

        // All of it grows with the player, so the button looks the same at any size. A wall nearer than the button pulls it in, and smaller with it.
        const float FlatAway = 0.6f, FlatDegreesDown = 19f, HeadsetAway = 0.62f, HeadsetDown = 0.36f, TurnsAfterDegrees = 28f, TurnRate = 5f, OffWall = 0.85f, NearestShare = 0.35f;
        const float Width = 0.3f, Height = 0.075f, Thick = 0.012f;

        [MenuItem("Tools/Test Field/Experiments/Build Player Size")]
        static void Build() => ExperimentParts.BuildOnce(Root, Fill);

        static void Fill(Transform root)
        {
            WorldSound.ImportAll();
            var panel = ExperimentParts.Child(root, "Normal size button", Vector3.zero);
            var button = Plate(panel.transform);
            var flatScreen = ExperimentParts.Child(root, "On a flat screen", Vector3.zero);
            flatScreen.AddComponent<BSPlatformFilter>().includeInVR = false;

            var variables = ExperimentParts.Run(root.gameObject, Graph());
            foreach (var size in new[] { Wanted, Size, Next }) variables.Set(size, OwnSize);
            foreach (var number in new[] { FramesLost, BallsFound, LookAtSeatsAt, SafeUntil, Yaw }) variables.Set(number, 0f);
            foreach (var flag in new[] { Riding, IsPlaced, Sits }) variables.Set(flag, false);
            variables.Set(Ball, null);
            Begin(variables);
            KnowSeats(variables);
            variables.Set(Panel, panel);
            variables.Set(Button, button);
            variables.Set(FlatScreen, flatScreen);
            variables.Set(Line, button.transform.Find("Line").GetComponent<TextMeshPro>());
            SoundGraphs.GiveTakes(variables, WorldSound.ButtonPress.Name, WorldSound.ButtonPress);
            variables.Set(Sound, WorldSound.ButtonPress.SourceOn(panel.transform, "Press sound", Vector3.zero));
            panel.SetActive(false);
            ToyTrain.WatchRiders();
        }

        // Keeps the object, the button and everything that points at them.
        [MenuItem("Tools/Test Field/Experiments/Fit Player Size")]
        static void Fit()
        {
            Graph();
            var holder = GameObject.Find(Root);
            Begin(Variables.Object(holder));
            EditorUtility.SetDirty(holder.GetComponent<Variables>());
            EditorSceneManager.MarkSceneDirty(holder.scene);
            EditorSceneManager.SaveScene(holder.scene);
        }

        // Run it again after adding a seat.
        internal static void KnowSeats()
        {
            Graph();
            var holder = GameObject.Find(Root);
            KnowSeats(Variables.Object(holder));
            EditorUtility.SetDirty(holder.GetComponent<Variables>());
        }

        static void KnowSeats(VariableDeclarations variables)
        {
            variables.Set(Seats, Mounts.EverySeat());
            variables.Set(Carry, GameObject.Find(CarryPeople.Root));
        }

        // Everyone is asked for their own size on arrival, as another world may send them here small or large.
        static void Begin(VariableDeclarations variables)
        {
            variables.Set(Leaving, false);
            variables.Set(Rests, false);
            variables.Set(Step, Begins);
            variables.Set(Settings, SceneSettings());
        }

        // The scene's one component: a second would write its own voice and jump values over this one's.
        internal static BSSettings SceneSettings()
        {
            var all = Object.FindObjectsByType<BSSettings>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (all.Length != 1) throw new System.InvalidOperationException($"The scene has {all.Length} Scene Settings components, and the player's size needs exactly one. Keep the one on 'Voice reach' in the meeting hall.");
            return all[0];
        }

        static GameObject Plate(Transform panel)
        {
            var button = ExperimentParts.Child(panel, "Button", Vector3.zero);
            button.layer = LayerMask.NameToLayer("UI");
            button.AddComponent<BSObjectId>();
            var target = button.AddComponent<BoxCollider>();
            (target.isTrigger, target.size) = (true, new Vector3(Width, Height, 2f * Thick));
            Rect frame = ControlMeshes.Paint("wallPanel"), face = ControlMeshes.Paint("steelDark"), amber = ControlMeshes.Paint("amber");
            var draft = new MeshDraft();
            draft.StartMetal();
            const float rim = 0.006f, line = 0.0025f, bevel = 0.003f;
            draft.ChamferedBox(Vector3.zero, new Vector3(Width, Height, Thick), bevel, (_, __) => frame);
            draft.ChamferedBox(Vector3.back * 0.001f, new Vector3(Width - 2f * rim, Height - 2f * rim, Thick), bevel, (_, __) => amber);
            draft.ChamferedBox(Vector3.back * 0.002f, new Vector3(Width - 2f * (rim + line), Height - 2f * (rim + line), Thick), bevel, (_, __) => face);
            ExperimentParts.Part(button.transform, "NormalSizePlate", draft, FacilityBuilder.MetalMaterial(), false);
            const float lift = -0.0095f;
            var room = new Vector2(Width - 0.03f, 0.034f);
            ExperimentParts.Words(button.transform, "Label", "BACK TO NORMAL SIZE", 0.2f, Color.white, new Vector3(0f, 0.011f, lift), room, TextAlignmentOptions.Center);
            ExperimentParts.Words(button.transform, "Line", "", 0.125f, ExperimentParts.Amber, new Vector3(0f, -0.018f, lift), room, TextAlignmentOptions.Center);
            return button;
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/PlayerSize.asset");
            ResizerGraphs.HearHit(writer);
            HearButton(writer);

            var awake = writer.When(writer.Not(writer.Get(Rests)));
            writer.Flow(writer.Add(new Update()).trigger, awake.enter);
            var steps = writer.Add(new Sequence { outputCount = 2 });
            writer.Flow(awake.ifTrue, steps.enter);
            Resize(writer, steps.multiOutputs[0]);
            writer.InOrder(steps.multiOutputs[1], writer.Set(Rests, writer.Both(writer.Both(IsOwn(writer, Size), IsOwn(writer, Wanted)), writer.Both(writer.Not(writer.Get(Riding)), writer.IsSame(writer.Get(Step), 0f)))));
            // After the head has moved, or the button trails a frame behind the view.
            ShowButton(writer);
            Leave(writer);
            return writer.Save();
        }

        static ValueOutput IsOwn(GraphWriter writer, string size) => writer.IsSame(writer.Get(size), OwnSize);

        static ValueOutput Target(GraphWriter writer) => writer.Choose(writer.Get(Riding), RidingSize, writer.Get(Wanted));

        // Everyone leaves at their own size, seated or not. It is asked for in the leaving event itself: the app stops this graph soon after, and what the
        // settings hold by then goes along into the next world.
        static void Leave(GraphWriter writer)
        {
            var leaves = writer.Add(new OnUserLeaving());
            // Off the train for its size only: the seat lets go of its player when the world does.
            var asked = writer.InOrder(leaves.trigger, writer.Set(Leaving, true), writer.Set(Wanted, OwnSize), writer.Set(Riding, false), writer.Set(Next, OwnSize), Ask(writer));
            Finish(writer, asked, "leaving the world");
        }

        static void HearButton(GraphWriter writer)
        {
            var click = writer.Add(new OnClick());
            writer.Feed(writer.Get(Button), click.banterPlayerEvents);
            var pressed = writer.InOrder(click.trigger, writer.Set(Wanted, OwnSize), writer.Set(SafeUntil, writer.Plus(SoundGraphs.Now(writer), SafeSeconds)));
            SoundGraphs.Play(writer, pressed, Sound, WorldSound.ButtonPress.Name, WorldSound.ButtonPress.Volume);
        }

        static void Resize(GraphWriter writer, ControlOutput from)
        {
            var headedFor = writer.Choose(writer.IsSame(writer.Get(Step), 0f), writer.Get(Size), writer.Get(Next));
            var differs = writer.When(writer.Not(writer.IsSame(Target(writer), headedFor)));
            writer.Flow(from, differs.enter);
            writer.InOrder(differs.ifTrue, writer.Set(Next, Target(writer)), writer.Set(Step, Begins), writer.Set(FramesLost, 0f), writer.Set(LookAtSeatsAt, 0f));

            var changing = writer.When(writer.IsMore(writer.Get(Step), 0.5f));
            writer.Flow(differs.ifFalse, changing.enter);
            var isOnlyOne = writer.When(writer.IsSame(writer.Get(BallsFound), 1f));
            writer.Flow(LookForBall(writer, changing.ifTrue), isOnlyOne.enter);

            // The SDK drops a size it is asked for while it is still setting the player up, so it is asked until it answers.
            var due = writer.When(IsTurnOf(writer, Step, AsksOnStep));
            writer.Flow(writer.InOrder(isOnlyOne.ifTrue, writer.Set(Step, writer.Plus(writer.Get(Step), 1f)), writer.Set(FramesLost, 0f), writer.Set(Sits, false)), due.enter);
            writer.InOrder(due.ifTrue, Ask(writer));
            var isAsBig = writer.IsMore(SameSize, writer.Maths("Abs", writer.Subtract(writer.Over(BallSize(writer), writer.Get(Next)), 1f)));
            var isDone = writer.When(isAsBig);
            writer.Flow(due.ifFalse, isDone.enter);
            Finish(writer, isDone.ifTrue, "measured on the walking ball");
            ResizeWithoutBall(writer, isOnlyOne.ifFalse);
        }

        static ValueOutput IsTurnOf(GraphWriter writer, string count, float turn) =>
            writer.IsSame(writer.Call(typeof(Mathf), "Repeat", new[] { typeof(float), typeof(float) }, null, writer.Get(count), AsksAgainAfter).result, turn);

        // In any seat but the train's the size waits until its player gets up or leaves the world.
        static void ResizeWithoutBall(GraphWriter writer, ControlOutput from)
        {
            var rides = writer.When(writer.Get(Riding));
            writer.Flow(from, rides.enter);
            Finish(writer, writer.InOrder(rides.ifTrue, Ask(writer)), "on the train");

            var looks = writer.When(writer.IsMore(SoundGraphs.Now(writer), writer.Get(LookAtSeatsAt)));
            writer.Flow(rides.ifFalse, looks.enter);
            var seat = writer.Add(new ForEach());
            writer.Feed(writer.Get(Seats), seat.collection);
            writer.Flow(writer.InOrder(looks.ifTrue, writer.Set(LookAtSeatsAt, writer.Plus(SoundGraphs.Now(writer), LooksAtSeatsEvery)), writer.Set(Sits, false)), seat.enter);
            var here = writer.When(writer.Read(typeof(BSSeat), "IsOccupiedByLocalPlayer", seat.currentItem));
            writer.Flow(seat.body, here.enter);
            writer.InOrder(here.ifTrue, writer.Set(Sits, true));

            var isLost = writer.When(writer.Not(writer.Get(Sits)));
            writer.Flow(looks.ifFalse, isLost.enter);
            var tooLong = writer.When(writer.IsMore(writer.Get(FramesLost), FramesLostAtMost));
            writer.Flow(writer.InOrder(isLost.ifTrue, writer.Set(FramesLost, writer.Plus(writer.Get(FramesLost), 1f))), tooLong.enter);
            var due = writer.When(IsTurnOf(writer, FramesLost, AsksOnFrameLost));
            writer.Flow(tooLong.ifFalse, due.enter);
            writer.InOrder(due.ifTrue, Ask(writer));
            Finish(writer, writer.InOrder(tooLong.ifTrue, Ask(writer)), "not measured, as no single walking ball was found");
        }

        // The app ignores the Set Player Scale node and the page's SetPlayerScale.
        static SetMember Ask(GraphWriter writer) => writer.Write(typeof(BSSettings), "PlayerScale", writer.Get(Settings), writer.Get(Next));

        static void Finish(GraphWriter writer, ControlOutput from, string how) =>
            writer.InOrder(from, writer.Set(Size, writer.Get(Next)), writer.Set(Step, 0f),
                writer.Call(typeof(Debug), "Log", new[] { typeof(object) }, null, writer.Reading("Player size: ", writer.Times(writer.Get(Size), 100f), "%, " + how)));

        static ValueOutput BallSize(GraphWriter writer) =>
            writer.Read(typeof(Vector3), "x", writer.Read(typeof(Transform), "localScale", writer.Read(typeof(Collider), "transform", writer.Get(Ball))));

        static ControlOutput LookForBall(GraphWriter writer, ControlOutput from)
        {
            var reach = writer.Times(writer.Maths("Max", writer.Maths("Max", writer.Get(Size), writer.Get(Next)), OwnSize), BodyReach);
            var body = writer.Call(typeof(Physics), "OverlapSphere", new[] { typeof(Vector3), typeof(float), typeof(int) }, null, CourseGates.Head(writer), reach, 1 << PlayerBodyLayer);
            var part = writer.Add(new ForEach());
            writer.Feed(body.result, part.collection);
            writer.Flow(writer.InOrder(from, writer.Set(BallsFound, 0f), body), part.enter);
            var isNamed = writer.When(writer.IsSame(writer.Read(typeof(Collider), "name", part.currentItem), WalkingBall));
            writer.Flow(part.body, isNamed.enter);
            var moves = writer.Add(new NullCheck());
            writer.Feed(writer.Read(typeof(Collider), "attachedRigidbody", part.currentItem), moves.input);
            writer.Flow(isNamed.ifTrue, moves.enter);
            writer.InOrder(moves.ifNotNull, writer.Set(BallsFound, writer.Plus(writer.Get(BallsFound), 1f)), writer.Set(Ball, part.currentItem));
            return part.exit;
        }

        static void ShowButton(GraphWriter writer)
        {
            var frame = writer.Add(new LateUpdate());
            var shown = writer.Both(writer.Not(writer.Get(Riding)), writer.Not(writer.Both(IsOwn(writer, Size), IsOwn(writer, Wanted))));
            var shows = writer.When(shown);
            var stirs = writer.When(writer.Either(writer.Not(writer.Get(Rests)), writer.Get(IsPlaced)));
            writer.Flow(frame.trigger, stirs.enter);
            writer.Flow(stirs.ifTrue, shows.enter);
            var gone = writer.When(writer.Get(IsPlaced));
            writer.Flow(shows.ifFalse, gone.enter);
            writer.InOrder(gone.ifTrue, writer.Set(IsPlaced, false), writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get(Panel), false));

            var head = writer.Add(new GetLocalUserState());
            var ahead = writer.Call(typeof(Quaternion), "op_Multiply", new[] { typeof(Quaternion), typeof(Vector3) }, null, head.userRotation, Vector3.forward).result;
            var headYaw = writer.Times(writer.Call(typeof(Mathf), "Atan2", new[] { typeof(float), typeof(float) }, null,
                writer.Read(typeof(Vector3), "x", ahead), writer.Read(typeof(Vector3), "z", ahead)).result, Mathf.Rad2Deg);
            var isNew = writer.When(writer.Not(writer.Get(IsPlaced)));
            writer.Flow(shows.ifTrue, isNew.enter);
            var words = writer.Write(typeof(TMP_Text), "text", writer.Get(Line), Told(writer));
            writer.Flow(writer.InOrder(isNew.ifTrue, writer.Set(IsPlaced, true), writer.Set(Yaw, headYaw)), words.assign);

            // In a headset it stays put until the head has turned well past it, then comes along; a screen's own is fixed to the view.
            var past = writer.Call(typeof(Mathf), "DeltaAngle", new[] { typeof(float), typeof(float) }, null, writer.Get(Yaw), headYaw).result;
            var over = writer.Subtract(past, writer.Maths("Clamp", past, -TurnsAfterDegrees, TurnsAfterDegrees));
            var turned = writer.Set(Yaw, writer.Plus(writer.Get(Yaw), writer.Product(over, writer.Maths("Clamp01", writer.Times(writer.Read(typeof(Time), "deltaTime"), TurnRate)))));
            writer.Flow(isNew.ifFalse, turned.assign);
            writer.Flow(turned.assigned, words.assign);

            var isFlat = writer.When(writer.Read(typeof(GameObject), "activeInHierarchy", writer.Get(FlatScreen)));
            writer.Flow(words.assigned, isFlat.enter);
            var down = Quaternion.Euler(FlatDegreesDown, 0f, 0f);
            Place(writer, isFlat.ifTrue, head.userPosition, Turned(writer, head.userRotation, down), Vector3.forward * FlatAway);
            var upright = writer.Call(typeof(Quaternion), "Euler", new[] { typeof(Vector3) }, null, writer.Scaled(Vector3.up, writer.Get(Yaw))).result;
            var offset = new Vector3(0f, -HeadsetDown, HeadsetAway);
            Place(writer, isFlat.ifFalse, head.userPosition, Turned(writer, upright, Quaternion.LookRotation(offset)), Vector3.forward * offset.magnitude);
        }

        static ValueOutput Turned(GraphWriter writer, ValueOutput first, object second) =>
            writer.Call(typeof(Quaternion), "op_Multiply", new[] { typeof(Quaternion), typeof(Quaternion) }, null, first, second).result;

        static void Place(GraphWriter writer, ControlOutput from, ValueOutput head, ValueOutput turn, Vector3 away)
        {
            var way = writer.Call(typeof(Quaternion), "op_Multiply", new[] { typeof(Quaternion), typeof(Vector3) }, null, turn, Vector3.forward).result;
            var full = writer.Times(writer.Get(Size), away.z);
            // What a player carries never pushes the button about.
            var wall = writer.Ray(head, way, full, PhaserGraphs.Solid & ~(1 << ColliderRoles.GrabbableLayer));
            var reach = writer.Choose(wall.result, writer.Maths("Max", writer.Times(writer.Read(typeof(RaycastHit), "distance", wall.outputParameters[2]), OffWall), writer.Times(full, NearestShare)), full);
            var panel = writer.Read(typeof(GameObject), "transform", writer.Get(Panel));
            writer.InOrder(from, wall, writer.Call(typeof(Transform), "SetPositionAndRotation", new[] { typeof(Vector3), typeof(Quaternion) }, panel, writer.Sum(head, writer.Scaled(way, reach)), turn),
                writer.Write(typeof(Transform), "localScale", panel, writer.Scaled(Vector3.one, writer.Over(reach, away.z))),
                writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get(Panel), true));
        }

        static ValueOutput Told(GraphWriter writer)
        {
            ValueOutput told = null;
            foreach (var (size, words) in new[] { (0.25f, "You are a quarter of your size"), (0.5f, "You are half your size"), (2f, "You are twice your size"), (Largest, "You are four times your size") })
                told = writer.Choose(writer.IsSame(writer.Get(Size), size), words, told == null ? "" : (object)told);
            var isChanging = writer.IsMore(writer.Get(Step), 0.5f);
            var lacksRoom = writer.Both(writer.IsMore(writer.Get(Step), NoRoomFromStep), writer.IsMore(writer.Get(Next), writer.Get(Size)));
            told = writer.Choose(lacksRoom, "No room to grow here. Step into the open.", told);
            told = writer.Choose(writer.Both(isChanging, writer.Get(Sits)), "Get up and your size changes.", told);
            return writer.Choose(writer.IsMore(writer.GetFrom(writer.Get(Carry), CarryGraphs.Mode), CarryGraphs.Offers), "Somebody carries you. Jump to get down.", told);
        }
    }
}
