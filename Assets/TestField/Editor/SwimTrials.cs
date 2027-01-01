using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BS;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace TestField.Building
{
    // Swims in Play mode without a headset, by two stand-in hands and by keys, gets out at the rim and off seats, and writes how far and how fast the body goes: one line a check in `Temp`, END last.
    public static class SwimTrials
    {
        const float Surface = -0.15f, FloatsOver = 0.2f, FloatsWithin = 0.05f, PullSeconds = 0.5f, SweepSeconds = 0.45f, HoverSeconds = 5f, HoversWithin = 0.25f, GlidesFrom = 0.8f, StillGoes = 0.4f, SweepGives = 0.6f;
        const float DriveSeconds = 2f, SwimsAtLeast = 1.6f, SwimsAtMost = 2.3f, TurnsWithin = 15f, EyesPass = 0.15f, SinkSeconds = 0.7f;
        static readonly Vector3 Deep = new Vector3(-28f, -2.35f, 89f), OverPool = new Vector3(-24f, 0f, 89f), AtRim = new Vector3(-32.55f, 0f, 89f), OnDeck = new Vector3(-34.5f, 0f, 89f);
        static readonly Vector3 Rest = new Vector3(0.2f, -0.2f, 0.55f), Hips = new Vector3(0.25f, -0.5f, 0f);
        static readonly Vector3[] Breaststroke = { new Vector3(0.08f, -0.25f, 0.6f), new Vector3(0.5f, -0.3f, 0.35f), new Vector3(0.15f, -0.45f, 0.2f), new Vector3(0.08f, -0.25f, 0.6f) };

        static Transform Head => Camera.main.transform;
        static VariableDeclarations Swim => Variables.Object(GameObject.Find("Swimming"));
        static Vector3 Speed => Swim.Get<Vector3>("speed");
        static float Over => Head.position.y - Surface;

        // `parts`: hands, keys, out, seats, sizes.
        public static void Start(string file, params string[] parts)
        {
            var path = DoorwayTrials.Prepare(file);
            var trials = new Dictionary<string, Func<string, IEnumerator>> { ["hands"] = ByHand, ["keys"] = ByKeys, ["out"] = GetOut, ["seats"] = OffASeat, ["sizes"] = AtEverySize };
            DoorwayTrials.Run(path, parts.Select(part => ResizerTrials.Flat(trials[part](path))).GetEnumerator());
        }

        static IEnumerator ByHand(string path)
        {
            PlaySteps.Teleport(OverPool, Vector3.right);
            yield return 5f;
            Say(path, Mathf.Abs(Over - FloatsOver) < FloatsWithin, $"floats | eyes {Told(Over)} over the water, body found {Swim.Get("torso") != null}, feet found {Swim.Get("ball") != null}");

            var flatScreen = Variables.Object(GameObject.Find(PlayerSize.Root)).Get<GameObject>(PlayerSize.FlatScreen);
            var hands = StandIn();
            flatScreen.SetActive(false);

            yield return Sink();
            var from = Over;
            yield return Holding(hands, HoverSeconds, Rest, Rest, Rest);
            Say(path, Mathf.Abs(Over - from) < HoversWithin, $"stays down | moved {Told(Over - from)} m in {HoverSeconds} s from {Told(from)}");

            yield return Sink();
            var start = Head.position;
            yield return Holding(hands, PullSeconds, Rest, Rest, Hips);
            var after = Level(Speed);
            yield return Holding(hands, 1f, Rest, Hips, Hips);
            var later = Level(Speed);
            yield return Holding(hands, 2f, Rest, Hips, Hips);
            Say(path, after > GlidesFrom && later > StillGoes * after, $"one-hand pull | {Told(after)} m/s as it ends, {Told(later)} a second later, {Told(Level(Speed))} after three, {Told(Level(Head.position - start))} m in all");

            yield return Sink();
            for (var part = 1; part < Breaststroke.Length; part++)
            {
                yield return Holding(hands, SweepSeconds, Rest, Breaststroke[part - 1], Breaststroke[part], true);
                Say(path, part > 1 || Level(Speed) > SweepGives, $"breaststroke, part {part} | {Told(Level(Speed))} m/s");
            }

            flatScreen.SetActive(true);
            GiveBack(hands);
        }

        static IEnumerator ByKeys(string path)
        {
            foreach (var (key, side) in new[] { (Key.W, Vector3.forward), (Key.D, Vector3.right), (Key.S, Vector3.back), (Key.A, Vector3.left) })
            {
                PlaySteps.Teleport(OverPool, Vector3.right);
                yield return 3f;
                var asked = Head.TransformDirection(side);
                DoorwayTrials.Keys(key);
                yield return DriveSeconds;
                var (speed, over) = (Speed, Over);
                DoorwayTrials.Keys();
                yield return 1f;
                Say(path, speed.magnitude > SwimsAtLeast && speed.magnitude < SwimsAtMost && Vector3.Angle(speed, asked) < TurnsWithin && Mathf.Abs(over - FloatsOver) < 0.1f,
                    $"{key} at the surface | {Told(speed.magnitude)} m/s, {Vector3.Angle(speed, asked):0} degrees off, eyes {Told(over)} over, {Told(Level(Speed))} m/s a second after letting go");
            }

            foreach (var (key, up, sign) in new[] { (Key.S, -30f, 1f), (Key.W, 40f, 1f) })
            {
                yield return Sink();
                yield return GunAimTrials.Look(up);
                var from = Over;
                DoorwayTrials.Keys(key);
                yield return 0.7f;
                var (rose, speed) = (Over - from, Speed);
                DoorwayTrials.Keys();
                Say(path, rose * sign > 0.1f, $"{key} under water, looking {up:0} up | {Told(rose)} m up in 0.7 s at {Told(speed.magnitude)} m/s");
                yield return GunAimTrials.Look(0f);
            }

            yield return OnTheBottom(path);

            PlaySteps.Teleport(OverPool, Vector3.right);
            yield return 3f;
            yield return GunAimTrials.Look(-60f);
            DoorwayTrials.Keys(Key.W);
            yield return 1.5f;
            Say(path, Over < -0.3f, $"dives from the surface, looking 60 down | eyes {Told(Over)} over after 1.5 s");
            DoorwayTrials.Keys();
            yield return GunAimTrials.Look(0f);

            yield return Sink();
            var deep = Over;
            DoorwayTrials.Keys(Key.Space);
            yield return 0.8f;
            var risen = Over;
            yield return 3f;
            var held = Over;
            DoorwayTrials.Keys();
            yield return 1f;
            Say(path, risen - deep > 0.2f && Mathf.Abs(held - FloatsOver) < 0.1f, $"Space rises | {Told(risen - deep)} m in 0.8 s, {Told(held)} over while still held, {Told(Over)} after");
        }

        // Feet that grip the floor would stop a swimmer: over the deep floor, and where the slope gets too shallow to float and they walk out.
        static IEnumerator OnTheBottom(string path)
        {
            yield return Sink();
            yield return GunAimTrials.Look(-40f);
            DoorwayTrials.Keys(Key.W);
            yield return 2.5f;
            var (over, speed) = (Over, Level(Speed));
            DoorwayTrials.Keys();
            yield return GunAimTrials.Look(0f);
            Say(path, speed > SwimsAtLeast - 0.4f, $"swims along the floor | {Told(speed)} m/s, eyes {Told(over)} over");

            PlaySteps.Teleport(new Vector3(-13f, 0f, 91f), Vector3.right);
            yield return 3f;
            DoorwayTrials.Keys(Key.W);
            var slowest = float.MaxValue;
            for (var began = Time.time; Time.time - began < 6f && Head.position.x < -4.5f;)
            {
                if (Time.time - began > 1f) slowest = Mathf.Min(slowest, Level(Speed));
                yield return null;
            }
            DoorwayTrials.Keys();
            yield return 1f;
            Say(path, Head.position.x > -4.6f && slowest > 0.5f && !Swim.Get<bool>("takes"), $"walks out over the slope | ends at {Head.position.ToString("0.00", CultureInfo.InvariantCulture)}, slowest {Told(slowest)} m/s, steers itself again {!Swim.Get<bool>("takes")}");
        }

        static IEnumerator GetOut(string path)
        {
            PlaySteps.Teleport(OnDeck, Vector3.left);
            yield return GunAimTrials.Look(0f);
            yield return 2f;
            var standing = Head.position.y;

            yield return ToTheRim();
            yield return 4f;
            Say(path, Swim.Get<bool>("swims") && Head.position.y < 0.3f, $"waits at the rim | still swims {Swim.Get<bool>("swims")}, eyes {Told(Over)} over");

            yield return ToTheRim();
            DoorwayTrials.Keys(Key.W);
            yield return 0.25f;
            var early = Swim.Get<float>("climbLeft");
            yield return Watch(path, "keeps swimming at the rim", standing, () => DoorwayTrials.Keys(Key.W));
            Say(path, early <= 0f, $"a quarter second at the rim | lift running {early > 0f}");

            yield return ToTheRim();
            yield return Tap();
            yield return Watch(path, "jumps at the rim", standing, null);

            var hands = StandIn();
            foreach (var (onRim, words) in new[] { (false, "grips the water"), (true, "grips the rim") })
            {
                yield return ToTheRim();
                foreach (var hand in hands) hand.standIn.SetParent(null);
                hands[0].standIn.position = Head.position + new Vector3(0f, -0.5f, -0.2f);
                hands[1].standIn.position = onRim ? new Vector3(-33.08f, 0.03f, 89f) : new Vector3(-32.6f, -0.3f, 89f);
                Swim.Set("rightGrips", true);
                Swim.Set("rightGripsSince", Time.time);
                if (onRim) yield return Watch(path, words, standing, null);
                else
                {
                    yield return 1.5f;
                    Say(path, Swim.Get<bool>("swims") && Head.position.y < 0.3f, $"{words} | still swims {Swim.Get<bool>("swims")}");
                }
                Swim.Set("rightGrips", false);
            }
            GiveBack(hands);
        }

        static IEnumerator Tap()
        {
            DoorwayTrials.Keys(Key.Space);
            yield return 0.12f;
            DoorwayTrials.Keys();
        }

        static IEnumerator ToTheRim()
        {
            DoorwayTrials.Keys();
            PlaySteps.Teleport(AtRim, Vector3.left);
            yield return 3f;
        }

        // Follows a lift to its end: the eyes may pass standing height by no more than legs hang longer in the air, and the player ends on the deck, steering as usual.
        static IEnumerator Watch(string path, string words, float standing, Action each, float size = 1f)
        {
            var (highest, highestAt, fastest, began, startedAt, endedAt) = (float.MinValue, 0f, 0f, Time.time, -1f, -1f);
            void Look()
            {
                if (Head.position.y > highest) (highest, highestAt) = (Head.position.y, Time.time - began);
            }
            while (Time.time - began < 4.5f && endedAt < 0f)
            {
                each?.Invoke();
                var lifts = Swim.Get<float>("climbLeft") > 0f;
                if (lifts && startedAt < 0f) startedAt = Time.time - began;
                if (!lifts && startedAt >= 0f) endedAt = Time.time - began;
                Look();
                fastest = Mathf.Max(fastest, Speed.y);
                yield return null;
            }
            DoorwayTrials.Keys();
            var settle = Time.time;
            while (Time.time - settle < 1.5f)
            {
                Look();
                yield return null;
            }
            var isOut = Head.position.x < -33f && Mathf.Abs(Head.position.y - standing) < 0.1f * Mathf.Max(size, 1f);
            Say(path, isOut && highest - standing < EyesPass * size + 0.02f && !Swim.Get<bool>("takes"),
                $"{words} | lift from {Told(startedAt)} to {Told(endedAt)} s, out {isOut} at {Head.position.ToString("0.00", CultureInfo.InvariantCulture)}, eyes at most {Told(highest - standing)} m over standing (at {Told(highestAt)} s), fastest {Told(fastest)} m/s up, steers itself again {!Swim.Get<bool>("takes")}");
        }

        // Every way off a seat in or beside the water: nobody may be pushed or lifted by the hands swinging back.
        static IEnumerator OffASeat(string path)
        {
            var stun = Variables.Object(GameObject.Find("PhaserRange/Stun"));
            foreach (var (spot, words) in new[] { (OverPool, "stunned in the middle"), (AtRim, "stunned at the rim") })
            {
                PlaySteps.Teleport(spot, Vector3.left);
                yield return 3f;
                // What a phaser's hit sends: the word, a spot and who it struck.
                var me = BSScene.Instance().users.First(user => user.isLocal);
                BSScene.Instance().link.OnOneShot("phaser" + new string('5', GunAim.SpotLength) + me.uid, me.id, false);
                for (var asked = Time.time; !stun.Get<bool>("stunned") && Time.time - asked < 5f;) yield return null;
                var wasStunned = stun.Get<bool>("stunned");
                var from = Head.position;
                for (var asked = Time.time; stun.Get<bool>("stunned") && Time.time - asked < 8f;) yield return null;
                var farthest = 0f;
                for (var began = Time.time; Time.time - began < 3f;)
                {
                    farthest = Mathf.Max(farthest, Level(Head.position - from));
                    yield return null;
                }
                Say(path, wasStunned && farthest < 0.3f && Swim.Get<bool>("swims"), $"{words} | stunned {wasStunned}, moved {Told(farthest)} m in 3 s after, swims {Swim.Get<bool>("swims")}, eyes {Told(Over)} over");
            }

            var seat = GameObject.Find("TestBoat").GetComponentInChildren<BSSeat>();
            PlaySteps.Teleport(seat.transform.position + new Vector3(0f, 0.1f, -3.5f), Vector3.forward);
            yield return 2f;
            seat._Sit();
            for (var asked = Time.time; !seat.IsOccupiedByLocalPlayer && Time.time - asked < 12f;) yield return null;
            var sat = seat.IsOccupiedByLocalPlayer;
            yield return 1.5f;
            var steersInSeat = !Swim.Get<bool>("takes");
            yield return Tap();
            for (var asked = Time.time; seat.IsOccupiedByLocalPlayer && Time.time - asked < 3f;) yield return null;
            var (off, lifted) = (Head.position, false);
            for (var began = Time.time; Time.time - began < 3f;)
            {
                lifted |= Swim.Get<float>("climbLeft") > 0f;
                yield return null;
            }
            Say(path, sat && steersInSeat && !seat.IsOccupiedByLocalPlayer && !lifted, $"off the boat | sat {sat}, app steers in the seat {steersInSeat}, lifted {lifted}, moved {Told(Level(Head.position - off))} m in 3 s, swims {Swim.Get<bool>("swims")}, eyes {Told(Over)} over");
        }

        static IEnumerator AtEverySize(string path)
        {
            foreach (var size in new[] { 0.25f, 0.5f, 2f })
            {
                yield return ResizerTrials.Become(size);
                yield return GunAimTrials.Look(0f);
                PlaySteps.Teleport(OnDeck, Vector3.left);
                yield return 2f;
                var standing = Head.position.y;
                PlaySteps.Teleport(OverPool, Vector3.right);
                yield return 4f;
                var over = Over / size;
                DoorwayTrials.Keys(Key.W);
                yield return DriveSeconds;
                Say(path, (size > 1f || Mathf.Abs(over - FloatsOver) < FloatsWithin) && Speed.magnitude > (size > 1f ? 0.8f : SwimsAtLeast), $"size {size} | floats {Told(over)} of a full size over, swims {Told(Speed.magnitude)} full-size m/s");
                DoorwayTrials.Keys();
                PlaySteps.Teleport(new Vector3(-33f + 0.5f * size, 0f, 89f), Vector3.left);
                yield return 3f;
                yield return Watch(path, $"size {size}, keeps swimming at the rim", standing, () => DoorwayTrials.Keys(Key.W), size);
            }
            yield return ResizerTrials.Become(1f);
        }

        // A teleport leaves the legs springing and the graph brings whoever falls in up again, so the body is stilled and told that it swam.
        static IEnumerator Sink()
        {
            PlaySteps.Teleport(Deep, Vector3.right);
            for (var began = Time.time; Time.time - began < SinkSeconds;)
            {
                Swim.Set("surfaces", false);
                Swim.Set("plunges", false);
                yield return null;
            }
            foreach (var part in Swim.Get<Rigidbody>("torso").transform.root.GetComponentsInChildren<Rigidbody>()) if (!part.isKinematic) part.linearVelocity = Vector3.zero;
            yield return 0.1f;
        }

        static (string name, object was, Transform standIn)[] StandIn()
        {
            var hands = new[] { "left", "right" }.Select(name => (name, was: Swim.Get(name), standIn: new GameObject($"Stand-in {name} hand").transform)).ToArray();
            foreach (var hand in hands)
            {
                // On the head, so that a stand-in never trails it by a frame, which would look like a stroke.
                hand.standIn.SetParent(Head, false);
                Swim.Set(hand.name, hand.standIn);
            }
            Hold(hands, Rest, Rest);
            return hands;
        }

        static void GiveBack((string name, object was, Transform standIn)[] hands)
        {
            foreach (var hand in hands)
            {
                Swim.Set(hand.name, hand.was);
                Object.Destroy(hand.standIn.gameObject);
            }
        }

        static IEnumerator Holding((string name, object was, Transform standIn)[] hands, float seconds, Vector3 left, Vector3 from, Vector3 to, bool both = false)
        {
            for (var began = Time.time; Time.time - began < seconds;)
            {
                var right = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, (Time.time - began) / seconds));
                Hold(hands, both ? right : left, right);
                yield return null;
            }
        }

        static void Hold((string name, object was, Transform standIn)[] hands, Vector3 left, Vector3 right)
        {
            hands[0].standIn.localPosition = Mirrored(left);
            hands[1].standIn.localPosition = right;
        }

        static Vector3 Mirrored(Vector3 spot) => Vector3.Scale(spot, new Vector3(-1f, 1f, 1f));

        static float Level(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up).magnitude;

        static string Told(float number) => number.ToString("0.00", CultureInfo.InvariantCulture);

        static void Say(string path, bool isRight, string words) => File.AppendAllText(path, $"{(isRight ? "ok" : "FAIL")} {words}\n");
    }
}
