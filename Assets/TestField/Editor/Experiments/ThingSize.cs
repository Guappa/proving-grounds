using System;
using System.Collections.Generic;
using System.Linq;
using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // How big every loose thing is (docs/resizer.md). A synced object shares where it is and never its size, so each size is a room value that every copy
    // follows, late joiners too. The same graph keeps whatever players carry at that size, whoever's hand it is in.
    public static class ThingSize
    {
        internal const string Root = "ThingSize", Bodies = "bodies", Resizable = "resizable", Mark = "#";
        const string Things = "things", Syncs = "syncs", Seats = "seats", Labels = "labels", Homes = "homes", Turns = "turns", Weights = "weights", Middles = "middles", Halves = "halves", Smallest = "smallest", Largest = "largest";
        const string Sizes = "sizes", Applied = "applied", Shown = "shown", From = "from", Began = "began", Lasts = "lasts", GoesHome = "goesHome", Since = "since", Spots = "spots", WentAway = "wentAway", Poses = "poses";
        const string At = "at", Fit = "fit", Struck = "struck", Grows = "grows", StrikeAt = "strikeAt", AskAt = "askAt", HeardUntil = "heardUntil", Next = "next", Middle = "middle", Blocked = "blocked", Sound = "sound", Heard = "heard", Fresh = "fresh", Shots = "shots", ChangesUntil = "changesUntil", Eased = "eased", Step = "step";
        const string NoRoom = "noroom", Player = "player";
        // page/src/games.ts puts these back for a new visit.
        const string Key = "try.resizer.thing";
        const float OwnSize = PlayerSize.OwnSize, SameSize = 0.01f, Clearance = 0.01f, RoomTaken = 0.9f;
        const float AnswersWithin = 2f, HeardFor = 3f, OwnHandsOff = 0.1f;
        // What falls at the holder's feet is theirs again as it comes near them, so one question is not enough.
        const float AsksEvery = 0.3f;
        const float ChangeSeconds = 1f;
        // A stand's crates are sent home that long after its button is pressed, and one still too large would knock its neighbours over.
        const float StandChangeSeconds = Homecoming.LettingGoSeconds - 0.05f;
        // Every copy has this long to say that its player is in the way. Shorter than ResizerGraphs.ShotSeconds, so that the next shot finds this one done.
        const float NoRoomWithin = 0.55f;
        // How far a thing let go of falls before it grows.
        const float Falls = 1.5f;
        // A shot is told as its own number and the thing's in one, so an answer to an old shot fits no later one.
        const float ShotStep = 100f, ShotsKept = 999f;
        internal const float LeastKilograms = 0.05f;
        const float LeastMove = 0.0001f;
        const float Moved = 0.05f, Away = 0.25f, AtHome = 0.1f;
        // Back to its own size before the SDK or the page sends it home, or it would land among its neighbours too big.
        const float LiesFor = ExperimentParts.LeftBehindSeconds - 15f;
        // The kilograms a full-size player's hands push along without holding the body back, and how that follows the player's size. Measured with `HandsOnlyTrials.StartWeights`.
        const float PushedAtMost = 30f, PushGrows = 2f;
        const int ThingsPerLook = 5, PlayerBodyLayer = 23;
        // Every thing gets its look about every two seconds.
        const float SecondsBetweenLooks = 0.2f;
        const string Answers = "answers";
        static readonly int LiesOn = PhaserGraphs.Solid & ~(1 << LayerMask.NameToLayer("Grabbable"));

        static readonly string[] Props =
        {
            "Crate2Kg", "Crate2Kg layers 1", "Crate2Kg layers 2", "Crate2Kg triggers 1", "Crate20Kg", "Ball4Kg", "Ball4Kg layers 3", "Mallet5Kg", "Shared ball", "Rod to take", "Rod to keep",
        };
        // These stands are built anew on their game's START and RESET, for crates of their own size.
        static readonly (string Game, string[] Crates)[] Stands =
        {
            ("WreckingBall/Game", Enumerable.Range(1, 10).Select(number => $"Crate2Kg {number}").ToArray()),
            (BreakTheWalls.GamePath, BreakTheWalls.CrateNames),
        };
        static string[] StandCrates => Stands.SelectMany(stand => stand.Crates).ToArray();
        static string[] Vehicles => Mounts.Vehicles;
        const float SmallestVehicle = 0.5f, LargestVehicle = 2f;

        // A seat's pose is in metres whatever the seat's size, so each size has its own: the hands go where the grips are. The first vehicle's three come first.
        static readonly float[] VehicleSizes = { SmallestVehicle, OwnSize, LargestVehicle };
        static int FirstVehicle => Props.Length + StandCrates.Length;
        // The grips of a large one are out of reach from the middle of its seat.
        const float SitsForward = 0.5f;

        static string[] Names => Props.Concat(StandCrates).Concat(Vehicles).ToArray();

        // Run it again after adding, removing or moving anything players can pick up or resize.
        [MenuItem("Tools/Test Field/Fit Thing Size")]
        public static void FitAll()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before fitting the things' sizes: changes made while playing are thrown away.");
            var scene = SceneManager.GetActiveScene();
            var synced = SoundFitter.All<BSSyncedObject>(scene).Where(item => item.GetComponent<Rigidbody>() != null).ToArray();
            var sized = Names.Select(name => Single(synced, name)).ToArray();
            var bodies = sized.Select(item => item.GetComponent<Rigidbody>()).ToArray();
            var carried = SoundFitter.All<Rigidbody>(scene).Except(bodies).Where(CanBeCarried).OrderBy(body => body.transform.root.name + "/" + body.name, StringComparer.Ordinal);
            var items = bodies.Concat(carried).ToArray();
            var odd = items.FirstOrDefault(item => (item.transform.lossyScale - Vector3.one).magnitude > SameSize);
            if (odd != null) throw new InvalidOperationException($"'{odd.name}' has scale {odd.transform.lossyScale} and the graph would set it to 1. Give it scale 1 and size its mesh instead.");
            var boxes = items.Select(item => Box(item.gameObject)).ToArray();

            var root = GameObject.Find(Root);
            if (root == null) root = new GameObject(Root);
            // The gun's graph holds `Strike`, which writes these variables.
            ResizerGraphs.Gun();
            var variables = SoundGraphs.Attach(root, Graph());
            variables.Set(Resizable, (float)sized.Length);
            variables.Set(Things, items.Select(item => item.transform).ToList());
            variables.Set(Bodies, items.ToList());
            // Room 13's own ball isn't synced; only what can be resized, which comes first, is ever asked who owns it.
            variables.Set(Syncs, sized.ToList());
            variables.Set(Seats, bodies.Where(IsVehicle).Select(item => item.GetComponentInChildren<BSSeat>(true)).ToList());
            variables.Set(Poses, bodies.Where(IsVehicle).SelectMany(item => VehicleSizes.Select(size => PoseAt(item, size))).ToList());
            variables.Set(Labels, items.Select(item => item.name).ToList());
            variables.Set(Homes, items.Select(item => item.transform.position).ToList());
            variables.Set(Turns, items.Select(item => item.transform.rotation).ToList());
            // A vehicle keeps its weight: its drive and its rider's seat are made for it.
            variables.Set(Weights, items.Select(item => IsVehicle(item) ? 0f : item.mass).ToList());
            variables.Set(Middles, boxes.Select(box => box.center).ToList());
            variables.Set(Halves, boxes.Select(box => box.extents).ToList());
            variables.Set(Smallest, items.Select(item => IsVehicle(item) ? SmallestVehicle : PlayerSize.Smallest).ToList());
            variables.Set(Largest, items.Select(item => IsVehicle(item) ? LargestVehicle : PlayerSize.Largest).ToList());
            foreach (var list in new[] { Sizes, Applied, Shown, From, Lasts }) variables.Set(list, items.Select(_ => OwnSize).ToList());
            foreach (var list in new[] { Since, Began, HeardUntil }) variables.Set(list, items.Select(_ => 0f).ToList());
            variables.Set(Spots, items.Select(item => item.transform.position).ToList());
            foreach (var list in new[] { WentAway, GoesHome }) variables.Set(list, items.Select(_ => false).ToList());
            foreach (var index in new[] { At, Fit, Heard, Step }) variables.Set(index, 0);
            variables.Set(Struck, -1);
            foreach (var number in new[] { StrikeAt, Shots, AskAt, ChangesUntil }) variables.Set(number, 0f);
            foreach (var size in new[] { Next, Eased }) variables.Set(size, OwnSize);
            variables.Set(Player, GameObject.Find(PlayerSize.Root));
            foreach (var flag in new[] { Grows, Blocked, Fresh }) variables.Set(flag, false);
            variables.Set(Middle, Vector3.zero);
            foreach (var (game, _) in Stands)
                foreach (var button in StandButtons) variables.Set(ButtonOf(game, button), Variables.Object(GameObject.Find(game)).Get<GameObject>(button));
            variables.Set(VehiclesButton, CartTrial.Game().Get<GameObject>("resetButton"));
            foreach (var sound in new[] { ResizerGraphs.Resizes, ResizerGraphs.Swap }) SoundGraphs.GiveTakes(variables, sound.Name, sound);
            var old = root.transform.Find("Resize sound");
            variables.Set(Sound, old != null ? old.GetComponent<AudioSource>() : ResizerGraphs.Resizes.SourceOn(root.transform, "Resize sound", Vector3.zero));
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static readonly string[] StandButtons = { "startButton", "resetButton" };
        static string ButtonOf(string game, string button) => $"{game} {button}";
        // The Cart Trial's RESET, which also sends every empty vehicle home.
        const string VehiclesButton = "vehiclesButton";

        static SeatPose PoseAt(Rigidbody vehicle, float size)
        {
            var seat = vehicle.GetComponentInChildren<BSSeat>(true);
            var pose = seat.Pose;
            var middle = seat.transform.localPosition;
            var grips = CraftSpots.Of(vehicle.name == Vehicles.Last() ? "TestBoat" : "HillCart").grips.OrderBy(grip => grip.at.x).Select(grip => (grip.at - middle) * (size - OwnSize)).ToArray();
            (pose.leftHandPosition, pose.leftElbowHint) = (pose.leftHandPosition + grips[0], pose.leftElbowHint + grips[0]);
            (pose.rightHandPosition, pose.rightElbowHint) = (pose.rightHandPosition + grips[1], pose.rightElbowHint + grips[1]);
            var forward = size > OwnSize ? Vector3.forward * SitsForward : Vector3.zero;
            pose.pelvisPosition += forward;
            // Up to the floor of a small one; over the edge of a large one's seat.
            var lift = Vector3.up * (size < OwnSize ? -pose.leftFootPosition.y * (OwnSize - size) : 0f) + forward;
            pose.leftFootPosition += lift;
            pose.rightFootPosition += lift;
            pose.leftKneeHint += lift;
            pose.rightKneeHint += lift;
            return pose;
        }

        static bool CanBeCarried(Rigidbody item) => !CarryPeople.IsCarrier(item) && (item.GetComponentInChildren<BSGrabHandle>(true) != null || item.GetComponentInChildren<BSGrababble>(true) != null);

        static bool IsVehicle(Rigidbody item) => Vehicles.Contains(item.name);

        static BSSyncedObject Single(BSSyncedObject[] synced, string name)
        {
            var found = synced.Where(item => item.name == name).ToArray();
            if (found.Length != 1) throw new InvalidOperationException($"{found.Length} synced things are called '{name}' and the Resizer needs exactly one. Rename them in the scene, or change the names in ThingSize.cs.");
            return found[0];
        }

        // What is solid of it, in its own space.
        static Bounds Box(GameObject item)
        {
            var (spot, turn) = (item.transform.position, item.transform.rotation);
            item.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Physics.SyncTransforms();
            var solids = item.GetComponentsInChildren<Collider>().Where(solid => !solid.isTrigger && solid.enabled).ToArray();
            var box = solids[0].bounds;
            foreach (var solid in solids) box.Encapsulate(solid.bounds);
            item.transform.SetPositionAndRotation(spot, turn);
            Physics.SyncTransforms();
            return box;
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/{Root}.asset");
            Follow(writer);
            HearHit(writer);
            HearNoRoom(writer);
            HearStands(writer);
            HearVehiclesButton(writer);
            Answer(writer);
            var looks = writer.Add(new For());
            writer.Feed(ThingsPerLook, looks.lastIndex);
            writer.Flow(Resting.Every(writer, SecondsBetweenLooks), looks.enter);
            LookAfterNext(writer, looks.body);
            Change(writer);
            return writer.Save();
        }

        static ValueOutput Of(GraphWriter writer, string list, string index) => writer.Item(writer.Get(list), writer.Get(index));

        static SetListItem Put(GraphWriter writer, string list, string index, object value) => writer.SetItem(writer.Get(list), writer.Get(index), value);

        static ValueOutput Whole(GraphWriter writer, ValueOutput number) => writer.Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, number).result;

        static ValueOutput IsVehicle(GraphWriter writer, string index) => writer.IsMore(LeastKilograms, Of(writer, Weights, index));

        // Only for a vehicle: nothing else has a place in the list.
        static ValueOutput SeatOf(GraphWriter writer, string index) => writer.Item(writer.Get(Seats), Whole(writer, writer.Subtract(writer.Get(index), (float)FirstVehicle)));

        static ValueOutput Owns(GraphWriter writer, string index) => writer.Call(typeof(BSSyncedObject), "_DoIOwn", Type.EmptyTypes, Of(writer, Syncs, index)).result;

        // The gun's part in it, on the shooter's copy: which thing the ray met, as `thing` and `target`, or neither.
        internal static ControlOutput Find(GraphWriter writer, ControlOutput from, ValueOutput met, ValueOutput owner)
        {
            var each = writer.Add(new ForEach());
            writer.Feed(writer.GetFrom(owner, Bodies), each.collection);
            writer.Flow(from, each.enter);
            var isIt = writer.When(writer.Both(writer.IsSame(met, each.currentItem), writer.IsMore(writer.GetFrom(owner, Resizable), each.currentIndex)));
            writer.Flow(each.body, isIt.enter);
            writer.InOrder(isIt.ifTrue, writer.Set(Shots, writer.Plus(writer.Maths("Repeat", writer.GetFrom(owner, Shots), ShotsKept), 1f), owner), writer.Set("thing", each.currentIndex),
                writer.Set("target", writer.Reading(Mark, Told(writer, each.currentIndex, writer.GetFrom(owner, Shots)), "")), writer.Set("isMe", false));
            return each.exit;
        }

        static ValueOutput Told(GraphWriter writer, ValueOutput index, ValueOutput shot) => writer.Plus(writer.Times(shot, ShotStep), index);

        // Moving a thing that somebody holds drags them along, so every copy opens its hand before the shooter's changes it.
        internal static ControlOutput Strike(GraphWriter writer, ControlOutput from, ValueOutput index, ValueOutput grows, ValueOutput owner)
        {
            var isOurs = writer.Call(typeof(BSSyncedObject), "_DoIOwn", Type.EmptyTypes, writer.Item(writer.GetFrom(owner, Syncs), index)).result;
            var now = SoundGraphs.Now(writer);
            var waits = writer.Choose(grows, NoRoomWithin, writer.Choose(isOurs, OwnHandsOff, Homecoming.LettingGoSeconds));
            return writer.InOrder(from, writer.Set(StrikeAt, writer.Plus(now, waits), owner), writer.SetItem(writer.GetFrom(owner, HeardUntil), index, writer.Plus(now, HeardFor)),
                writer.Set(AskAt, 0f, owner), writer.Set(Grows, grows, owner), writer.Set(Fresh, true, owner), writer.Set(Struck, index, owner), Resting.Begin(writer, Answers, owner));
        }

        static void HearHit(GraphWriter writer)
        {
            var (from, words, grows) = ResizerGraphs.HearThing(writer);
            var told = TimedGame.Number(writer, words);
            var index = Whole(writer, writer.Maths("Clamp", writer.Maths("Repeat", told, ShotStep), 0f, writer.Subtract(writer.Get(Resizable), 1f)));
            var heard = writer.InOrder(from, writer.Set(Heard, index), Put(writer, HeardUntil, Heard, writer.Plus(SoundGraphs.Now(writer), HeardFor)),
                writer.Set(Shots, writer.Maths("Floor", writer.Over(told, ShotStep))));
            var tell = writer.Add(new SendOneShot());
            writer.Feed(writer.Reading(NoRoom, Told(writer, writer.Get(Heard), writer.Get(Shots)), ""), tell.data);
            writer.Flow(OpenHand(writer, heard, Heard, grows), tell.inputTrigger);
        }

        // Opens this player's hand, unless the thing would grow into their body or is as large as it gets: then it stays shut, and the flow goes on.
        static ControlOutput OpenHand(GraphWriter writer, ControlOutput from, string index, ValueOutput grows)
        {
            var growing = writer.When(grows);
            writer.Flow(from, growing.enter);
            var size = Of(writer, Sizes, index);
            var larger = writer.Maths("Min", writer.Times(size, 2f), Of(writer, Largest, index));
            var grown = writer.Subtract(larger, Of(writer, Shown, index));
            var hasRoom = writer.When(writer.Both(writer.IsMore(writer.Subtract(larger, size), SameSize), writer.Not(MeetsPlayer(writer, index, larger, grown))));
            writer.Flow(growing.ifTrue, hasRoom.enter);
            var release = Homecoming.LetGo(writer, writer.Read(typeof(Component), "gameObject", Of(writer, Things, index)));
            writer.Flow(Resting.Joined(writer, growing.ifFalse, hasRoom.ifTrue), release.inputTrigger);
            return hasRoom.ifFalse;
        }

        // An upright box round the thing at its next size, from where it reaches now down to where it can fall. Only this copy's own player is on that layer.
        static ValueOutput MeetsPlayer(GraphWriter writer, string index, ValueOutput larger, ValueOutput grown)
        {
            var thing = Of(writer, Things, index);
            var half = Of(writer, Halves, index);
            ValueOutput Share(string axis, string side, string along) => writer.Product(writer.Maths("Abs", writer.Read(typeof(Vector3), along, writer.Read(typeof(Transform), axis, thing))), writer.Read(typeof(Vector3), side, half));
            ValueOutput Reaches(string along) => writer.Plus(writer.Plus(Share("right", "x", along), Share("up", "y", along)), Share("forward", "z", along));
            var tall = Reaches("y");
            var middle = writer.Sum(writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(Vector3) }, thing, Of(writer, Middles, index)).result,
                writer.Scaled(Vector3.up, writer.Subtract(writer.Product(tall, grown), Falls / 2f)));
            var reach = writer.Sum(writer.Scaled(Vector3.right, writer.Product(Reaches("x"), larger)), writer.Scaled(Vector3.up, writer.Plus(writer.Product(tall, larger), Falls / 2f)),
                writer.Scaled(Vector3.forward, writer.Product(Reaches("z"), larger)));
            return writer.Call(typeof(Physics), "CheckBox", new[] { typeof(Vector3), typeof(Vector3), typeof(Quaternion), typeof(int), typeof(QueryTriggerInteraction) }, null,
                middle, reach, Quaternion.identity, 1 << PlayerBodyLayer, QueryTriggerInteraction.Ignore).result;
        }

        // Another player's copy says that they are in the way of the thing this copy is about to change.
        static void HearNoRoom(GraphWriter writer)
        {
            var heard = writer.Add(new OnOneShot());
            var isAnswer = writer.When(writer.Call(typeof(string), "StartsWith", new[] { typeof(string) }, heard.result, NoRoom).result);
            writer.Flow(heard.trigger, isAnswer.enter);
            var waits = writer.When(writer.Both(writer.IsMore(writer.Get(Struck), -0.5f), writer.Get(Grows)));
            writer.Flow(isAnswer.ifTrue, waits.enter);
            var told = TimedGame.Number(writer, writer.Call(typeof(string), "Substring", new[] { typeof(int) }, heard.result, NoRoom.Length).result);
            var off = writer.Maths("Abs", writer.Subtract(told, Told(writer, writer.Get(Struck), writer.Get(Shots))));
            var isOurs = writer.When(writer.IsMore(0.5f, off));
            writer.Flow(waits.ifTrue, isOurs.enter);
            Refuse(writer, isOurs.ifTrue);
        }

        static void Refuse(GraphWriter writer, ControlOutput from) =>
            writer.InOrder(Play(writer, from, Of(writer, Things, Struck), ResizerGraphs.Swap), writer.Set(Struck, -1));

        static void Follow(GraphWriter writer)
        {
            var heard = Names.Select((_, index) =>
            {
                var (from, value) = TimedGame.ChangedAt(writer, writer.Add(new Literal(typeof(string), Key + index)).output);
                var size = writer.Maths("Clamp", writer.Times(TimedGame.Number(writer, value), 0.01f), PlayerSize.Smallest, PlayerSize.Largest);
                return writer.InOrder(from, writer.Set(Fit, index), Put(writer, Sizes, Fit, size));
            }).ToArray();
            FitOne(writer, Resting.Joined(writer, heard));
        }

        // On every copy. A new size only starts a change; any other difference is put right at once.
        static ControlOutput FitOne(GraphWriter writer, ControlOutput from)
        {
            var thing = Of(writer, Things, Fit);
            var size = Of(writer, Sizes, Fit);
            var isNew = writer.When(writer.Not(writer.IsSame(size, Of(writer, Applied, Fit))));
            writer.Flow(from, isNew.enter);

            var share = writer.Over(Of(writer, Shown, Fit), WorldSize(writer, thing));
            var differs = writer.When(writer.IsMore(writer.Maths("Abs", writer.Subtract(share, 1f)), SameSize));
            writer.Flow(isNew.ifFalse, differs.enter);
            var told = writer.Call(typeof(string), "Concat", new[] { typeof(string), typeof(string), typeof(string) }, null, "Thing size: ", Of(writer, Labels, Fit), writer.Reading(" was at ", writer.Times(WorldSize(writer, thing), 100f), "%, put right")).result;
            var rescaled = Rescale(writer, thing, share);
            writer.InOrder(differs.ifTrue, writer.Call(typeof(Debug), "Log", new[] { typeof(object) }, null, told), rescaled);

            var now = SoundGraphs.Now(writer);
            var isShot = writer.IsMore(Of(writer, HeardUntil, Fit), now);
            var isUnderWay = writer.Not(writer.IsSame(Of(writer, Shown, Fit), Of(writer, Applied, Fit)));
            var isOfStand = writer.Both(writer.IsMore(writer.Get(Fit), Props.Length - 0.5f), writer.IsMore((float)FirstVehicle, writer.Get(Fit)));
            // Who joins hears of a size without having heard its shot, and finds it done.
            var seconds = writer.Choose(isShot, ChangeSeconds, writer.Choose(writer.IsSame(size, OwnSize), writer.Choose(isOfStand, StandChangeSeconds, ChangeSeconds), writer.Choose(isUnderWay, ChangeSeconds, 0f)));
            var began = writer.InOrder(isNew.ifTrue, Put(writer, Lasts, Fit, seconds), Put(writer, Applied, Fit, size), Put(writer, From, Fit, Of(writer, Shown, Fit)), Put(writer, Began, Fit, now),
                Put(writer, GoesHome, Fit, false), Put(writer, Since, Fit, now), Put(writer, Spots, Fit, writer.Read(typeof(Transform), "position", thing)),
                writer.Set(ChangesUntil, writer.Plus(now, ChangeSeconds + AsksEvery)));
            var hasSeat = writer.When(IsVehicle(writer, Fit));
            writer.Flow(began, hasSeat.enter);
            var ofVehicle = writer.Times(writer.Subtract(writer.Get(Fit), (float)FirstVehicle), VehicleSizes.Length);
            var ofSize = writer.Plus(writer.Maths("Log", size, 2f), 1f);
            var posed = writer.InOrder(hasSeat.ifTrue, writer.Write(typeof(BSSeat), "Pose", SeatOf(writer, Fit), writer.Item(writer.Get(Poses), Whole(writer, writer.Plus(ofVehicle, ofSize)))));
            var heard = writer.When(isShot);
            writer.Flow(Resting.Joined(writer, hasSeat.ifFalse, posed), heard.enter);
            // One shot is one change: a stand's button right after it has its own pace.
            var played = Play(writer, writer.InOrder(heard.ifTrue, Put(writer, HeardUntil, Fit, 0f)), thing, ResizerGraphs.Resizes);
            return Resting.Joined(writer, played, heard.ifFalse, rescaled.assigned, differs.ifFalse);
        }

        // It counts the size of whatever a hand has hung it under, so a small or a large hand doesn't change it.
        static ValueOutput WorldSize(GraphWriter writer, ValueOutput thing) => writer.Read(typeof(Vector3), "x", writer.Read(typeof(Transform), "lossyScale", thing));

        static SetMember Rescale(GraphWriter writer, ValueOutput thing, ValueOutput share) =>
            writer.Write(typeof(Transform), "localScale", thing, writer.Scaled(writer.Read(typeof(Transform), "localScale", thing), share));

        // Every copy takes its own things there step by step, in the physics' step, so that what lies on a growing thing is carried and not hit. At rest it is one comparison a step.
        static void Change(GraphWriter writer)
        {
            var changes = writer.When(writer.IsMore(writer.Get(ChangesUntil), SoundGraphs.Now(writer)));
            writer.Flow(writer.Add(new FixedUpdate()).trigger, changes.enter);
            var each = writer.Add(new For());
            writer.Feed(Names.Length, each.lastIndex);
            writer.Flow(changes.ifTrue, each.enter);
            var isUnderWay = writer.When(writer.Not(writer.IsSame(Of(writer, Shown, Step), Of(writer, Applied, Step))));
            writer.Flow(writer.InOrder(each.body, writer.Set(Step, each.currentIndex)), isUnderWay.enter);

            var share = writer.Over(writer.Subtract(SoundGraphs.Now(writer), Of(writer, Began, Step)), writer.Maths("Max", Of(writer, Lasts, Step), 0.001f));
            var (first, last) = (Of(writer, From, Step), Of(writer, Applied, Step));
            // The same share of its size in every step, so that doubling and halving look alike.
            var size = writer.Choose(writer.IsMore(1f, share), writer.Product(first, writer.Maths("Pow", writer.Over(last, first), writer.Maths("SmoothStep", 0f, 1f, share))), last);
            var isOurs = writer.When(writer.Both(Owns(writer, Step), writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", Of(writer, Bodies, Step)))));
            writer.Flow(writer.InOrder(isUnderWay.ifTrue, writer.Set(Eased, size)), isOurs.enter);
            var kept = KeepFoot(writer, isOurs.ifTrue);

            var thing = Of(writer, Things, Step);
            var weighs = writer.When(writer.IsMore(Of(writer, Weights, Step), 0f));
            writer.Flow(writer.InOrder(Resting.Joined(writer, kept, isOurs.ifFalse), Rescale(writer, thing, writer.Over(writer.Get(Eased), WorldSize(writer, thing))), Put(writer, Shown, Step, writer.Get(Eased))), weighs.enter);
            var weighed = writer.InOrder(weighs.ifTrue, writer.Write(typeof(Rigidbody), "mass", Of(writer, Bodies, Step), writer.Maths("Max", writer.Product(Of(writer, Weights, Step), writer.Maths("Pow", writer.Get(Eased), 3f)), LeastKilograms)));

            var isThere = writer.When(writer.Both(Of(writer, GoesHome, Step), writer.IsSame(writer.Get(Eased), last)));
            writer.Flow(Resting.Joined(writer, weighed, weighs.ifFalse), isThere.enter);
            var lies = writer.When(writer.Both(Owns(writer, Step), writer.IsMore(Moved, writer.Length(writer.Less(writer.Read(typeof(Transform), "position", thing), Of(writer, Spots, Step))))));
            writer.Flow(writer.InOrder(isThere.ifTrue, Put(writer, GoesHome, Step, false)), lies.enter);
            writer.InOrder(lies.ifTrue, Homecoming.Place(writer, thing, Of(writer, Bodies, Step), Of(writer, Homes, Step), Of(writer, Turns, Step)));
        }

        // Some have their middle where they are placed, and any can lie on its side: it changes about the middle of its foot, or it would grow into the floor.
        static ControlOutput KeepFoot(GraphWriter writer, ControlOutput from)
        {
            var thing = Of(writer, Things, Step);
            var toMiddle = writer.Call(typeof(Quaternion), "op_Multiply", new[] { typeof(Quaternion), typeof(Vector3) }, null, writer.Read(typeof(Transform), "rotation", thing), Of(writer, Middles, Step)).result;
            var moves = writer.Scaled(writer.Less(writer.Scaled(Vector3.up, Tall(writer, Step)), toMiddle), writer.Subtract(writer.Get(Eased), Of(writer, Shown, Step)));
            // Whatever stands on its foot already keeps its place, and its smooth way across the screen.
            var isOff = writer.When(writer.IsMore(writer.Length(moves), LeastMove));
            writer.Flow(from, isOff.enter);
            var body = Of(writer, Bodies, Step);
            var spot = writer.Set(Middle, moves);
            var moved = writer.InOrder(isOff.ifTrue, spot, writer.Write(typeof(Rigidbody), "position", body, writer.Sum(writer.Read(typeof(Rigidbody), "position", body), writer.Get(Middle))),
                Put(writer, Spots, Step, writer.Sum(Of(writer, Spots, Step), writer.Get(Middle))));
            return Resting.Joined(writer, moved, isOff.ifFalse);
        }

        // From its middle down to its foot at its own size, whichever side it lies on.
        static ValueOutput Tall(GraphWriter writer, string index)
        {
            var thing = Of(writer, Things, index);
            var half = Of(writer, Halves, index);
            ValueOutput Rises(string axis, string along) => writer.Product(writer.Maths("Abs", writer.Read(typeof(Vector3), "y", writer.Read(typeof(Transform), axis, thing))), writer.Read(typeof(Vector3), along, half));
            return writer.Plus(writer.Plus(Rises("right", "x"), Rises("up", "y")), Rises("forward", "z"));
        }

        static ControlOutput Play(GraphWriter writer, ControlOutput from, ValueOutput thing, WorldSound sound) =>
            SoundGraphs.Play(writer, writer.InOrder(from, writer.Write(typeof(Transform), "position", SoundGraphs.TransformOf(writer, Sound), writer.Read(typeof(Transform), "position", thing))), Sound, sound.Name, sound.Volume);

        static SetSpaceStateValue Store(GraphWriter writer, string index, ValueOutput size) =>
            TimedGame.StoreAt(writer, writer.Reading(Key, writer.Get(index), ""), writer.Reading("", writer.Times(size, 100f), ""));

        // The shooter's copy waits until it has the thing to itself, then changes it for everyone.
        static void Answer(GraphWriter writer)
        {
            var now = SoundGraphs.Now(writer);
            var isFresh = writer.When(writer.Get(Fresh));
            writer.Flow(Resting.FramesWhile(writer, Answers, writer.IsMore(writer.Get(Struck), -0.5f)), isFresh.enter);
            var full = OpenHand(writer, writer.InOrder(isFresh.ifTrue, writer.Set(Fresh, false)), Struck, writer.Get(Grows));
            var due = writer.When(writer.IsMore(now, writer.Get(StrikeAt)));
            writer.Flow(isFresh.ifFalse, due.enter);
            var isReady = writer.When(writer.Both(Owns(writer, Struck), writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", Of(writer, Bodies, Struck)))));
            writer.Flow(due.ifTrue, isReady.enter);
            var asks = writer.When(writer.IsMore(now, writer.Get(AskAt)));
            writer.Flow(isReady.ifFalse, asks.enter);
            writer.InOrder(asks.ifTrue, writer.Set(AskAt, writer.Plus(now, AsksEvery)), writer.Call(typeof(BSSyncedObject), "_TakeOwnership", Type.EmptyTypes, Of(writer, Syncs, Struck)));
            var tooLong = writer.When(writer.IsMore(now, writer.Plus(writer.Get(StrikeAt), AnswersWithin)));
            writer.Flow(asks.ifFalse, tooLong.enter);

            var (free, taken) = WhenEmpty(writer, isReady.ifTrue, Struck);
            var size = Of(writer, Sizes, Struck);
            var next = writer.Set(Next, writer.Maths("Clamp", writer.Product(size, writer.Choose(writer.Get(Grows), 2f, 0.5f)), Of(writer, Smallest, Struck), Of(writer, Largest, Struck)));
            var changes = writer.When(writer.Not(writer.IsSame(writer.Get(Next), size)));
            writer.Flow(writer.InOrder(free, next), changes.enter);
            var fits = WhenRoom(writer, changes.ifTrue, Of(writer, Shown, Struck));
            var sized = FitOne(writer, writer.InOrder(fits.ifFalse, Put(writer, Sizes, Struck, writer.Get(Next)), writer.Set(Fit, writer.Get(Struck))));
            writer.InOrder(sized, Store(writer, Struck, writer.Get(Next)), writer.Set(Struck, -1));
            Refuse(writer, Resting.Joined(writer, full, tooLong.ifTrue, taken, changes.ifFalse, fits.ifTrue));
        }

        // A vehicle with somebody in its seat keeps its size.
        static (ControlOutput free, ControlOutput taken) WhenEmpty(GraphWriter writer, ControlOutput from, string index)
        {
            var hasSeat = writer.When(IsVehicle(writer, index));
            writer.Flow(from, hasSeat.enter);
            var isTaken = writer.When(Mounts.IsTaken(writer, SeatOf(writer, index)));
            writer.Flow(hasSeat.ifTrue, isTaken.enter);
            return (Resting.Joined(writer, hasSeat.ifFalse, isTaken.ifFalse), isTaken.ifTrue);
        }

        // It changes about the middle of its foot, whichever side it lies on. True when a wall, a ceiling or this player is in its way.
        static If WhenRoom(GraphWriter writer, ControlOutput from, ValueOutput size)
        {
            var thing = Of(writer, Things, Struck);
            var half = Of(writer, Halves, Struck);
            var turn = writer.Read(typeof(Transform), "rotation", thing);
            var tall = Tall(writer, Struck);
            var rise = writer.Plus(writer.Product(tall, writer.Subtract(writer.Get(Next), size)), Clearance);
            var middle = writer.Sum(writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(Vector3) }, thing, Of(writer, Middles, Struck)).result, writer.Scaled(Vector3.up, rise));
            // A ball that has rolled, or a mallet on its side, reaches less far down than its box, which would then meet the floor. A vehicle stands upright, and its own hull is in the way of the ray.
            var under = writer.Ray(writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(Vector3) }, thing, Of(writer, Middles, Struck)).result, Vector3.down,
                writer.Choose(writer.IsMore(Of(writer, Weights, Struck), 0f), writer.Plus(writer.Product(writer.Length(half), size), Clearance), 0f), LiesOn);
            var stands = writer.Plus(writer.Plus(writer.Read(typeof(Vector3), "y", writer.Read(typeof(RaycastHit), "point", under.outputParameters[2])), writer.Product(tall, writer.Get(Next))), Clearance);
            var sinks = writer.Choose(under.result, writer.Maths("Max", writer.Subtract(stands, writer.Read(typeof(Vector3), "y", writer.Get(Middle))), 0f), 0f);
            var around = writer.Call(typeof(Physics), "OverlapBox", new[] { typeof(Vector3), typeof(Vector3), typeof(Quaternion), typeof(int), typeof(QueryTriggerInteraction) }, null,
                writer.Get(Middle), writer.Scaled(half, writer.Times(writer.Get(Next), RoomTaken)), turn, PhaserGraphs.Solid | 1 << PlayerBodyLayer, QueryTriggerInteraction.Ignore);
            var each = writer.Add(new ForEach());
            writer.Feed(around.result, each.collection);
            writer.Flow(writer.InOrder(from, writer.Set(Middle, middle), under, writer.Set(Middle, writer.Sum(writer.Get(Middle), writer.Scaled(Vector3.up, sinks))), writer.Set(Blocked, false), around), each.enter);
            var isLoose = writer.Add(new NullCheck());
            writer.Feed(writer.Read(typeof(Collider), "attachedRigidbody", each.currentItem), isLoose.input);
            writer.Flow(each.body, isLoose.enter);
            var isPlayer = writer.When(writer.IsSame(writer.Read(typeof(GameObject), "layer", writer.Read(typeof(Component), "gameObject", each.currentItem)), PlayerBodyLayer));
            writer.Flow(isLoose.ifNotNull, isPlayer.enter);
            var block = writer.Set(Blocked, true);
            writer.Flow(isLoose.ifNull, block.assign);
            writer.Flow(isPlayer.ifTrue, block.assign);
            var blocked = writer.When(writer.Both(writer.Get(Grows), writer.Get(Blocked)));
            writer.Flow(each.exit, blocked.enter);
            return blocked;
        }

        // A few things at each look. One that was resized gets its own size back when it has gone home, or has lain untouched for as long as anything here.
        static void LookAfterNext(GraphWriter writer, ControlOutput from)
        {
            var isResized = writer.When(writer.Both(writer.IsMore(writer.Get(Resizable), writer.Get(At)), writer.Not(writer.IsSame(Of(writer, Sizes, At), OwnSize))));
            writer.Flow(FitOne(writer, LetHandsThrough(writer, writer.InOrder(from, writer.Set(At, writer.PlaceAfter(At, Things)), writer.Set(Fit, writer.Get(At))))), isResized.enter);

            var now = SoundGraphs.Now(writer);
            var spot = writer.Read(typeof(Transform), "position", Of(writer, Things, At));
            var moved = writer.When(writer.IsMore(writer.Length(writer.Less(spot, Of(writer, Spots, At))), Moved));
            writer.Flow(isResized.ifTrue, moved.enter);
            var watched = Resting.Joined(writer, writer.InOrder(moved.ifTrue, Put(writer, Spots, At, spot), Put(writer, Since, At, now)), moved.ifFalse);
            var fromHome = writer.Length(writer.Less(spot, Of(writer, Homes, At)));
            var isOurs = writer.When(Owns(writer, At));
            writer.Flow(writer.InOrder(watched, Put(writer, WentAway, At, writer.Either(Of(writer, WentAway, At), writer.IsMore(fromHome, Away)))), isOurs.enter);
            var cameHome = writer.When(writer.Both(Of(writer, WentAway, At), writer.IsMore(AtHome, fromHome)));
            writer.Flow(isOurs.ifTrue, cameHome.enter);
            Restore(writer, cameHome.ifTrue, At);

            var isLate = writer.When(writer.IsMore(writer.Subtract(now, Of(writer, Since, At)), LiesFor));
            writer.Flow(cameHome.ifFalse, isLate.enter);
            var (free, _) = WhenEmpty(writer, isLate.ifTrue, At);
            var isVehicle = writer.When(IsVehicle(writer, At));
            writer.Flow(free, isVehicle.enter);
            // The page sends the vehicles home itself.
            Restore(writer, isVehicle.ifTrue, At);
            // A hand that carries a body keeps it awake, however still it is held.
            var lies = writer.When(writer.Call(typeof(Rigidbody), "IsSleeping", Type.EmptyTypes, Of(writer, Bodies, At)).result);
            writer.Flow(isVehicle.ifFalse, lies.enter);
            writer.InOrder(Restore(writer, lies.ifTrue, At), Put(writer, GoesHome, At, true));
        }

        // Hands are tied to the body, so a thing they can't push along would stop the player by them. It can still be grabbed.
        static ControlOutput LetHandsThrough(GraphWriter writer, ControlOutput from)
        {
            const int hands = 1 << LayerPanels.HandLayer;
            var isLoose = writer.When(writer.Not(IsVehicle(writer, At)));
            writer.Flow(from, isLoose.enter);
            var body = Of(writer, Bodies, At);
            var isTooHeavy = writer.IsMore(writer.Read(typeof(Rigidbody), "mass", body), writer.Times(writer.Maths("Pow", writer.GetFrom(writer.Get(Player), PlayerSize.Size), PushGrows), PushedAtMost));
            var wanted = writer.Choose(isTooHeavy, hands, 0);
            var has = LatchkeyWay.Excluded(writer, body);
            // Two questions, as a graph works out every value again each time it is read, and the first is nearly always the only one.
            var isRight = writer.When(writer.IsSame(has, wanted));
            writer.Flow(isLoose.ifTrue, isRight.enter);
            // Any other mask is the Latchkey's, on its way through a doorway.
            var changes = writer.When(writer.Either(writer.IsSame(has, 0), writer.IsSame(has, hands)));
            writer.Flow(isRight.ifFalse, changes.enter);
            return Resting.Joined(writer, isLoose.ifFalse, isRight.ifTrue, changes.ifFalse, LatchkeyWay.Exclude(writer, changes.ifTrue, body, wanted));
        }

        static ControlOutput Restore(GraphWriter writer, ControlOutput from, string index) =>
            writer.InOrder(FitOne(writer, writer.InOrder(from, Put(writer, Sizes, index, OwnSize), Put(writer, WentAway, index, false), writer.Set(Fit, writer.Get(index)))),
                Store(writer, index, writer.Add(new Literal(typeof(float), OwnSize)).output));

        static void HearStands(GraphWriter writer)
        {
            var first = Props.Length;
            foreach (var (game, crates) in Stands)
            {
                var pressed = Resting.Joined(writer, StandButtons.Select(button => TimedGame.Pressed(writer, ButtonOf(game, button))).ToArray());
                foreach (var index in Enumerable.Range(first, crates.Length)) pressed = GiveOwnSize(writer, pressed, index, null);
                first += crates.Length;
            }
        }

        static void HearVehiclesButton(GraphWriter writer)
        {
            var pressed = TimedGame.Pressed(writer, VehiclesButton);
            foreach (var index in Enumerable.Range(FirstVehicle, Vehicles.Length)) pressed = GiveOwnSize(writer, pressed, index, writer.Item(writer.Get(Seats), index - FirstVehicle));
        }

        // Through the room, so every copy follows. A thing with a seat keeps its size while someone sits in it.
        static ControlOutput GiveOwnSize(GraphWriter writer, ControlOutput from, int index, ValueOutput seat)
        {
            var isResized = writer.Not(writer.IsSame(writer.Item(writer.Get(Sizes), index), OwnSize));
            var changes = writer.When(seat == null ? isResized : writer.Both(isResized, writer.Not(Mounts.IsTaken(writer, seat))));
            writer.Flow(from, changes.enter);
            return Resting.Joined(writer, writer.InOrder(changes.ifTrue, writer.SetItem(writer.Get(HeardUntil), index, 0f), TimedGame.StoreAt(writer, writer.Add(new Literal(typeof(string), Key + index)).output, "100")), changes.ifFalse);
        }
    }
}
