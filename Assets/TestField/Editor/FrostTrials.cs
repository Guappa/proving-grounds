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
    // Rides the frost gun as a player does and takes pictures of the ice it leaves, `Temp/<file>-<place>-<view>.png`. One line a ride in
    // `Temp/<file>.txt`, END last. In Play mode.
    public static class FrostTrials
    {
        const float Settle = 1.5f, PullsFor = 2.2f, LandsWithin = 4f, MeltsWithin = 40f, LeastRide = 5f;

        // Lifts the gun's nose at first, so the ride leaves the ground as it does for a player who looks up a little.
        static readonly (string name, Vector3 from, Vector3 facing, float size)[] Rides =
        {
            ("yard", new Vector3(14f, 0.1f, 90f), new Vector3(1f, 0.12f, 0.1f), 1f),
            ("wall", new Vector3(0f, 0.1f, 58f), new Vector3(0f, 0.04f, 1f), 1f),
            ("doorway", new Vector3(-4f, 0.1f, 57f), new Vector3(1f, 0.04f, 0f), 1f),
            ("pool", new Vector3(3f, 0.1f, 89f), new Vector3(-1f, 0.04f, 0f), 1f),
            ("land", new Vector3(80f, 0.1f, 5f), new Vector3(0.2f, 0.12f, 1f), 1f),
            ("small", new Vector3(14f, 0.1f, 95f), new Vector3(1f, 0.12f, 0f), 0.25f),
            ("big", new Vector3(14f, 0.1f, 95f), new Vector3(1f, 0.12f, 0f), 4f),
        };

        // Ice of a chosen age without a ride, for pictures and measurements: `metres` of it from `from`, a place each `apart`, its newest place `age` seconds old
        // and each before it `slower` more. `LiftOff` puts everything back; nothing of it is saved.
        public static void Lay(Vector3 from, Vector3 along, float metres, float apart, float age, float slower)
        {
            LayPlaces(from, along, metres, apart, age, slower);
            Show(true);
        }

        public static void LiftOff()
        {
            Write(new Color[Places.width * 2]);
            Show(false);
        }

        internal static void LayPlaces(Vector3 from, Vector3 along, float metres, float apart, float age, float slower)
        {
            var ring = Places;
            var places = Mathf.Min(Mathf.RoundToInt(metres / apart) + 1, ring.width);
            var pixels = new Color[ring.width * 2];
            // The clock URP hands the shaders.
            var now = Application.isPlaying ? Time.time : Time.realtimeSinceStartup;
            for (var place = 0; place < places; place++)
            {
                var spot = from + along * (place * apart);
                pixels[place] = new Color(spot.x, spot.y, spot.z, now - age - (places - 1 - place) * slower);
                pixels[place + ring.width] = new Color(0f, place * apart, place == 0 ? 1f : place == places - 1 ? 2f : 0f, 0f);
            }
            Write(pixels);
        }

        static void Write(Color[] pixels)
        {
            Places.SetPixels(pixels);
            Places.Apply(false, false);
        }

        static void Show(bool isShown)
        {
            Frost("Ribbon").SetActive(isShown);
            Frost("FrostWater").SetActive(isShown);
        }

        static Texture2D Places => (Texture2D)Frost("Ribbon").GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_Ring");

        static GameObject Frost(string part) => GameObject.Find("AltPlayFrost").GetComponentsInChildren<Transform>(true).Single(item => item.name == part).gameObject;

        // Takes a picture each `every` seconds from when the ice nearest `at` is `first` seconds old until `last`: `<file>-<number>.png` in this copy's own Temp, and in the
        // shared one a line each with that ice's age and what is shown, END once the water rests. `isSmooth` holds the clock back, for a clip.
        public static void Film(string file, Vector3 eye, Vector3 at, float first, float last, float every, bool isSmooth, float fieldOfView = 62f)
        {
            var path = WatcherTrials.TempFolder + file + ".txt";
            File.WriteAllText(path, "");
            var (ribbon, water) = (Frost("Ribbon"), Frost("FrostWater"));
            var (taken, lastFrame) = (0, -1);
            UnityEditor.EditorApplication.update += Step;

            void Step()
            {
                UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
                if (UnityEditor.EditorApplication.isPlaying)
                {
                    if (Time.frameCount == lastFrame) return;
                    lastFrame = Time.frameCount;
                    var laid = Places.GetPixels(0, 0, Places.width, 1).Where(place => place.a > 0f).OrderBy(place => (new Vector3(place.r, place.g, place.b) - at).sqrMagnitude).Select(place => place.a).FirstOrDefault();
                    var age = Time.time - laid;
                    if (laid == 0f || age < first + taken * every) return;
                    if (isSmooth) Time.captureDeltaTime = age < last ? every : 0f;
                    if (age < last)
                    {
                        Picture.Take($"{file}-{taken:000}", eye, at, fieldOfView);
                        File.AppendAllText(path, $"{taken:000} age {age:0.00} ice {ribbon.activeInHierarchy} water {water.activeInHierarchy}\n");
                        taken++;
                        return;
                    }
                    if (water.activeInHierarchy) return;
                    File.AppendAllText(path, $"water off at age {age:0.0}, ice {ribbon.activeInHierarchy}\n");
                }
                UnityEditor.EditorApplication.update -= Step;
                Time.captureDeltaTime = 0f;
                File.AppendAllText(path, "END");
            }
        }

        // `places`: names out of Rides, by comma.
        public static void Start(string file, string places)
        {
            var path = DoorwayTrials.Prepare(file);
            // Only the app tells a graph who holds a thing; without its answers the gun counts as let go.
            ContentHolder.LocalHands = thing => BSFlexaPlayer.Instance.RightGrabHand is { IsGrabbing: true } hand && hand.GrabbedCollider.attachedRigidbody.gameObject == thing ? HeldHands.Right : HeldHands.None;
            ContentHolder.LocalPart = part => part == HolderPart.Head ? Camera.main.transform : part == HolderPart.RightHand ? BSFlexaPlayer.Instance.RightGrabHand.transform : null;
            DoorwayTrials.Run(path, places.Split(',').Select(name => ResizerTrials.Flat(Ride(path, file, Rides.Single(ride => ride.name == name)))).GetEnumerator());
        }

        static IEnumerator Ride(string path, string file, (string name, Vector3 from, Vector3 facing, float size) ride)
        {
            var frost = GameObject.Find("AltPlayFrost");
            var crystal = ThingSizeTrials.Body(FrostGun.GunName);
            var home = (crystal.position, crystal.rotation);
            var grip = crystal.transform.Find(GunGrips.FlatScreen).GetComponent<BSHeldEvents>();
            var ribbon = frost.GetComponentsInChildren<MeshRenderer>(true).Single(item => item.name == "Ribbon");
            var hand = BSFlexaPlayer.Instance.RightGrabHand;
            CarryPeopleTrials.Become(ride.size);
            yield return ride.size == 1f ? Settle : 4f;
            PlaySteps.Teleport(ride.from, ride.facing);
            yield return Settle;
            grip.GetComponentInParent<BSSyncedObject>()._TakeOwnership();
            yield return Settle;
            yield return CarryTrials.PickUp(grip.GetComponent<Collider>());
            yield return Settle;
            var (start, before) = (Head, Cost());
            var pull = KeepPulled();
            for (var pulled = Time.time; Time.time - pulled < PullsFor;) yield return 0f;
            Picture.TakeOwnView($"{file}-{ride.name}-riding", Head + (Head - start).normalized * 5f + Vector3.down * 2f);
            var during = Cost();
            pull.Dispose();
            yield return LandsWithin;
            var (end, along) = (Head, Vector3.Distance(start, Head));
            var middle = Vector3.Lerp(start, end, 0.5f);
            var aside = Vector3.Cross(Vector3.up, (end - start).normalized) * ride.size;
            Picture.Take($"{file}-{ride.name}-start", start + aside * 2f - (end - start).normalized * 1.5f + Vector3.up * 0.3f, start + (end - start).normalized * 3f + Vector3.down);
            Picture.Take($"{file}-{ride.name}-middle", middle + aside * 3f + Vector3.up * 0.8f, middle + Vector3.down * 0.6f);
            Picture.TakeOwnView($"{file}-{ride.name}-back", start + Vector3.down);
            Say(path, along > LeastRide, $"{ride.name} at size {ride.size}: held {hand.IsGrabbing}, rode {along:0.0} m, ice shown {ribbon.gameObject.activeInHierarchy}, stands at {end.ToString("0.0")}, {before} before, {during} riding, {Cost()} after");
            if (hand.IsGrabbing) hand.ReleaseGrab();
            yield return Settle;
            ThingSizeTrials.Stand(crystal, home.position, home.rotation);
            var stopped = Time.time;
            while (ribbon.gameObject.activeInHierarchy && Time.time - stopped < MeltsWithin) yield return 0f;
            Say(path, !ribbon.gameObject.activeInHierarchy, $"{ride.name}: melted {Time.time - stopped + LandsWithin:0} s after the ride");
            CarryPeopleTrials.Become(1f);
            yield return Settle;
        }

        static Vector3 Head => Camera.main.transform.position;

        static string Cost() => $"{UnityEditor.UnityStats.batches} batches {UnityEditor.UnityStats.triangles / 1000} k triangles";

        // The editor's own mouse reports a released trigger every frame, so each report is answered with a full pull before the gun's graph reads it.
        static IDisposable KeepPulled()
        {
            var isAnswering = false;
            var hook = new EventHook("OnTrigger");
            Action<CustomEventArgs> answer = told =>
            {
                if (isAnswering) return;
                isAnswering = true;
                EventBus.Trigger("OnTrigger", new CustomEventArgs(told.name, new object[] { 1f, told.arguments[1] }));
                isAnswering = false;
            };
            EventBus.Register(hook, answer);
            return new Released(() => EventBus.Unregister(hook, answer));
        }

        sealed class Released : IDisposable
        {
            readonly Action release;
            public Released(Action release) => this.release = release;
            public void Dispose() => release();
        }

        static void Say(string path, bool isRight, string words) => File.AppendAllText(path, $"{(isRight ? "ok" : "FAIL")} {words}\n");
    }
}
