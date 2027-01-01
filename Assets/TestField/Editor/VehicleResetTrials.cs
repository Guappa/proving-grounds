using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // Leaves the vehicles about in Play mode, presses the Cart Trial's RESET and notes how each one stands: a line a vehicle in `Temp`, END last.
    public static class VehicleResetTrials
    {
        const float Settle = 1.2f, LooksAfter = 3f, HomeWithin = 0.1f, Straight = 3f, Still = 0.05f, StaysWithin = 0.3f;
        static readonly Vector3 AtButton = new Vector3(37.8f, 0f, 93.2f);

        struct Left
        {
            public string Vehicle;
            public Vector3 Spot;
            public float Heading, Size;
            public bool Stays;
        }

        static Left At(string vehicle, Vector3 spot, float heading, float size = 1f, bool stays = false) => new Left { Vehicle = vehicle, Spot = spot, Heading = heading, Size = size, Stays = stays };

        static Transform HomeOf(string vehicle) => Variables.Object(GameObject.Find(vehicle)).Get<Transform>("home");

        public static void Start(string file)
        {
            var path = DoorwayTrials.Prepare(file);
            Vector3 One = HomeOf("HillCart").position, Two = HomeOf("HillCart2").position, Three = HomeOf("HillCart3").position, Four = HomeOf("HillCart4").position;
            var runs = new[]
            {
                Reset(path, "left about at three sizes", null, At("HillCart", new Vector3(45f, 0f, 100f), 200f, 0.5f), At("HillCart2", new Vector3(52f, 0f, 96f), 30f, 2f), At("HillCart3", new Vector3(0f, 0f, 14f), 300f),
                    At("HillCart4", Four, 180f), At("Boat", new Vector3(-26f, -0.15f, 89f), 60f, 2f)),
                Reset(path, "small boat, two carts on each other's places", null, At("HillCart", Two, 90f), At("HillCart2", One, 90f), At("Boat", new Vector3(-26f, -0.15f, 89f), 200f, 0.5f)),
                Reset(path, "one on the place of another that is away", null, At("HillCart3", Four, 0f), At("HillCart4", new Vector3(52f, 0f, 96f), 45f)),
                Reset(path, "sat in, on another's place", "HillCart2", At("HillCart2", One, 90f, 1f, true), At("HillCart", new Vector3(52f, 0f, 96f), 10f, 1f, true), At("HillCart3", new Vector3(45f, 0f, 100f), 10f)),
                Reset(path, "nobody in them any more", null, At("HillCart3", new Vector3(45f, 0f, 100f), 10f)),
            };
            DoorwayTrials.Run(path, runs.Select(ResizerTrials.Flat).ToList().GetEnumerator());
        }

        static IEnumerator Reset(string path, string what, string rides, params Left[] all)
        {
            void Say(bool isRight, string words) => File.AppendAllText(path, $"{(isRight ? "ok" : "FAIL")} {what} | {words}\n");
            DoorwayTrials.Keys();
            foreach (var left in all)
            {
                var body = ThingSizeTrials.Body(left.Vehicle);
                PlaySteps.Teleport(new Vector3(48f, 0f, 104f), Vector3.back);
                Place(body, left);
                yield return Settle;
                yield return ThingSizeTrials.Become(path, body, left.Size);
            }
            // They push each other apart where one stood on another's place, so every one is put down again.
            foreach (var left in all) Place(ThingSizeTrials.Body(left.Vehicle), left);
            yield return Settle;
            var seat = rides == null ? null : ThingSizeTrials.Body(rides).GetComponentInChildren<BSSeat>();
            if (rides != null)
            {
                WatcherTrials.Ride(rides);
                yield return Settle;
                yield return Settle;
                Say(seat.IsOccupiedByLocalPlayer, $"sits in {rides}");
            }
            else
            {
                PlaySteps.Teleport(AtButton, Vector3.forward);
                yield return Settle;
            }
            var before = all.ToDictionary(left => left.Vehicle, left => ThingSizeTrials.Body(left.Vehicle).position);
            var stood = Camera.main.transform.position;
            var button = CartTrial.Game().Get<GameObject>("resetButton");
            BSScene.Instance().Click(button, button.transform.position, Vector3.up);
            yield return LooksAfter;
            foreach (var left in all)
            {
                var body = ThingSizeTrials.Body(left.Vehicle);
                var home = HomeOf(left.Vehicle);
                var size = ThingSizeTrials.Size(body);
                float away = Vector3.Distance(body.position, home.position), turned = Quaternion.Angle(body.rotation, home.rotation), moved = Vector3.Distance(body.position, before[left.Vehicle]);
                var isRight = left.Stays ? moved < StaysWithin : away < HomeWithin && turned < Straight && body.linearVelocity.magnitude < Still && ThingSizeTrials.Is(size, 1f);
                Say(isRight, $"{left.Vehicle} {(left.Stays ? "stays" : "goes home")}: {away:0.00} m from its place, turned {turned:0.0} deg, {body.linearVelocity.magnitude:0.00} m/s, size {size:0.00}, moved {moved:0.0} m");
            }
            Say(true, $"the player's head moved {Vector3.Distance(Camera.main.transform.position, stood):0.00} m");
            if (seat == null) yield break;
            DoorwayTrials.Keys(UnityEngine.InputSystem.Key.Space);
            yield return 0.12f;
            DoorwayTrials.Keys();
            yield return Settle;
        }

        static void Place(Rigidbody body, Left left) => ThingSizeTrials.Stand(body, left.Spot, Quaternion.Euler(0f, left.Heading, 0f));

        // Stands on the way to a cart's place while it comes home, and notes whether the player is thrown.
        public static void StartBeside(string file)
        {
            var path = DoorwayTrials.Prepare(file);
            var home = HomeOf("HillCart");
            var spots = new[] { ("beside its place", new Vector3(0f, 0f, 1.2f)), ("on its edge", new Vector3(0f, 0f, 0.5f)), ("in the middle of it", Vector3.zero) };
            DoorwayTrials.Run(path, spots.Select(spot => ResizerTrials.Flat(Beside(path, home, spot.Item1, home.position + spot.Item2))).ToList().GetEnumerator());
        }

        static IEnumerator Beside(string path, Transform home, string what, Vector3 stands)
        {
            var body = ThingSizeTrials.Body("HillCart");
            Place(body, At("HillCart", new Vector3(52f, 0f, 96f), 90f));
            PlaySteps.Teleport(stands, Vector3.forward);
            yield return Settle;
            var from = Camera.main.transform.position;
            var (farthest, highest, fastest) = (0f, 0f, 0f);
            var last = from;
            Variables.Object(body.gameObject).Set("homeTries", 4f);
            for (var began = Time.time; Time.time - began < LooksAfter;)
            {
                yield return 0f;
                var head = Camera.main.transform.position;
                farthest = Mathf.Max(farthest, Vector3.ProjectOnPlane(head - from, Vector3.up).magnitude);
                highest = Mathf.Max(highest, head.y - from.y);
                if (Time.deltaTime > 0f) fastest = Mathf.Max(fastest, Vector3.Distance(head, last) / Time.deltaTime);
                last = head;
            }
            var away = Vector3.Distance(body.position, home.position);
            File.AppendAllText(path, $"{(farthest < 1.5f && highest < 0.5f && away < HomeWithin ? "ok" : "FAIL")} stands {what} | moved {farthest:0.00} m, up {highest:0.00} m, at most {fastest:0.0} m/s; the cart is {away:0.00} m from its place\n");
        }
    }
}
