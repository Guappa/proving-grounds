using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using SideQuest.FlexaBody;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TestField.Building
{
    // Makes the player bigger and smaller with the Resizer in Play mode and tries what a player does at each size: one line a check in `Temp`, END last.
    public static class ResizerTrials
    {
        const float Settle = 1f, ChangesWithin = 3f, WalkSeconds = 0.5f, SkewAtMost = 3f, WalksAtLeast = 0.15f, SameSize = 0.02f, ToOwnFeet = -72f, NextShot = 0.65f, SafeFor = 3.2f, GetsOnWithin = 12f;
        const float SlabThick = 0.1f, SlabWide = 3f, BesideWall = 0.35f, Surface = -0.15f, FloatsOver = 0.2f, FloatsWithin = 0.05f, BlockedFor = 2.5f, SwapWithin = 0.6f, OtherChest = 0.35f, ShotFrom = 1.5f, OtherFiresIn = 2.5f, StepsUpTo = 0.7f;
        const int SwapRounds = 12;
        const int WalkingBallLayer = 23, FramesPressed = 3;
        static readonly Vector3 Hall = new Vector3(0f, 0f, 14f), PoolMiddle = new Vector3(-28f, 0f, 89f), InFrontOfWall = new Vector3(11.4f, 0f, 14f);
        static readonly (Key key, float turn)[] Ways = { (Key.W, 0f), (Key.D, 90f), (Key.S, 180f), (Key.A, -90f) };
        static readonly float[] OtherSizes = { 0.25f, 0.5f, 2f, 4f };

        static Transform Head => Camera.main.transform;
        static VariableDeclarations Player => Variables.Object(GameObject.Find(PlayerSize.Root));
        static Transform Gun => GameObject.Find($"{Resizer.Root}/{Resizer.GunName}").transform;
        internal static float Size => Player.Get<float>("size");
        static GameObject Panel => Player.Get<GameObject>("panel");
        static string Told => Panel.activeInHierarchy ? $"button shown, \"{Panel.GetComponentsInChildren<TMPro.TMP_Text>().First(words => words.name == "Line").text}\"" : "no button";

        // `parts`: swap, swaps (needs a second player), steps, feet, button, wall, roof, cart, train, pool, openings, askew, leaveOnTrain, leaveInCart, leaveStanding (these three load another page, so they come last).
        public static void Start(string file, params string[] parts)
        {
            var path = DoorwayTrials.Prepare(file);
            var trials = new Dictionary<string, Func<string, string, IEnumerator>>
            {
                ["swap"] = SwapOnce, ["swaps"] = SwapsAfterTheOther, ["steps"] = Steps, ["feet"] = AtFeet, ["button"] = PressButton, ["wall"] = BesideAWall, ["roof"] = UnderARoof, ["cart"] = InTheCart, ["train"] = OnTheTrain, ["pool"] = InThePool, ["openings"] = ThroughOpenings, ["askew"] = ArrivesAskew, ["leaveOnTrain"] = LeavesOnTheTrain, ["leaveInCart"] = LeavesInTheCart, ["leaveStanding"] = LeavesStanding, 
            };
            DoorwayTrials.Run(path, parts.Select(part => Flat(trials[part](path, file))).GetEnumerator());
        }

        internal static IEnumerator Flat(IEnumerator trial)
        {
            var open = new Stack<IEnumerator>();
            open.Push(trial);
            while (open.Count > 0)
            {
                var top = open.Peek();
                if (!top.MoveNext()) open.Pop();
                else if (top.Current is IEnumerator inner) open.Push(inner);
                else yield return top.Current;
            }
        }

        static void Say(string path, bool isRight, string words) => File.AppendAllText(path, $"{(isRight ? "ok" : "FAIL")} {words}\n");

        static Collider WalkingBall() => UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).FirstOrDefault(part => part.gameObject.layer == WalkingBallLayer && part.name == "LocoBall" && part.attachedRigidbody != null);

        static float BallSize() => BSFlexaPlayer.Instance.Ball.transform.localScale.x;

        // From a player's own shot at the floor by their feet, as Strike changes it for a hit by somebody else.
        static void Hit(float factor)
        {
            Player.Set(PlayerSize.Wanted, Mathf.Clamp(Player.Get<float>(PlayerSize.Wanted) * factor, PlayerSize.Smallest, PlayerSize.Largest));
            Player.Set(PlayerSize.Rests, false);
        }

        internal static IEnumerator Become(float size)
        {
            Player.Set(PlayerSize.Wanted, size);
            Player.Set(PlayerSize.Rests, false);
            yield return Until(() => IsAsBig(size));
            yield return Settle;
        }

        static bool IsAsBig(float size) => Mathf.Abs(Size / size - 1f) < SameSize && Mathf.Abs(BallSize() / size - 1f) < SameSize && Player.Get<float>("step") < 0.5f;

        static IEnumerator Until(Func<bool> isSo)
        {
            for (var began = Time.time; !isSo() && Time.time - began < ChangesWithin;) yield return 0f;
        }

        static IEnumerator Take()
        {
            var hand = BSFlexaPlayer.Instance.RightGrabHand;
            if (hand.IsGrabbing) hand.ReleaseGrab();
            yield return GunAimTrials.Look(0f);
            yield return CarryTrials.PickUp(Gun.Find(GunGrips.FlatScreen).GetComponent<Collider>());
        }

        static void Pull() => EventBus.Trigger("OnGunTrigger", new CustomEventArgs(BSScene.UnityId(Gun.Find(GunGrips.FlatScreen).gameObject).ToString(), new object[] { HandSide.RIGHT }));

        // From this player at the other one's chest, with the gun out of the hand.
        public static void ShootOther()
        {
            var other = BSScene.Instance().users.First(user => !user.isLocal).Head.position;
            var way = Vector3.ProjectOnPlane(other - Head.position, Vector3.up).normalized;
            var chest = other + Vector3.down * OtherChest;
            WatcherTrials.Shoot(Gun, chest - way * ShotFrom, chest);
        }

        public static void PressNormalSize()
        {
            var button = Player.Get<GameObject>("button");
            BSScene.Instance().Click(button, button.transform.position, -button.transform.forward);
        }

        // This copy's own size and how the shared gun stands on it.
        public static string Standing()
        {
            var gun = Variables.Object(Gun.gameObject);
            return $"{Time.time:0.0} size {Size}, wanted {Player.Get<float>(PlayerSize.Wanted)}, on step {Player.Get<float>(PlayerSize.Step):0} with {Player.Get<float>(PlayerSize.BallsFound):0} walking balls, {(Player.Get<bool>(PlayerSize.Rests) ? "resting" : "awake")}, ball {BallSize():0.000}, eyes {Head.position.y:0.00} m, {Told}; gun mode {gun.Get<string>("mode")}, " +
                $"grow lamp {gun.Get<GameObject>("lampGrow").activeSelf}, shrink lamp {gun.Get<GameObject>("lampShrink").activeSelf}, folded {gun.Get<float>("folded"):0.00}, line {gun.Get<Renderer>("line").sharedMaterial.name}, " +
                $"last shot {gun.Get<string>("shown")} at \"{gun.Get<string>("target")}\"";
        }

        static IEnumerator Tap(Key key)
        {
            DoorwayTrials.Keys(key);
            yield return 0.12f;
            DoorwayTrials.Keys();
        }

        // As a player does: walks up to the gun and picks it up where it lies. What another player owns can't be moved to the hand first, as their copy puts it back.
        static IEnumerator TakeWhereItLies()
        {
            var grip = Gun.Find(GunGrips.FlatScreen).GetComponent<Collider>();
            var hand = BSFlexaPlayer.Instance.RightGrabHand;
            if (hand.IsGrabbing) hand.ReleaseGrab();
            PlaySteps.Teleport(Vector3.ProjectOnPlane(grip.bounds.center, Vector3.up) + Vector3.back * StepsUpTo, Vector3.forward);
            yield return Settle;
            ScreenGrabSystem.RequestPickupAt(grip.bounds.center);
            yield return Until(() => hand.IsGrabbing);
            yield return Settle;
        }

        static IEnumerator SwapOnce(string path, string file) => Swap(path, Take());

        static IEnumerator Swap(string path, IEnumerator take)
        {
            yield return take;
            var state = Variables.Object(Gun.gameObject);
            var before = state.Get<string>("mode");
            yield return Tap(Key.Digit4);
            yield return Until(() => state.Get<string>("mode") != before);
            yield return SwapWithin;
            BSFlexaPlayer.Instance.RightGrabHand.ReleaseGrab();
            Say(path, state.Get<string>("mode") != before, $"swap once | {Standing()}");
        }

        // Swaps with 4 over and over, each other time right after the second player has fired the gun, and writes what reached the gun in which order.
        static IEnumerator SwapsAfterTheOther(string path, string file)
        {
            var state = Variables.Object(Gun.gameObject);
            var synced = Gun.GetComponent<BSSyncedObject>();
            var hand = BSFlexaPlayer.Instance.RightGrabHand;
            var began = Time.time;
            var last = "";
            void Tell(string words) => File.AppendAllText(path, $"  {Time.time - began:0.000} {words}\n");
            string Now() => $"held {state.Get<bool>("held")}, hand holds {hand.IsGrabbing}, mode {state.Get<string>("mode")}, own {synced._DoIOwn()}, kinematic {Gun.GetComponent<Rigidbody>().isKinematic}";
            void Look()
            {
                if (Keyboard.current.digit4Key.wasPressedThisFrame) Tell("4 reaches the input system");
                var now = Now();
                if (now != last) Tell(now);
                last = now;
            }
            var keyed = new EventHook("OnJsReturnValue", null, ResizerGraphs.SwapMessage);
            var changed = new EventHook("OnSpaceStateValueChanged");
            Action<CustomEventArgs> onKey = _ => Tell("the page's swap arrives, " + Now());
            Action<CustomEventArgs> onState = told => { if (told.name == ResizerGraphs.Keys + "mode") Tell($"the room says mode \"{told.arguments[0]}\", deleted {told.arguments[3]}"); };
            EventBus.Register(keyed, onKey);
            EventBus.Register(changed, onState);
            Application.onBeforeRender += Look;
            try
            {
                for (var round = 0; round < SwapRounds; round++)
                {
                    var isAfterOther = round % 2 == 0;
                    if (isAfterOther)
                    {
                        WatcherTrials.Order(1000 * (int)began + round, "resize");
                        yield return OtherFiresIn;
                    }
                    began = Time.time;
                    File.AppendAllText(path, $"round {round + 1}, {(isAfterOther ? "the other player fired last" : "nobody else fired")}\n");
                    if (Player.Get<float>(PlayerSize.Wanted) != PlayerSize.OwnSize) yield return Become(PlayerSize.OwnSize);
                    yield return Swap(path, TakeWhereItLies());
                }
            }
            finally
            {
                Application.onBeforeRender -= Look;
                EventBus.Unregister(keyed, onKey);
                EventBus.Unregister(changed, onState);
            }
        }

        // Swaps with 4, shoots the floor at one's own feet through every size, and walks each way after every change.
        static IEnumerator Steps(string path, string file)
        {
            PlaySteps.Teleport(Hall, Quaternion.Euler(0f, 37f, 0f) * Vector3.forward);
            yield return Settle;
            yield return Take();
            var state = Variables.Object(Gun.gameObject);
            if (!CarryTrials.Holds(Gun.Find(GunGrips.FlatScreen).GetComponent<Collider>()))
            {
                Say(path, false, "steps | the hand didn't take the gun");
                yield break;
            }
            var heading = 37f;
            foreach (var (mode, sizes) in new[] { ("1", new[] { 2f, 4f, 4f }), ("2", new[] { 2f, 1f, 0.5f, 0.25f, 0.25f }), ("1", new[] { 0.5f, 1f }) })
            {
                if (state.Get<string>("mode") != mode)
                {
                    yield return Tap(Key.Digit4);
                    yield return Until(() => state.Get<string>("mode") == mode);
                }
                yield return SwapWithin;
                var line = state.Get<Renderer>("line");
                Say(path, state.Get<string>("mode") == mode, $"swap with 4 | mode {state.Get<string>("mode")}, grow lamp {state.Get<GameObject>("lampGrow").activeSelf}, shrink lamp {state.Get<GameObject>("lampShrink").activeSelf}, folded {state.Get<float>("folded"):0.00}, line {line.sharedMaterial.name} drawn {line.enabled && line.gameObject.activeInHierarchy}");
                yield return GunAimTrials.TakePicture($"{file}-line-{(mode == "1" ? "grow" : "shrink")}");
                foreach (var size in sizes)
                {
                    heading += 71f;
                    PlaySteps.Teleport(Hall, Quaternion.Euler(0f, heading, 0f) * Vector3.forward);
                    yield return Settle;
                    yield return GunAimTrials.Look(ToOwnFeet);
                    yield return NextShot;
                    var before = Size;
                    var (frame, eyes) = (Time.frameCount, Head.position.y);
                    Pull();
                    yield return 0f;
                    var isMe = state.Get<bool>("isMe");
                    yield return Until(() => IsAsBig(size));
                    var took = Time.frameCount - frame;
                    yield return Settle;
                    Say(path, isMe && IsAsBig(size), $"shot at own feet | {before} to {Size}, asked {size}, ball {BallSize():0.000}, {took} frames, eyes {eyes:0.00} to {Head.position.y:0.00} m, own feet {isMe}, {Told}");
                    yield return GunAimTrials.Look(0f);
                    yield return Walk(path, size);
                }
            }
            BSFlexaPlayer.Instance.RightGrabHand.ReleaseGrab();
        }

        // Steps without the mouse look, which a Play window in the background doesn't get: the gun hangs over one's own feet, pointing down.
        static IEnumerator AtFeet(string path, string file)
        {
            const float ahead = 0.3f, over = 0.5f;
            var clearOfWalk = new Vector3(5f, 1f, -5f);
            PlaySteps.Teleport(Hall, Vector3.forward);
            yield return Settle;
            var state = Variables.Object(Gun.gameObject);
            foreach (var (mode, size) in new[] { ("2", 0.5f), ("2", 0.25f), ("1", 0.5f), ("1", 1f) })
            {
                state.Set("mode", mode);
                yield return NextShot;
                var before = Size;
                var spot = new Vector3(Head.position.x, 0f, Head.position.z) + ahead * before * Vector3.forward;
                WatcherTrials.Shoot(Gun, spot + over * before * Vector3.up, spot);
                yield return 0f;
                var isMe = state.Get<bool>("isMe");
                // It would lie in the way of the walk.
                Gun.position = Hall + clearOfWalk;
                yield return Until(() => IsAsBig(size));
                yield return Settle;
                Say(path, isMe && IsAsBig(size) && Measures(size), $"gun at own feet | {before} to {Size}, asked {BSScene.Instance().settings.PlayerScale}, ball {BallSize():0.000}, own feet {isMe}, {Told}");
                yield return Walk(path, size);
            }
        }

        static IEnumerator Walk(string path, float size) =>
            WalkEachWay(size, (isStraight, words) => Say(path, isStraight, $"walking at {size} | {words}"));

        internal static IEnumerator WalkEachWay(float size, Action<bool, string> tell)
        {
            var off = new List<string>();
            var isStraight = true;
            foreach (var (key, turn) in Ways)
            {
                var from = Head.position;
                var way = Quaternion.Euler(0f, turn, 0f) * Vector3.ProjectOnPlane(Head.forward, Vector3.up).normalized;
                DoorwayTrials.Keys(key);
                yield return WalkSeconds;
                var moved = Vector3.ProjectOnPlane(Head.position - from, Vector3.up);
                DoorwayTrials.Keys();
                yield return WalkSeconds;
                var skew = Vector3.Angle(way, moved);
                isStraight &= skew < SkewAtMost && moved.magnitude > WalksAtLeast * size;
                off.Add($"{key} {skew:0.0} deg off over {moved.magnitude:0.00} m");
            }
            tell(isStraight, string.Join(", ", off));
        }

        // Stands in for whoever comes from a world that changed their size without holding the ball: walks askew first, then the arrival's own repair runs.
        static IEnumerator ArrivesAskew(string path, string file)
        {
            const int triesAtMost = 5;
            yield return Until(() => IsAsBig(1f) && !Player.Get<bool>(PlayerSize.Straightens));
            var isAskew = false;
            yield return ThingSizeTrials.Without(new[] { PlayerSize.Root }, MakeAskew());
            Say(path, isAskew, "arrival made askew by a size change without the ball held");
            if (!isAskew) yield break;
            Player.Set(PlayerSize.Straightens, true);
            Player.Set(PlayerSize.Rests, false);
            yield return Until(() => IsAsBig(1f) && !Player.Get<bool>(PlayerSize.Straightens));
            yield return Settle;
            Say(path, IsAsBig(1f) && !Player.Get<bool>(PlayerSize.Straightens), $"arrival's repair | size {Size}, ball {BallSize():0.000}");
            yield return Walk(path, 1f);

            IEnumerator MakeAskew()
            {
                for (var tries = 0; tries < triesAtMost && !isAskew; tries++)
                {
                    yield return ThingSizeTrials.BySdk(PlayerSize.StraighteningSize);
                    yield return ThingSizeTrials.BySdk(1f);
                    yield return WalkEachWay(1f, (isStraight, words) =>
                    {
                        isAskew = !isStraight;
                        File.AppendAllText(path, $"  before the repair | {words}\n");
                    });
                }
            }
        }

        static IEnumerator LeavesOnTheTrain(string path, string file) => LeavesEachWay(path, "on the train", 1f, PlayerSize.RidingSize, () => SitOn(TrainSeat, BesideTrain));

        static IEnumerator LeavesInTheCart(string path, string file) => LeavesEachWay(path, "in the cart", 0.5f, 0.5f, () =>
        {
            var cart = GameObject.Find("HillCartRide").GetComponentInParent<Rigidbody>();
            return SitOn(cart.GetComponentInChildren<BSSeat>(), cart.transform.TransformPoint(new Vector3(-1.4f, 0.1f, 0f)));
        });

        static IEnumerator LeavesStanding(string path, string file) => LeavesEachWay(path, "standing", 0.5f, 0.5f, () => null);

        static readonly Vector3 BesideTrain = new Vector3(28f, 0f, 110f);

        static BSSeat TrainSeat => GameObject.Find("ToyTrain").GetComponentsInChildren<BSSeat>().First(each => each.name == "Driver seat");

        static IEnumerator SitOn(BSSeat seat, Vector3 beside)
        {
            PlaySteps.Teleport(beside, Vector3.left);
            yield return Settle;
            seat._Sit();
            for (var asked = Time.time; !seat.IsOccupiedByLocalPlayer && Time.time - asked < GetsOnWithin;) yield return 0f;
        }

        static IEnumerator SeatGoes()
        {
            foreach (var seat in UnityEngine.Object.FindObjectsByType<BSSeat>(FindObjectsSortMode.None).Where(seat => seat.IsOccupiedByLocalPlayer)) seat._Stand();
            yield return Settle;
        }

        static IEnumerator LeavesEachWay(string path, string how, float before, float leavesAt, Func<IEnumerator> sits)
        {
            yield return Until(() => IsAsBig(1f) && !Player.Get<bool>(PlayerSize.Straightens));
            PlaySteps.Teleport(Hall, Vector3.forward);
            yield return Settle;
            yield return Become(before);
            var sit = sits();
            if (sit != null) yield return sit;
            yield return Until(() => IsAsBig(leavesAt));
            yield return Settle;
            var isSeated = BSFlexaPlayer.Instance.IsSeated;
            Say(path, isSeated == (sit != null) && Measures(leavesAt), $"{how} | seated {isSeated}, asked {BSScene.Instance().settings.PlayerScale}, ball {BallSize():0.000}");
            yield return IntoAnotherWorld(path, how);
        }

        static bool Measures(float size) => Mathf.Abs(BallSize() / size - 1f) < SameSize && Mathf.Abs(BSScene.Instance().settings.PlayerScale / size - 1f) < SameSize;

        // Stands in for a real trip in the app's own order, with the ball turned first: the leaving event, a short grace, every graph stopped with the size reset, then the SDK's own page load with fresh settings.
        static IEnumerator IntoAnotherWorld(string path, string how)
        {
            const float graceSeconds = 0.2f, turnedBy = 50f;
            var scene = BSScene.Instance();
            var ball = BSFlexaPlayer.Instance.Ball;
            var left = scene.settings;
            ball.rotation = Quaternion.Euler(0f, turnedBy, 0f);
            EventBus.Trigger("OnUserLeaving", new CustomEventArgs("", new object[] { "switch", true, 0 }));
            var began = Time.frameCount;
            yield return graceSeconds;
            var frames = Time.frameCount - began;
            var machines = UnityEngine.Object.FindObjectsByType<ScriptMachine>(FindObjectsSortMode.None).Where(machine => machine.enabled).ToArray();
            foreach (var machine in machines) machine.enabled = false;
            var (asked, turn) = (left.PlayerScale, ball.rotation.eulerAngles.y);
            left.PlayerScale = 1f;
            for (var frame = 0; frame < FramesPressed; frame++) yield return 0f;
            scene.OnLoad("leaving trial");
            yield return Until(() => scene.settings != left);
            yield return Settle;
            Say(path, scene.settings != left && Measures(1f), $"{how}, the next world | size {scene.settings.PlayerScale}, ball {BallSize():0.000}; as the graphs stopped after {frames} frames: asked {asked}, ball turned {turn:0} degrees");
            yield return SeatGoes();
            PlaySteps.Teleport(Hall, Vector3.forward);
            yield return Settle;
            yield return WalkEachWay(1f, (isStraight, words) => Say(path, isStraight, $"{how}, walking in the next world | {words}"));
            foreach (var (name, value) in new[] { (PlayerSize.Wanted, 1f), (PlayerSize.Size, 1f), (PlayerSize.Step, 0f) }) Player.Set(name, value);
            foreach (var (name, value) in new[] { (PlayerSize.Leaving, false), (PlayerSize.Riding, false), (PlayerSize.Straightens, true), (PlayerSize.Rests, false) }) Player.Set(name, value);
            foreach (var machine in machines.Where(machine => machine != null)) machine.enabled = true;
            yield return Until(() => IsAsBig(1f) && !Player.Get<bool>(PlayerSize.Straightens));
            yield return Settle;
        }

        static IEnumerator Click(Vector3 spot)
        {
            Vector2 at = Camera.main.WorldToScreenPoint(spot);
            for (var frame = 0; frame < 3 * FramesPressed; frame++)
            {
                var isDown = frame >= FramesPressed && frame < 2 * FramesPressed;
                InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = at }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, isDown));
                for (var last = Time.frameCount; Time.frameCount == last;) yield return 0f;
            }
        }

        static IEnumerator PressWithMouse(string path, string where)
        {
            var size = Size;
            var button = Player.Get<GameObject>("button").transform;
            var seen = Camera.main.WorldToViewportPoint(button.position);
            var wide = Vector3.Angle(button.TransformPoint(Vector3.left * 0.15f) - Head.position, button.TransformPoint(Vector3.right * 0.15f) - Head.position);
            var words = $"{Told}, at {seen.x:0.00} {seen.y:0.00} of the view, {seen.z:0.00} m ahead, {wide:0} deg wide";
            yield return Click(button.position);
            yield return Until(() => IsAsBig(1f));
            yield return 0.2f;
            var isBack = IsAsBig(1f) && !Panel.activeInHierarchy;
            Say(path, isBack && !where.StartsWith("-"), $"button {where} at {size} | {words}; after the click size {Size}, ball {BallSize():0.000}, {Told}");
            var safe = Player.Get<float>(PlayerSize.SafeUntil) - Time.time;
            Say(path, safe > 0f, $"button {where} at {size} | safe for another {safe:0.0} s");
        }

        static IEnumerator PressButton(string path, string file)
        {
            foreach (var size in OtherSizes)
            {
                PlaySteps.Teleport(Hall, Vector3.forward);
                yield return Settle;
                yield return GunAimTrials.Look(0f);
                yield return Become(size);
                yield return GunAimTrials.TakePicture($"{file}-button-{size}");
                yield return PressWithMouse(path, "in the open");
                yield return Walk(path, 1f);
                yield return SafeFor;
            }
        }

        static IEnumerator BesideAWall(string path, string file)
        {
            foreach (var size in OtherSizes)
            {
                PlaySteps.Teleport(Hall, Vector3.right);
                yield return Settle;
                yield return GunAimTrials.Look(0f);
                yield return Become(size);
                RaycastHit wall;
                var hits = Physics.Raycast(InFrontOfWall + Vector3.up * Mathf.Min(1.2f, size) + Vector3.left * 4f, Vector3.right, out wall, 12f, PhaserGraphs.Solid, QueryTriggerInteraction.Ignore);
                PlaySteps.Teleport(new Vector3(wall.point.x - BesideWall * Mathf.Max(1f, size), 0f, InFrontOfWall.z), Vector3.right);
                yield return Settle;
                yield return GunAimTrials.TakePicture($"{file}-wall-{size}");
                yield return PressWithMouse(path, $"{(hits ? Mathf.Abs(wall.point.x - Head.position.x) : -1f):0.00} m from {(hits ? wall.collider.name : "nothing")}");
                yield return SafeFor;
            }
        }

        static IEnumerator UnderARoof(string path, string file)
        {
            foreach (var (from, to) in new[] { (0.25f, 0.5f), (0.5f, 1f), (1f, 2f) })
            {
                PlaySteps.Teleport(Hall, Vector3.forward);
                yield return Settle;
                yield return Become(from);
                var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.transform.localScale = new Vector3(SlabWide, SlabThick, SlabWide);
                slab.transform.position = Hall + Vector3.up * (1.8f * from * 1.25f + SlabThick / 2f);
                Physics.SyncTransforms();
                yield return Settle;
                Hit(2f);
                yield return BlockedFor;
                var (blocked, told) = (BallSize(), Told);
                yield return GunAimTrials.TakePicture($"{file}-roof-{from}");
                Say(path, Mathf.Abs(blocked / from - 1f) < SameSize, $"under a roof at {from}, hit to {to} | ball {blocked:0.000}, {told}");
                DoorwayTrials.Keys(Key.W);
                var left = Time.time;
                while (Time.time - left < 6f && Mathf.Abs(Head.position.z - Hall.z) < SlabWide / 2f + to) yield return 0f;
                DoorwayTrials.Keys();
                yield return Until(() => IsAsBig(to));
                yield return Settle;
                Say(path, IsAsBig(to), $"stepped out {Mathf.Abs(Head.position.z - Hall.z):0.0} m | size {Size}, ball {BallSize():0.000}");
                UnityEngine.Object.Destroy(slab);
                yield return Walk(path, to);
                yield return Become(1f);
            }
        }

        static IEnumerator InTheCart(string path, string file)
        {
            foreach (var factor in new[] { 2f, 0.5f })
            {
                var target = GameObject.Find("HillCartRide").transform;
                var body = target.GetComponentInParent<Rigidbody>();
                var seat = body.GetComponentInChildren<BSSeat>();
                PlaySteps.Teleport(body.transform.TransformPoint(new Vector3(-1.4f, 0.1f, 0f)), body.transform.forward);
                yield return Settle;
                BSScene.Instance().Click(target.gameObject, target.position, Vector3.up);
                for (var asked = Time.time; !seat.IsOccupiedByLocalPlayer && Time.time - asked < GetsOnWithin;) yield return 0f;
                if (!seat.IsOccupiedByLocalPlayer)
                {
                    Say(path, false, "cart | never got on");
                    yield break;
                }
                yield return Settle;
                Hit(factor);
                yield return BlockedFor;
                Say(path, Mathf.Abs(Size - 1f) < SameSize && seat.IsOccupiedByLocalPlayer, $"hit to {factor} in the cart | size {Size}, seated {seat.IsOccupiedByLocalPlayer}, {Told}");
                yield return GunAimTrials.TakePicture($"{file}-cart-{factor}");
                yield return Tap(Key.Space);
                yield return Until(() => IsAsBig(factor));
                yield return Settle;
                Say(path, IsAsBig(factor) && !seat.IsOccupiedByLocalPlayer, $"got up from the cart | size {Size}, ball {BallSize():0.000}, {Told}");
                PlaySteps.Teleport(Hall, Vector3.forward);
                yield return Settle;
                yield return Walk(path, factor);
                yield return Become(1f);
            }
        }

        static IEnumerator OnTheTrain(string path, string file)
        {
            foreach (var (before, factor) in new[] { (1f, 1f), (2f, 1f), (0.5f, 1f), (1f, 2f), (4f, 0.5f) })
            {
                var after = before * factor;
                yield return Become(before);
                var seat = TrainSeat;
                PlaySteps.Teleport(new Vector3(28f, 0f, 110f), Vector3.left);
                yield return Settle;
                seat._Sit();
                for (var asked = Time.time; !seat.IsOccupiedByLocalPlayer && Time.time - asked < GetsOnWithin;) yield return 0f;
                yield return Settle;
                Say(path, seat.IsOccupiedByLocalPlayer && Mathf.Abs(Size - 0.25f) < SameSize && !Panel.activeInHierarchy, $"train from {before} | seated {seat.IsOccupiedByLocalPlayer}, size {Size}, {Told}");
                if (factor != 1f) Hit(factor);
                yield return Settle;
                var seated = Size;
                yield return Tap(Key.Space);
                yield return Until(() => IsAsBig(after));
                yield return Settle;
                Say(path, IsAsBig(after) && !seat.IsOccupiedByLocalPlayer, $"off the train{(factor == 1f ? "" : $", hit times {factor} while riding at {seated}")} | asked {after}, size {Size}, ball {BallSize():0.000}, {Told}");
                PlaySteps.Teleport(Hall, Vector3.forward);
                yield return Settle;
                yield return Walk(path, after);
            }
            yield return Become(1f);
        }

        static IEnumerator InThePool(string path, string file)
        {
            var swimming = Variables.Object(GameObject.Find("Swimming"));
            foreach (var size in new[] { 1f, 0.25f, 0.5f, 4f })
            {
                PlaySteps.Teleport(Hall, Vector3.left);
                yield return Settle;
                yield return Become(size);
                PlaySteps.Teleport(PoolMiddle, Vector3.right);
                yield return 4f;
                var (floats, swims) = (Head.position.y, swimming.Get<bool>("swims"));
                yield return GunAimTrials.TakePicture($"{file}-pool-{size}");
                var from = Head.position;
                DoorwayTrials.Keys(Key.W);
                yield return 2f;
                DoorwayTrials.Keys();
                var moved = Vector3.ProjectOnPlane(Head.position - from, Vector3.up);
                var over = (floats - Surface) / size;
                Say(path, Mathf.Abs(Size / size - 1f) < SameSize && swims == size < 4f && (!swims || Mathf.Abs(over - FloatsOver) < FloatsWithin), $"pool at {size} | {over:0.00} of a full size over the water, eyes {floats:0.00} m (surface {Surface}), swims {swims}, wet {swimming.Get<bool>("wet")}, forward {moved.magnitude:0.00} m in 2 s, ball {BallSize():0.000}");
            }
            PlaySteps.Teleport(Hall, Vector3.forward);
            yield return Settle;
            yield return Become(1f);
        }

        // Walks from the arrival hall into room 01 through its opening.
        static IEnumerator ThroughOpenings(string path, string file)
        {
            foreach (var size in new[] { 1f, 0.25f, 4f })
            {
                PlaySteps.Teleport(Hall, Vector3.left);
                yield return Settle;
                yield return Become(size);
                var start = new Vector3(-8f, 0f, 10f);
                PlaySteps.Teleport(start, Vector3.left);
                yield return Settle;
                yield return GunAimTrials.TakePicture($"{file}-opening-{size}");
                DoorwayTrials.Keys(Key.W);
                for (var began = Time.time; Time.time - began < 14f && Head.position.x > -14f;) yield return 0f;
                DoorwayTrials.Keys();
                Say(path, Head.position.x <= -14f, $"opening to room 01 at {size} | from x -8 to {Head.position.x:0.0}, z {Head.position.z:0.0}, eyes {Head.position.y:0.00} m, ball {BallSize():0.000}");
            }
            PlaySteps.Teleport(Hall, Vector3.forward);
            yield return Settle;
            yield return Become(1f);
        }
    }
}
