using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using SideQuest.FlexaBody;
using Unity.Profiling;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TestField.Building
{
    // Holds each gun in Play mode and measures where its barrel points against the view and the hand: a line each in `Temp`, END last.
    public static class GunAimTrials
    {
        const float Settle = 1.2f, Measures = 0.6f, TurnsWithin = 0.1f, MouseGain = 8f, FastestMouse = 150f, GivesUpAfter = 6f;
        const int RightHand = 1;
        const float TargetSide = 0.6f, TargetDepth = 0.1f, BesideTheView = 0.05f, ShotGap = 0.6f, SteadySeconds = 3f;
        const int CostTurns = 6, SkippedFrames = 10, CountedFrames = 60;
        static readonly float[] Pitches = { 0f, 30f, -30f }, Distances = { 2f, 20f }, Targets = { 0.7f, 2f, 6f, 20f };
        static readonly (string view, Vector3 spot, float up)[] Walls = { ("light-wall", new Vector3(7f, 0f, -31f), 5f), ("dark-wall", new Vector3(7f, 0f, -31f), -17f), ("floor", new Vector3(7f, 0f, -31f), -40f) };
        static readonly Vector3 Spot = new Vector3(2.1f, 0f, -24f);

        // The headset's grips can be tried on a flat screen too: what counts there is the barrel against the hand, as the app's pointer leaves a hand straight ahead (`BSXRClickDispatcher`).
        public static void Start(string file, bool headsetGrips, bool picture, string only = null, bool shoots = true, float size = 1f)
        {
            var path = DoorwayTrials.Prepare(file);
            DoorwayTrials.Run(path, Trips(path, file, headsetGrips, picture, only, shoots, size));
        }

        // Turns the player's view up or down with the mouse, as a PC player does.
        internal static IEnumerator Look(float up)
        {
            var began = Time.time;
            var eyes = Camera.main.transform;
            float Off() => up + Mathf.DeltaAngle(0f, eyes.eulerAngles.x);
            while (Mathf.Abs(Off()) > TurnsWithin && Time.time - began < GivesUpAfter)
            {
                MoveMouse(Mathf.Clamp(Off() * MouseGain, -FastestMouse, FastestMouse), true);
                yield return 0f;
            }
            MoveMouse(0f, false);
        }

        static void MoveMouse(float up, bool isTurning) =>
            InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(400f, 300f), delta = new Vector2(0f, up) }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Right, isTurning));

        static IEnumerator<IEnumerator> Trips(string path, string file, bool headsetGrips, bool picture, string only, bool shoots, float size)
        {
            if (size != 1f) yield return ResizerTrials.Flat(ResizerTrials.Become(size));
            var guns = new[]
            {
                ("Resizer", Gun(Resizer.GunName), null),
                // The Latchkey last, as it leaves doorways where the others walk.
                ("phaser", Gun("Phaser"), (Vector3?)PhaserGun.Muzzle),
                ("frost gun", Gun("Frost crystal 1"), FrostGun.NoseTip),
                ("Latchkey", Gun(Latchkey.GunName), null),
            };
            foreach (var (name, gun, muzzle) in guns.Where(each => only == null || each.Item1 == only))
                foreach (var isRaised in headsetGrips ? new[] { false } : new[] { false, true })
                    yield return Hold(path, file, name, gun, muzzle ?? gun.InverseTransformPoint(GunAim.Part(gun, "Beam").position), headsetGrips, isRaised, picture && !isRaised, shoots);
            if (size != 1f) yield return ResizerTrials.Flat(ResizerTrials.Become(1f));
        }

        static Transform Gun(string name) => UnityEngine.Object.FindObjectsByType<BSGrabHandle>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Select(grip => grip.GetComponentInParent<Rigidbody>(true)).First(body => body != null && body.name == name).transform;

        static IEnumerator Hold(string path, string file, string name, Transform gun, Vector3 muzzle, bool headsetGrip, bool isRaised, bool picture, bool shoots)
        {
            var hand = BSFlexaPlayer.Instance.RightGrabHand;
            var settings = BSFlexaPlayer.Instance.GetComponentInChildren<SettingsInstance>().PlayerSettingsObject.Settings;
            var usual = settings.DesktopArmMode;
            settings.DesktopArmMode = isRaised ? PlayerDesktopArmMode.Raised : PlayerDesktopArmMode.Relaxed;
            gun.Find(GunGrips.Headset).gameObject.SetActive(headsetGrip);
            gun.Find(GunGrips.FlatScreen).gameObject.SetActive(!headsetGrip);
            var grip = gun.Find(headsetGrip ? GunGrips.Headset : GunGrips.FlatScreen).GetComponent<Collider>();
            if (hand.IsGrabbing) hand.ReleaseGrab();
            PlaySteps.Teleport(Spot, Vector3.back);
            for (var looking = Look(0f); looking.MoveNext();) yield return looking.Current;
            yield return Settle;
            for (var taking = CarryTrials.PickUp(grip); taking.MoveNext();) yield return taking.Current;
            var label = $"{name} | {(headsetGrip ? "headset grip" : "flat-screen grip")} | arm {(isRaised ? "raised" : "relaxed")} | ";
            if (!CarryTrials.Holds(grip)) File.AppendAllText(path, label + "FAIL the hand didn't take it\n");
            else
                foreach (var pitch in Pitches)
                    foreach (var isWalking in new[] { false, true })
                    {
                        for (var looking = Look(pitch); looking.MoveNext();) yield return looking.Current;
                        DoorwayTrials.Keys(isWalking ? new[] { Key.W } : new Key[0]);
                        yield return Settle;
                        var found = new List<(Vector3 view, Vector3 hand, Vector3 muzzle, Vector3 head)>();
                        for (var began = Time.time; Time.time - began < Measures;)
                        {
                            found.Add(Measure(gun, muzzle));
                            yield return 0f;
                        }
                        DoorwayTrials.Keys();
                        if (picture && !isWalking) for (var taking = TakePicture($"{file}-{name.Replace(' ', '-')}-{pitch:0}"); taking.MoveNext();) yield return taking.Current;
                        File.AppendAllText(path, label + $"looking {pitch:0} up, {(isWalking ? "walking" : "standing")} | {Line(found)}\n");
                        PlaySteps.Teleport(Spot, Vector3.back);
                        yield return Settle;
                    }
            if (CarryTrials.Holds(grip) && !headsetGrip && !isRaised) for (var firing = Shots(path, file, label, gun, picture, shoots); firing.MoveNext();) yield return firing.Current;
            if (hand.IsGrabbing) hand.ReleaseGrab();
            settings.DesktopArmMode = usual;
        }

        // Fires at a board the view looks at, and past the edge of one that only the barrel's own line would meet. The frost gun fires nothing, so its aim is read instead.
        static IEnumerator Shots(string path, string file, string label, Transform gun, bool picture, bool shoots)
        {
            var aim = gun.GetComponentsInChildren<Transform>().First(part => part.name == GunAim.Name).gameObject;
            var fires = gun.name != FrostGun.GunName;
            PlaySteps.Teleport(Spot, Vector3.forward);
            yield return Settle;
            DoorwayTrials.Keys(Key.W);
            for (var steady = Steady(path, label, aim); steady.MoveNext();) yield return steady.Current;
            DoorwayTrials.Keys();
            if (picture)
                foreach (var (view, spot, up) in Walls)
                {
                    PlaySteps.Teleport(spot, Vector3.back);
                    for (var looking = Look(up); looking.MoveNext();) yield return looking.Current;
                    yield return Settle;
                    for (var taking = TakePicture($"{file}-{gun.name.Replace(' ', '-')}-{view}"); taking.MoveNext();) yield return taking.Current;
                }
            PlaySteps.Teleport(Spot, Vector3.forward);
            yield return Settle;
            for (var costs = Cost(path, label, aim); costs.MoveNext();) yield return costs.Current;
            if (!shoots) yield break;
            var size = ResizerTrials.Size;
            foreach (var pitch in Pitches)
                foreach (var isPast in new[] { false, true })
                    foreach (var away in Targets.Select(each => Mathf.Min(each * size, Targets[Targets.Length - 1])).Distinct())
                    {
                        for (var looking = Look(pitch); looking.MoveNext();) yield return looking.Current;
                        var eyes = Camera.main.transform;
                        var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        board.transform.localScale = new Vector3(TargetSide * size, TargetSide * size, TargetDepth);
                        var aside = isPast ? eyes.right * (TargetSide * size / 2f + BesideTheView * size) : Vector3.zero;
                        board.transform.SetPositionAndRotation(eyes.position + eyes.forward * (away + TargetDepth / 2f) + aside, eyes.rotation);
                        yield return ShotGap;
                        while (fires && Time.time < Variables.Object(gun.gameObject).Get<float>("readyAt")) yield return TurnsWithin;
                        var seen = Seen(eyes, gun);
                        if (fires) EventBus.Trigger("OnGunTrigger", new CustomEventArgs(BSScene.UnityId(gun.Find(GunGrips.FlatScreen).gameObject).ToString(), new object[] { HandSide.RIGHT }));
                        yield return TurnsWithin;
                        var end = (Vector3)Variables.Object(fires ? gun.gameObject : aim).Get(GunAim.End);
                        var off = seen is RaycastHit hit ? $"{Vector3.Distance(end, hit.point) * 100f:0.0} cm from what the view meets, {hit.collider.name} at {hit.distance:0.0} m" : $"{Vector3.Cross(eyes.forward, end - eyes.position).magnitude * 100f:0.0} cm beside the view, which meets nothing";
                        var barrel = Vector3.Angle(aim.transform.forward, end - Variables.Object(aim).Get<Transform>("muzzle").position);
                        if (picture && !isPast) for (var taking = TakePicture($"{file}-{gun.name.Replace(' ', '-')}-{pitch:0}-{away:0.0}m"); taking.MoveNext();) yield return taking.Current;
                        File.AppendAllText(path, label + $"looking {pitch:0} up, board at {away:0.00} m {(isPast ? "beside the view" : "ahead")} | shot ends {off}; barrel {barrel:0.0} off its spot\n");
                        UnityEngine.Object.Destroy(board);
                    }
        }

        // How far the turned barrel is off its spot while the player walks, and the largest jump it makes from one frame to the next.
        static IEnumerator Steady(string path, string label, GameObject aim)
        {
            var state = Variables.Object(aim);
            var eyes = Camera.main.transform;
            float farthest = 0f, largestJump = 0f, walked = 0f;
            Vector3? before = null;
            var last = eyes.position;
            for (var began = Time.time; Time.time - began < SteadySeconds;)
            {
                yield return 0f;
                farthest = Mathf.Max(farthest, Vector3.Angle(aim.transform.forward, (Vector3)state.Get(GunAim.End) - state.Get<Transform>("muzzle").position));
                var inView = eyes.InverseTransformDirection(aim.transform.forward);
                if (before is Vector3 was) largestJump = Mathf.Max(largestJump, Vector3.Angle(was, inView));
                before = inView;
                walked += Vector3.Distance(eyes.position, last);
                last = eyes.position;
            }
            File.AppendAllText(path, label + $"walking {walked:0.0} m | barrel at most {farthest:0.00} off its spot, at most {largestJump:0.00} from one frame to the next in the view\n");
        }

        // What the aim with its line adds to a frame while the gun is held: its graph and drawing on and off in turns.
        static IEnumerator Cost(string path, string label, GameObject aim)
        {
            var graph = aim.GetComponent<ScriptMachine>();
            var shown = aim.GetComponentsInChildren<MeshRenderer>().Where(look => look.enabled && AimLook.Is(look.sharedMaterial)).ToArray();
            using (var frame = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "PlayerLoop"))
            {
                var costs = new[] { new List<double>(), new List<double>() };
                var draws = new int[2];
                for (var turn = 0; turn < 2 * CostTurns; turn++)
                {
                    var isOff = turn % 2;
                    graph.enabled = isOff == 0;
                    foreach (var look in shown) look.forceRenderingOff = isOff == 1;
                    for (var began = Time.frameCount; Time.frameCount - began < SkippedFrames + CountedFrames;)
                    {
                        var last = Time.frameCount;
                        yield return 0f;
                        if (Time.frameCount != last && Time.frameCount - began > SkippedFrames) costs[isOff].Add(frame.LastValue / 1e6);
                    }
                    draws[isOff] = UnityStats.batches;
                }
                graph.enabled = true;
                foreach (var look in shown) look.forceRenderingOff = false;
                double Middle(List<double> all) => all.OrderBy(each => each).ElementAt(all.Count / 2);
                File.AppendAllText(path, label + $"frame cost | with the aim and its line {Middle(costs[0]):0.00} ms and {draws[0]} batches, without {Middle(costs[1]):0.00} ms and {draws[1]}, {costs[0].Count} frames each\n");
            }
        }

        static RaycastHit? Seen(Transform eyes, Transform gun) => Physics.RaycastAll(eyes.position, eyes.forward, LatchkeyGraphs.Reach, PhaserGraphs.Solid, QueryTriggerInteraction.Ignore)
            .Where(hit => !hit.collider.transform.IsChildOf(gun)).OrderBy(hit => hit.distance).Select(hit => (RaycastHit?)hit).FirstOrDefault();

        static (Vector3 view, Vector3 hand, Vector3 muzzle, Vector3 head) Measure(Transform gun, Vector3 muzzle)
        {
            var eyes = Camera.main.transform;
            var hand = BSFlexaPlayer.Instance.Hands.PhysHands[RightHand].RB.transform;
            return (eyes.InverseTransformDirection(gun.forward), hand.InverseTransformDirection(gun.forward), eyes.InverseTransformPoint(gun.TransformPoint(muzzle)), eyes.position);
        }

        static string Line(List<(Vector3 view, Vector3 hand, Vector3 muzzle, Vector3 head)> found)
        {
            Vector3 Mean(Func<(Vector3 view, Vector3 hand, Vector3 muzzle, Vector3 head), Vector3> part) => found.Aggregate(Vector3.zero, (sum, each) => sum + part(each)) / found.Count;
            string Angles(Vector3 along) => $"{Mathf.Atan2(along.y, new Vector2(along.x, along.z).magnitude) * Mathf.Rad2Deg:0.0} up {Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg:0.0} right";
            var (view, muzzle) = (Mean(each => each.view), Mean(each => each.muzzle));
            var lowest = found.Min(each => Mathf.Asin(each.view.normalized.y)) * Mathf.Rad2Deg;
            string Lands(float distance)
            {
                var spot = muzzle + view * ((distance - muzzle.z) / view.z);
                return $"at {distance:0} m {spot.x * 100f:0} cm right {spot.y * 100f:0} cm up of the middle";
            }
            return $"moved {Vector3.Distance(found[0].head, found[found.Count - 1].head):0.0} m; barrel to view {Angles(view)}, lowest {lowest:0.0}; barrel to hand {Angles(Mean(each => each.hand))}; {string.Join(", ", Distances.Select(Lands))}";
        }

        // The SDK draws a doorway's live picture for the player's camera only, so that camera itself takes the picture.
        internal static IEnumerator TakePicture(string name)
        {
            const int width = 1920, height = 1080, framesToDraw = 3;
            var camera = Camera.main;
            var usual = camera.targetTexture;
            var target = new RenderTexture(width, height, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            for (var drawn = Time.frameCount + framesToDraw; Time.frameCount < drawn;) yield return 0f;
            Picture.Save(target, name);
            camera.targetTexture = usual;
            UnityEngine.Object.Destroy(target);
        }
    }
}
