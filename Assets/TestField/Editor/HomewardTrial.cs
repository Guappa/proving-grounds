using System.Collections;
using System.Collections.Generic;
using System.IO;
using BS;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TestField.Building
{
    // Drives a vehicle off its place in Play mode, gets off and notes when the page sends it home: lines in `Temp`, END last. The keys and the player are free once the file says LEFT.
    public static class HomewardTrial
    {
        const float DriveSeconds = 2.5f, PressSeconds = 0.12f, GetsOffIn = 1.5f, LooksEvery = 1f, HomeWithin = 0.5f, LeftAtLeast = 3f;

        // `staysFor` is how long it must still stand there, `homeBy` when it must be back.
        public static void Start(string file, string vehicle, float staysFor, float homeBy)
        {
            var path = DoorwayTrials.Prepare(file);
            DoorwayTrials.Run(path, new List<IEnumerator> { Leave(path, vehicle, staysFor, homeBy) }.GetEnumerator());
        }

        static IEnumerator Leave(string path, string vehicle, float staysFor, float homeBy)
        {
            void Say(string words) => File.AppendAllText(path, $"{vehicle} | {words}\n");
            var target = GameObject.Find(vehicle + "Ride").transform;
            var body = target.GetComponentInParent<Rigidbody>();
            var seat = body.GetComponentInChildren<BSSeat>();
            var home = body.position;
            float Away() => Vector3.Distance(body.position, home);

            for (var getting = RideTrials.GetOn(target, body, seat, new RideTrials.Place { Name = "home", Spot = home, Heading = body.rotation.eulerAngles.y }); getting.MoveNext();) yield return getting.Current;
            if (!seat.IsOccupiedByLocalPlayer)
            {
                Say("VOID never got on");
                yield break;
            }
            DoorwayTrials.Keys(Key.W, Key.LeftShift);
            yield return DriveSeconds;
            DoorwayTrials.Keys(Key.Space);
            yield return PressSeconds;
            DoorwayTrials.Keys();
            yield return GetsOffIn;
            if (seat.IsOccupiedByLocalPlayer || Away() < LeftAtLeast)
            {
                Say($"VOID {(seat.IsOccupiedByLocalPlayer ? "never got off" : $"only {Away():0.0} m from its place")}");
                yield break;
            }
            var left = Time.realtimeSinceStartup;
            float Since() => Time.realtimeSinceStartup - left;
            Say($"LEFT {Away():0.0} m from its place");
            var isNoted = false;
            while (Away() > HomeWithin && Since() < homeBy)
            {
                if (!isNoted && Since() >= staysFor)
                {
                    isNoted = true;
                    Say($"ok still {Away():0.0} m away after {Since():0} s");
                }
                yield return LooksEvery;
            }
            var isHome = Away() <= HomeWithin;
            Say($"{(isHome && isNoted ? "ok" : "FAIL")} {(isHome ? "home" : $"still {Away():0.0} m away")} after {Since():0} s");
        }
    }
}
