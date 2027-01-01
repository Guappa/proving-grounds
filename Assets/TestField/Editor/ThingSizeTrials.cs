using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using SideQuest.FlexaBody;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // Shoots loose things and vehicles with the Resizer in Play mode, and changes the player's size while they hold things: one line a check in `Temp`, END last.
    public static class ThingSizeTrials
    {
        internal const float NextShot = 2.4f;
        const float Settle = 1.2f, SameSize = 0.02f, OverFloor = 0.03f, FloatsAbove = 0.06f, ShotFrom = 1.2f, FromAbove = 0.6f, PutRight = 1f, BesideWall = 0.3f, TakesAtMost = 2.5f, LiesStillWithin = 180f, AtHome = 0.1f, GoesHomeWithin = 8f;
        static readonly Vector3 Open = new Vector3(0f, 0f, 14f), StandsAt = new Vector3(-6f, 0f, 14f);
        // A shot halves or doubles, the button goes straight to 1 and the toy train from 1 to 0.25.
        static readonly float[] PlayerSizes = { 0.5f, 0.25f, 0.5f, 1f, 2f, 4f, 2f, 1f, 0.25f, 1f, 4f, 1f };

        static VariableDeclarations State => Variables.Object(GameObject.Find(ThingSize.Root));
        static Transform Gun => GameObject.Find($"{Resizer.Root}/{Resizer.GunName}").transform;

        // `parts`: shots, wall, held, heldNoKeeper (ThingSize off), heldSdk (PlayerSize off too, so only the SDK changes the player), home, drive (vehicles), tower (startButton, resetButton). `things` are names from ThingSize.cs; a held thing may be a scene path to any grabbable collider.
        public static void Start(string file, string part, params string[] things)
        {
            var path = DoorwayTrials.Prepare(file);
            var trials = new Dictionary<string, Func<string, string, IEnumerator>> { ["shots"] = ThroughSizes, ["wall"] = BesideAWall, ["held"] = InTheHand, ["heldNoKeeper"] = InTheHandUnkept, ["heldSdk"] = InTheHandBySdk, ["home"] = GoesHome, ["driveDouble"] = (file, thing) => Drives(file, thing, 2f), ["drive"] = Drives, ["tower"] = Rebuilds };
            DoorwayTrials.Run(path, things.Select(thing => ResizerTrials.Flat(trials[part](path, thing))).GetEnumerator());
        }

        static void Say(string path, bool isRight, string words) => File.AppendAllText(path, $"{(isRight ? "ok" : "FAIL")} {words}\n");

        internal static Rigidbody Body(string thing) => State.Get<List<Rigidbody>>(ThingSize.Bodies).First(body => body.name == thing);

        internal static float Size(Component thing) => thing.transform.lossyScale.x;

        internal static bool Is(float size, float wanted) => Mathf.Abs(size / wanted - 1f) < SameSize;

        static Bounds Solid(Rigidbody body)
        {
            var solids = body.GetComponentsInChildren<Collider>().Where(solid => !solid.isTrigger && solid.enabled).ToArray();
            var box = solids[0].bounds;
            foreach (var solid in solids) box.Encapsulate(solid.bounds);
            return box;
        }

        // The place is set on the body as well: with the transform alone it can stay where it was.
        internal static void Stand(Rigidbody body, Vector3 spot, Quaternion turn)
        {
            body.GetComponent<BSSyncedObject>()._TakeOwnership();
            body.transform.SetPositionAndRotation(spot, turn);
            (body.position, body.rotation) = (spot, turn);
            if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }

        static void Put(Rigidbody body, Vector3 spot)
        {
            Stand(body, spot, Quaternion.identity);
            // Some have their middle, not their foot, where they are placed.
            spot += Vector3.up * Mathf.Max(0f, spot.y - Solid(body).min.y);
            Stand(body, spot, Quaternion.identity);
        }

        public static void Strike(string thing, bool grows) => Shoot(Body(thing), grows);

        internal static void Shoot(Rigidbody body, bool grows, Vector3? at = null)
        {
            Variables.Object(Gun.gameObject).Set("mode", grows ? ResizerGraphs.Grow : ResizerGraphs.Shrink);
            var box = Solid(body);
            WatcherTrials.Shoot(Gun, box.center + Vector3.left * (box.extents.x + ShotFrom) + Vector3.up * (box.extents.y + FromAbove), at ?? box.center);
        }

        static IEnumerator ThroughSizes(string path, string thing)
        {
            PlaySteps.Teleport(StandsAt, Vector3.right);
            var body = Body(thing);
            yield return Settle;
            Put(body, Open);
            yield return Settle;
            var mass = body.mass;
            var isVehicle = body.GetComponentInChildren<BSSeat>() != null;
            var sizes = isVehicle ? new[] { 2f, 2f, 1f, 0.5f, 0.5f, 1f } : new[] { 2f, 4f, 4f, 2f, 1f, 0.5f, 0.25f, 0.25f, 0.5f, 1f };
            var last = 1f;
            foreach (var size in sizes)
            {
                Shoot(body, size > last || size == last && size > 1f);
                yield return NextShot;
                yield return Settle;
                var foot = Solid(body).min.y;
                var weighs = isVehicle ? mass : Mathf.Max(mass * size * size * size, ThingSize.LeastKilograms);
                Say(path, Is(Size(body), size) && Is(body.mass, weighs) && foot > -OverFloor && foot < FloatsAbove,
                    $"{thing} {last} to {size} | size {Size(body):0.00}, {body.mass:0.00} kg of {weighs:0.00}, foot {foot:0.000} m over the floor, {Vector3.Distance(body.position, Open):0.00} m from where it lay");
                last = size;
            }
            // Out of the way of the next thing.
            Put(body, Home(thing));
        }

        internal static Vector3 Home(string thing) => State.Get<List<Vector3>>("homes")[State.Get<List<Rigidbody>>(ThingSize.Bodies).IndexOf(Body(thing))];

        internal static IEnumerator Become(string path, Rigidbody body, float size)
        {
            for (var shot = 0; shot < 3 && !Is(Size(body), size); shot++)
            {
                var before = Size(body);
                Shoot(body, size > before);
                yield return NextShot;
                if (Is(Size(body), before)) Say(path, false, $"{body.name} at {before:0.00} stayed that size, shot at {body.position:F2} to become {size:0.##} | {InTheWay(body, before)}");
            }
        }

        // What the graph last found, and what stands where the grown thing would.
        static string InTheWay(Rigidbody body, float size)
        {
            var index = State.Get<List<Rigidbody>>(ThingSize.Bodies).IndexOf(body);
            var half = State.Get<List<Vector3>>("halves")[index] * size * 2f;
            var around = Physics.OverlapBox(State.Get<Vector3>("middle"), half, body.rotation, ~0, QueryTriggerInteraction.Ignore).Where(solid => solid.attachedRigidbody != body);
            return $"blocked {State.Get<bool>("blocked")}, struck {State.Get<int>("struck")}, kinematic {body.isKinematic}, around: {string.Join(", ", around.Select(solid => $"{solid.transform.root.name}/{solid.name} on layer {solid.gameObject.layer} at {solid.bounds.center:F2}"))}";
        }

        // Where a vehicle is driven: on the flat, up the yard's ramp and at a wall; the boat from its mooring to both ends of the pool.
        static readonly (string what, Vector3 spot, float heading, float seconds)[] CartRuns = { ("flat", new Vector3(45f, 0f, 89f), 90f, 2.5f), ("ramp", new Vector3(68f, 0f, 134.5f), 270f, 7f), ("wall", new Vector3(0f, 0f, 14f), 90f, 6f) };
        static readonly (string what, Vector3 spot, float heading, float seconds)[] BoatRuns = { ("deep end", new Vector3(-14f, -0.15f, 89f), 270f, 9f), ("shore", new Vector3(-26f, -0.15f, 89f), 90f, 9f) };

        static IEnumerator Drives(string path, string vehicle) => Drives(path, vehicle, 1f, 0.5f, 2f);

        static IEnumerator Drives(string path, string vehicle, params float[] sizes)
        {
            var body = Body(vehicle);
            var seat = body.GetComponentInChildren<BSSeat>();
            var target = GameObject.Find(vehicle + "Ride").transform;
            var isBoat = vehicle == "Boat";
            var grips = CraftSpots.Of(isBoat ? "TestBoat" : "HillCart").grips.OrderBy(grip => grip.at.x).ToArray();
            foreach (var size in sizes)
            {
                foreach (var (what, spot, heading, seconds) in isBoat ? BoatRuns : CartRuns)
                {
                    PlaySteps.Teleport(spot + Vector3.back * 3f, Vector3.forward);
                    yield return Settle;
                    Stand(body, spot, Quaternion.Euler(0f, heading, 0f));
                    yield return Settle;
                    yield return Become(path, body, size);
                    yield return RideTrials.GetOn(target, body, seat, new RideTrials.Place { Name = what, Spot = spot, Heading = heading });
                    yield return Settle;
                    var label = $"{vehicle} at {Size(body):0.00}, {what} | ";
                    if (!seat.IsOccupiedByLocalPlayer)
                    {
                        Say(path, false, label + "never got on");
                        continue;
                    }
                    if (what == (isBoat ? BoatRuns : CartRuns)[0].what)
                    {
                        Say(path, true, label + Sits(seat, seat.transform.parent, grips));
                        yield return Views(vehicle, body, size);
                        Shoot(body, size < 1.5f);
                        yield return NextShot;
                        Say(path, Is(Size(body), size) && seat.IsOccupiedByLocalPlayer, label + $"shot with its rider in: size {Size(body):0.00}, seated {seat.IsOccupiedByLocalPlayer}");
                    }
                    float fastest = 0f, highest = body.position.y, lean = 0f;
                    DoorwayTrials.Keys(UnityEngine.InputSystem.Key.W);
                    for (var began = Time.time; Time.time - began < seconds;)
                    {
                        fastest = Mathf.Max(fastest, body.linearVelocity.magnitude);
                        highest = Mathf.Max(highest, body.position.y);
                        lean = Mathf.Max(lean, Vector3.Angle(body.transform.up, Vector3.up));
                        yield return 0f;
                    }
                    var (reached, front) = (body.position, Solid(body));
                    var ahead = Physics.Raycast(body.position + Vector3.up * 0.9f, body.transform.forward, out var wall, 40f, PhaserGraphs.Solid, QueryTriggerInteraction.Ignore);
                    var stillOn = seat.IsOccupiedByLocalPlayer;
                    DoorwayTrials.Keys(UnityEngine.InputSystem.Key.W, UnityEngine.InputSystem.Key.A);
                    var before = body.transform.eulerAngles.y;
                    yield return 1f;
                    var turned = Mathf.DeltaAngle(before, body.transform.eulerAngles.y);
                    DoorwayTrials.Keys();
                    Say(path, stillOn, label + $"seated {stillOn}, fastest {fastest:0.0} m/s, moved {Vector3.Distance(reached, spot):0.0} m to {reached:F1}, highest {highest:0.00}, leans {lean:0}, front x {front.min.x:0.00}..{front.max.x:0.00}, "
                        + $"{(ahead ? $"{wall.collider.name} {wall.distance:0.00} m ahead of its middle" : "nothing ahead")}, turns {turned:0} deg in 1 s to the left");
                    yield return Settle;
                    DoorwayTrials.Keys(UnityEngine.InputSystem.Key.Space);
                    yield return 0.12f;
                    DoorwayTrials.Keys();
                    yield return 2.5f;
                    var head = Camera.main.transform.position;
                    var under = Physics.Raycast(head, Vector3.down, out var ground, 20f, 1 | 1 << 14, QueryTriggerInteraction.Ignore);
                    Say(path, !seat.IsOccupiedByLocalPlayer && under && (isBoat || Mathf.Abs(ground.distance - 1.58f) < 0.25f),
                        label + $"got off: seated {seat.IsOccupiedByLocalPlayer}, eyes {(under ? ground.distance : -1f):0.00} m over {(under ? ground.collider.name : "nothing")}, {Vector3.ProjectOnPlane(head - body.position, Vector3.up).magnitude:0.00} m from its middle");
                }
            }
            PlaySteps.Teleport(StandsAt, Vector3.right);
            yield return Become(path, body, 1f);
            Put(body, Home(vehicle));
        }

        // Where the rider's head and hands are against the seat and the grips. A wrist lies some 9 cm from the grip its palm is on.
        static string Sits(BSSeat seat, Transform look, CraftSpots.Spot[] grips)
        {
            var bones = Camera.main.transform.root.GetComponentsInChildren<Animator>().FirstOrDefault(each => each.isHuman);
            string Hand(HumanBodyBones bone, int side)
            {
                var wrist = bones == null ? null : bones.GetBoneTransform(bone);
                var at = wrist != null ? wrist.position : BSFlexaPlayer.Instance.Hands.GrabHands.Where(hand => hand != null).OrderBy(hand => look.InverseTransformPoint(hand.PhysicsHand.RB.position).x).ElementAt(side).PhysicsHand.RB.position;
                return $"{Vector3.Distance(at, look.TransformPoint(grips[side].at)):0.000}";
            }
            var hips = bones == null ? null : bones.GetBoneTransform(HumanBodyBones.Hips);
            var (eyes, feet) = (seat.transform.position, hips != null ? hips.position - seat.transform.position : Vector3.zero);
            return $"eyes {Camera.main.transform.position.y - eyes.y:0.00} m over the seat and {Camera.main.transform.position.y:0.00} over the ground, hips {feet.y:0.000} m over it ({(bones == null ? "no skeleton, hands by their bodies" : bones.name)}), wrists {Hand(HumanBodyBones.LeftHand, 0)} and {Hand(HumanBodyBones.RightHand, 1)} m from the grips";
        }

        // The rider's own view, and the vehicle from the side with them in it.
        static IEnumerator Views(string vehicle, Rigidbody body, float size)
        {
            yield return GunAimTrials.TakePicture($"ts-{vehicle}-{size}-rider");
            var camera = new GameObject("Trial camera") { hideFlags = HideFlags.DontSave }.AddComponent<Camera>();
            camera.fieldOfView = 50f;
            camera.transform.position = body.position + body.transform.TransformDirection(new Vector3(-2.6f, 1.1f, 2.2f)) * Mathf.Max(1f, size * 0.8f) + Vector3.up * 0.4f;
            camera.transform.LookAt(body.position + Vector3.up * 0.9f * size);
            var target = new RenderTexture(1600, 1000, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            for (var drawn = Time.frameCount + 3; Time.frameCount < drawn;) yield return 0f;
            Picture.Save(target, $"ts-{vehicle}-{size}-beside");
            UnityEngine.Object.Destroy(camera.gameObject);
            UnityEngine.Object.Destroy(target);
        }

        static IEnumerator BesideAWall(string path, string thing)
        {
            PlaySteps.Teleport(StandsAt, Vector3.right);
            var body = Body(thing);
            yield return Settle;
            Physics.Raycast(Open + Vector3.up, Vector3.right, out var wall, 20f, PhaserGraphs.Solid, QueryTriggerInteraction.Ignore);
            Put(body, new Vector3(wall.point.x - Solid(body).extents.x - BesideWall, 0f, Open.z));
            yield return Settle;
            foreach (var _ in new[] { 1, 2, 3 })
            {
                Shoot(body, true);
                yield return NextShot;
            }
            yield return Settle;
            var box = Solid(body);
            Say(path, box.max.x < wall.point.x + OverFloor, $"{thing} grown {BesideWall} m from {wall.collider.name} | size {Size(body):0.00}, {wall.point.x - box.max.x:0.000} m short of it");
        }

        static IEnumerator InTheHand(string path, string item) => Held(path, item, ResizerTrials.Become);

        static IEnumerator InTheHandUnkept(string path, string item) => Without(new[] { ThingSize.Root }, Held(path, item + " (ThingSize off)", ResizerTrials.Become));

        static IEnumerator InTheHandBySdk(string path, string item) => Without(new[] { ThingSize.Root, PlayerSize.Root }, Held(path, item + " (the SDK alone)", BySdk));

        internal static IEnumerator BySdk(float size)
        {
            BSScene.Instance().settings.PlayerScale = size;
            for (var began = Time.time; !Is(PlayerScale.Value, size) && Time.time - began < TakesAtMost;) yield return 0f;
            yield return Settle;
        }

        internal static IEnumerator Without(string[] roots, IEnumerator trial)
        {
            var graphs = roots.Select(root => GameObject.Find(root).GetComponent<ScriptMachine>()).ToArray();
            foreach (var graph in graphs) graph.enabled = false;
            yield return trial;
            foreach (var graph in graphs) graph.enabled = true;
        }

        // Who opened the hand, from the calls that led to it.
        static string Callers() => string.Join(" < ", new System.Diagnostics.StackTrace().GetFrames().Select(frame => frame.GetMethod()).Where(method => method.DeclaringType != null && method.DeclaringType != typeof(ThingSizeTrials)).Select(method => $"{method.DeclaringType.Name}.{method.Name}").Take(9));

        static IEnumerator Held(string path, string label, Func<float, IEnumerator> become)
        {
            var item = label.Split(new[] { " (" }, StringSplitOptions.None)[0];
            var grip = GameObject.Find(item).GetComponentsInChildren<Collider>().FirstOrDefault(solid => solid.enabled && solid.attachedRigidbody != null);
            if (grip == null)
            {
                Say(path, false, $"{item} | not tried: nothing on it can be picked up as the world starts");
                yield break;
            }
            var body = grip.attachedRigidbody;
            var hand = BSFlexaPlayer.Instance.RightGrabHand;
            PlaySteps.Teleport(Open, Vector3.forward);
            yield return Settle;
            if (hand.IsGrabbing) hand.ReleaseGrab();
            var (letGo, asked) = ("", 0f);
            Action<GameObject> tells = _ => letGo += $", let go {Time.time - asked:0.00} s after asking with the player at {PlayerScale.Value:0.00} by {Callers()}";
            hand.Released += tells;
            foreach (var grabbedFirst in new[] { true, false })
                foreach (var size in PlayerSizes)
                {
                    if (!grabbedFirst) yield return become(size);
                    if (!hand.IsGrabbing) yield return CarryTrials.PickUp(grip);
                    // The app's own reach and pull take up to 2.1 s.
                    for (var began = Time.time; !CarryTrials.Holds(grip) && Time.time - began < TakesAtMost;) yield return 0f;
                    var isTaken = CarryTrials.Holds(grip);
                    (letGo, asked) = ("", Time.time);
                    if (grabbedFirst) yield return become(size);
                    yield return PutRight;
                    var looks = body.GetComponentsInChildren<MeshRenderer>().Where(look => look.enabled && look.name != ContactShadows.Name && !look.name.Contains("Line") && look.name != "Mark").Select(look => look.transform.lossyScale.x).DefaultIfEmpty(1f);
                    var (held, least, most) = (hand.IsGrabbing, looks.Min(), looks.Max());
                    Say(path, held && Is(Size(body), 1f) && Is(least, 1f) && Is(most, 1f), $"{label}, {(grabbedFirst ? "held while the player goes" : "picked up")} to {size} | player {PlayerScale.Value:0.##}, taken {isTaken}, held {held}, thing {Size(body):0.000}, its parts {least:0.000} to {most:0.000}{letGo}");
                    if (grabbedFirst && size != 1f) continue;
                    hand.ReleaseGrab();
                    yield return PutRight;
                    Say(path, Is(Size(body), 1f), $"{label} let go at {size} | {Size(body):0.000}");
                }
            hand.Released -= tells;
        }

        // Some of the wrecking ball's crates grown and shrunk, then the button that builds their stand anew.
        static IEnumerator Rebuilds(string path, string button)
        {
            var game = Variables.Object(GameObject.Find("WreckingBall/Game"));
            var crates = game.Get<List<GameObject>>("crates").Select(crate => crate.GetComponent<Rigidbody>()).ToArray();
            var pressed = game.Get<GameObject>(button);
            PlaySteps.Teleport(pressed.transform.position + Vector3.ProjectOnPlane(-pressed.transform.forward, Vector3.up).normalized * 1.5f, pressed.transform.forward);
            yield return Settle;
            foreach (var (index, size) in new[] { (9, 2f), (0, 4f), (4, 0.5f), (7, 0.25f) }) yield return Become(path, crates[index], size);
            var before = string.Join(" ", crates.Select(crate => $"{Size(crate):0.##}"));
            BSScene.Instance().Click(pressed, pressed.transform.position, Vector3.up);
            yield return 4f;
            // START builds another tower each round; their places lie one after another.
            var first = Mathf.RoundToInt(game.Get<float>("round")) * crates.Length;
            var homes = game.Get<List<Vector3>>("homes").Skip(first).ToArray();
            var off = crates.Select((crate, index) => Vector3.Distance(crate.position, homes[index])).ToArray();
            Say(path, crates.All(crate => Is(Size(crate), 1f) && Is(crate.mass, 2f)) && off.Max() < 0.03f,
                $"{button} with sizes {before} | then {string.Join(" ", crates.Select(crate => $"{Size(crate):0.##}"))}, farthest {off.Max():0.000} m from its place, most lean {crates.Max(crate => Vector3.Angle(crate.transform.up, Vector3.up)):0.0} deg, running {game.Get<bool>("running")}, standing {game.Get<float>("standing")}");
        }

        // As if the time it may lie had gone by.
        static IEnumerator GoesHome(string path, string thing)
        {
            var body = Body(thing);
            var index = State.Get<List<Rigidbody>>(ThingSize.Bodies).IndexOf(body);
            var home = Home(thing);
            PlaySteps.Teleport(StandsAt, Vector3.right);
            yield return Settle;
            Put(body, Open);
            yield return Settle;
            Shoot(body, true);
            yield return NextShot;
            yield return Settle;
            var before = Size(body);
            // Only what lies still goes home, and a ball spins on the spot for a minute or two.
            for (var began = Time.time; !body.IsSleeping() && Time.time - began < LiesStillWithin;) yield return Settle;
            Say(path, body.IsSleeping(), $"{thing} lies still, {Vector3.Distance(body.position, Open):0.00} m from where it was put, {body.linearVelocity.magnitude:0.000} m/s and {body.angularVelocity.magnitude:0.000} rad/s");
            State.Get<List<float>>("since")[index] = Time.time - ExperimentParts.LeftBehindSeconds;
            for (var began = Time.time; Vector3.Distance(body.position, home) > AtHome && Time.time - began < GoesHomeWithin;) yield return Settle;
            Say(path, Is(before, 2f) && Is(Size(body), 1f) && Vector3.Distance(body.position, home) < AtHome, $"{thing} goes home | size {before:0.00} to {Size(body):0.00}, {Vector3.Distance(body.position, home):0.000} m from its place");
        }

        // Where this copy has each of them, how big, and whether it is the owner's.
        public static string Whereabouts(string[] things) => $"{Time.time:0.0} " + string.Join("; ", things.Select(name =>
        {
            var body = Body(name);
            var seat = body.GetComponentInChildren<BSSeat>();
            var rider = seat == null ? "" : seat.IsOccupiedByLocalPlayer ? ", sat in here" : seat.IsOccupiedByOther ? ", sat in by the other" : ", empty";
            return $"{name} {body.transform.position:F2} turned {body.transform.eulerAngles.y:0} size {Size(body):0.00} {(body.GetComponent<BSSyncedObject>()._DoIOwn() ? "own" : "not own")}{rider}";
        })) + $"; holding {BSFlexaPlayer.Instance.RightGrabHand.IsGrabbing}, player's size {PlayerScale.Value:0.##}, head {Camera.main.transform.position:F1}";

        // Everything this copy doesn't draw at its own size, to compare two players' copies.
        public static string Standing()
        {
            var odd = State.Get<List<Rigidbody>>(ThingSize.Bodies).Where(body => !Is(Size(body), 1f)).Select(body => $"{body.name} {Size(body):0.00} {body.mass:0.00} kg at {body.position:0.00}");
            return $"{Time.time:0.0} things not their own size: {string.Join("; ", odd.DefaultIfEmpty("none"))}";
        }
    }
}
