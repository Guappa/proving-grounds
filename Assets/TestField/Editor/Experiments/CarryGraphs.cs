using System;
using System.Linq;
using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // The graph behind CarryPeople.cs, run by every copy for its own player: as the small one, who claims a body and is carried in it, and as the big one, who holds it.
    // Whoever holds a body owns it, so the hand is never in doubt; the small player's own copy decides when to sit, to fly and to get down.
    // Let go at their own head or shoulder, the big one keeps the body there, and every copy moves the seat after the big one's avatar as that copy draws it.
    static class CarryGraphs
    {
        internal const string Bodies = "bodies", Syncs = "syncs", Grips = "grips", Seats = "seats", SeatBodies = "seatBodies", Parks = "parks", Sizes = "sizes", Hands = "hands", AloneSince = "aloneSince", BeatsAt = "beatsAt", FarSince = "farSince", UsedAt = "usedAt", TendedUntil = "tendedUntil", Swings = "swings";
        // Where a body rides (0 nowhere, else a place below), the same for those this player bears, since when, and the bearer's size.
        internal const string Rides = "rides", Bears = "bears", RidesSince = "ridesSince", BearerSizes = "bearerSizes", Anchors = "anchors";
        // From the bearer's own eyes or shoulder, from the bones other copies see, and from the eyes to where a hand puts somebody: right, up and ahead for a bearer of size 1.
        internal const string OwnPlaces = "ownPlaces", SeenPlaces = "seenPlaces", ReachedPlaces = "reachedPlaces", Root = "root";
        internal const string At = "at", Heard = "heard", Mine = "mine", EverySeat = "everySeat", Player = "player", Stun = "stun", Water = "water", Mode = "mode";
        const string AsksAt = "asksAt", GivesUpAt = "givesUpAt", SafeUntil = "safeUntil", LostAt = "lostAt", BeatAt = "beatAt", FliesUntil = "fliesUntil", FallsAtMost = "fallsAtMost", LooksAt = "looksAt", Yaw = "yaw", Chosen = "chosen", ChosenGap = "chosenGap";
        const string Busy = "busy", Stirs = "stirs", Sits = "sits", HasSat = "hasSat", SitsNow = "sitsNow";
        const string Clear = "clear", FliesFrom = "fliesFrom", FliesAt = "fliesAt", Speed = "speed", LastHead = "lastHead", HeadSpeed = "headSpeed", Beside = "beside";
        // The seat being moved, worked out once a step: a value wired to several nodes is worked out again for each.
        const string SeatGoal = "seatGoal", SeatSpot = "seatSpot", SeatAhead = "seatAhead", SeatGap = "seatGap";
        internal static readonly string[] Numbers = { Mode, AsksAt, GivesUpAt, SafeUntil, LostAt, BeatAt, FliesUntil, FallsAtMost, LooksAt, Yaw, SeatGap, Chosen, ChosenGap };
        internal static readonly string[] Flags = { Busy, Stirs, Sits, HasSat, SitsNow };
        internal static readonly string[] Vectors = { Clear, FliesFrom, FliesAt, Speed, LastHead, HeadSpeed, Beside, SeatGoal, SeatSpot, SeatAhead };
        internal const int NoSlot = -1;

        // What this player is, as the small one.
        internal const float OnFoot = 0f, Asks = 1f, Offers = 2f, Carried = 3f, Flies = 4f, Lands = 5f;
        // page/src/games.ts puts these back for a new visit. A size in hundredths, 0 while nobody can be picked up there.
        const string Key = "try.carry.slot";
        const string Call = "lift", Holds = "h", Drops = "d", Bearing = "r", Me = "me";
        const int KindAt = 5, SpotAt = 6;

        internal const float SmallestShare = 2f;
        const float SmallEnough = 0.51f, SameSize = 0.01f;
        const float AsksEvery = 0.5f, AnswersWithin = 4f, TakenWithin = 2.5f, SitsWithin = 2f, BeatsEvery = 1f, SilentFor = 3.5f, AloneFor = 3f, LooksEvery = 0.25f;
        const float SafeAfterJump = 3f, SafeAfterLanding = 1f;
        const float InUse = -10f;
        // The hand's own pace beside the head's: a player who walks and lets go sets down what they hold.
        const float ThrownFrom = 1.5f, FastestThrow = 9f, SwingShare = 0.35f, HeadJumps = 1f;
        const float Gravity = 9.81f, FastestFall = 12f, GentleFall = 1.5f, FliesFor = 8f, Bounce = 0.35f, FloorFacesUp = 0.6f, OffSurface = 0.01f, UnderLand = -5f;
        // The standing player round the body's middle: how far the ends of the capsule lie from it.
        const float BodyRadius = 0.2f, Head = 0.72f, FeetClear = 0.03f;
        const float NewPlace = 3f;
        // A rider's own body is thrown by a seat that leaps, so after a teleport of the holder the seat hurries there instead.
        const float LeastHurry = 30f, HurryWithin = 0.4f;
        // As a hand opens, the body shows for a moment at the place where it was picked up: a leap this long has to last before the seat goes after it.
        const float Leap = 0.5f, LeapLasts = 0.3f;
        // The app puts a rider at the exit a frame after they stand, and not at all once the seat is far away.
        const float ParksAfter = 1f;
        // Five of the six places are nearly always empty, and an empty one costs nothing once it is tidied up.
        const float StaysTended = 2f;
        const float LeastFlat = 0.3f;

        internal const int Nowhere = 0, OnHead = 1, OnLeftShoulder = 2, OnRightShoulder = 3;
        // For a bearer of size 1: how near to a place a let-go counts as putting them there.
        const float PutsWithin = 0.25f;
        // On a flat screen a held player stays out in front, so there the look says it: up, more than 35 degrees.
        const float LooksUp = 0.57f;
        // The hips' height over what they sit on, for a rider of size 1.
        const float SitsOver = 0.15f;
        // The anchor is on the avatar a frame or two after it is asked for, and the rider slides there rather than leaps.
        const float AnchorWithin = 0.1f, SlidesFor = 0.3f;
        // Clear of the bearer, for one who gets down or whose bearer is gone.
        const float BesideBearer = 0.45f, BesideAtLeast = 0.15f, SidePush = 0.6f, SlowestThrow = 0.7f;
        // A rider's grip is as tall as they sit, so it stays clear of the bearer's eyes: its share of a standing one's height, and its middle over the hips.
        const float SeatedShare = 0.6f, SeatedMiddle = 0.28f;
        // On a flat screen nobody can look at their own shoulder, so there the grip hangs where a look up ends: a ball this wide, from the eyes of a bearer of size 1.
        const float GripRound = 0.29f;
        static readonly Vector3 LookedUpAt = new Vector3(0f, 0.32f, 0.06f);
        const int InvisibleLayer = 21;
        static readonly int Solid = (PhaserGraphs.Solid | 1 << InvisibleLayer) & ~(1 << AltspaceVRKit.SceneColliders.ColliderRoles.GrabbableLayer);

        internal static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/{CarryPeople.Root}.asset");
            FollowSizes(writer);
            HearHands(writer);
            HearHolder(writer);

            var isSmall = writer.IsMore(SmallEnough, MySize(writer));
            var steps = writer.Add(new Sequence { outputCount = 5 });
            writer.Flow(Resting.Ticks(writer, writer.Add(new FixedUpdate()).trigger, 0f, writer.Either(isSmall, writer.Either(writer.Get(Busy), writer.IsMore(writer.Get(Mode), 0.5f)))), steps.enter);
            FeelHead(writer, steps.multiOutputs[0]);
            LookAtSeats(writer, steps.multiOutputs[1]);
            var slots = writer.Add(new For());
            writer.Feed(CarryPeople.Slots, slots.lastIndex);
            writer.Flow(writer.InOrder(steps.multiOutputs[2], writer.Set(Stirs, false)), slots.enter);
            LookAfter(writer, writer.InOrder(slots.body, writer.Set(At, slots.currentIndex)));
            writer.InOrder(steps.multiOutputs[3], writer.Set(Busy, writer.Get(Stirs)));
            BeSmall(writer, steps.multiOutputs[4]);
            return writer.Save();
        }

        static ValueOutput Of(GraphWriter writer, string list, string index) => writer.Item(writer.Get(list), writer.Get(index));

        static SetListItem Put(GraphWriter writer, string list, string index, object value) => writer.SetItem(writer.Get(list), writer.Get(index), value);

        static ValueOutput MySize(GraphWriter writer) => writer.GetFrom(writer.Get(Player), PlayerSize.Size);

        static ValueOutput Owns(GraphWriter writer, string index) => writer.Call(typeof(BSSyncedObject), "_DoIOwn", Type.EmptyTypes, Of(writer, Syncs, index)).result;

        static InvokeMember TakeOver(GraphWriter writer) => writer.Call(typeof(BSSyncedObject), "_TakeOwnership", Type.EmptyTypes, Of(writer, Syncs, Mine));

        static ValueOutput Position(GraphWriter writer, string list, string index) => writer.Read(typeof(Rigidbody), "position", Of(writer, list, index));

        static ValueOutput Height(GraphWriter writer, ValueOutput spot) => writer.Read(typeof(Vector3), "y", spot);

        static ValueOutput Down(GraphWriter writer, object spot, object metres) => writer.Less(spot, writer.Scaled(Vector3.up, metres));

        static ValueOutput IsIn(GraphWriter writer, float mode) => writer.IsSame(writer.Get(Mode), mode);

        static ValueOutput IsStunned(GraphWriter writer) => writer.Either(writer.GetFrom(writer.Get(Stun), "asked"), writer.GetFrom(writer.Get(Stun), "stunned"));

        static ValueOutput Unchanged(GraphWriter writer) => writer.IsSame(writer.GetFrom(writer.Get(Player), PlayerSize.Wanted), MySize(writer));

        static ValueOutput StepSeconds(GraphWriter writer) => writer.Read(typeof(Time), "fixedDeltaTime");

        static SetSpaceStateValue Store(GraphWriter writer, string index, ValueOutput size) =>
            TimedGame.StoreAt(writer, writer.Reading(Key, writer.Get(index), ""), writer.Reading("", writer.Times(size, 100f), ""));

        // A place nobody can be picked up at any more: whoever still holds it opens their hand.
        static ControlOutput Free(GraphWriter writer, ControlOutput from, string index) =>
            writer.InOrder(from, Put(writer, Sizes, index, 0f), Store(writer, index, Of(writer, Sizes, index)));

        static ValueOutput IsOfferedAt(GraphWriter writer, string index) => writer.IsMore(Of(writer, Sizes, index), 0f);

        static void FollowSizes(GraphWriter writer)
        {
            var heard = Enumerable.Range(0, CarryPeople.Slots).Select(slot =>
            {
                var (from, value) = TimedGame.ChangedAt(writer, writer.Add(new Literal(typeof(string), Key + slot)).output);
                return writer.InOrder(from, writer.Set(Heard, slot), Put(writer, Sizes, Heard, writer.Maths("Clamp", writer.Times(TimedGame.Number(writer, value), 0.01f), 0f, PlayerSize.OwnSize)),
                    Put(writer, Rides, Heard, writer.Choose(IsOfferedAt(writer, Heard), Of(writer, Rides, Heard), (float)Nowhere)), Put(writer, TendedUntil, Heard, writer.Plus(SoundGraphs.Now(writer), StaysTended)));
            }).ToArray();
            writer.InOrder(Resting.Joined(writer, heard), writer.Set(Busy, true), Resting.Wake(writer));
        }

        static void HearHands(GraphWriter writer)
        {
            var releases = new ControlOutput[CarryPeople.Slots];
            for (var slot = 0; slot < CarryPeople.Slots; slot++)
            {
                var grabbed = writer.Add(new OnGrab());
                writer.Feed(writer.Get(CarryPeople.GripName + slot), grabbed.banterHeldEvents);
                writer.InOrder(grabbed.trigger, writer.Set(Heard, slot), Put(writer, Hands, Heard, writer.Plus(Of(writer, Hands, Heard), 1f)), Put(writer, BeatsAt, Heard, 0f),
                    Put(writer, Swings, Heard, Vector3.zero), writer.Set(Busy, true), Resting.Wake(writer));

                var released = writer.Add(new OnRelease());
                writer.Feed(writer.Get(CarryPeople.GripName + slot), released.banterHeldEvents);
                releases[slot] = writer.InOrder(released.trigger, writer.Set(Heard, slot));
            }

            // Of two players who grab together one keeps the body, and the app opens the other's hand: that hand drops nobody.
            var isLast = writer.When(writer.Both(writer.Both(writer.IsSame(Of(writer, Hands, Heard), 0f), writer.IsMore(Of(writer, Sizes, Heard), 0f)), Owns(writer, Heard)));
            writer.Flow(writer.InOrder(Resting.Joined(writer, releases), Put(writer, Hands, Heard, writer.Maths("Max", writer.Subtract(Of(writer, Hands, Heard), 1f), 0f))), isLast.enter);
            var swing = Of(writer, Swings, Heard);
            var isThrow = writer.When(writer.IsMore(writer.Length(writer.Less(swing, writer.Get(HeadSpeed))), writer.Times(writer.Maths("Max", MySize(writer), PlayerSize.OwnSize), ThrownFrom)));
            writer.Flow(isLast.ifTrue, isThrow.enter);
            Tell(writer, isThrow.ifTrue, Heard, Drops, swing);
            var mayBear = writer.When(writer.Both(IsBigEnough(writer, Of(writer, Sizes, Heard)), writer.Not(IsStunned(writer))));
            writer.Flow(isThrow.ifFalse, mayBear.enter);
            var isPut = writer.When(writer.IsMore(writer.Get(Chosen), 0f));
            writer.Flow(ChoosePlace(writer, mayBear.ifTrue), isPut.enter);
            Bear(writer, isPut.ifTrue);
            Tell(writer, Resting.Joined(writer, mayBear.ifFalse, isPut.ifFalse), Heard, Drops, Vector3.zero);
        }

        static ValueOutput IsBigEnough(GraphWriter writer, ValueOutput size) => writer.IsMore(writer.Plus(MySize(writer), SameSize), writer.Times(size, SmallestShare));

        // The nearest free one within reach of where the hand let go.
        static ControlOutput ChoosePlace(GraphWriter writer, ControlOutput from)
        {
            var head = writer.Add(new GetLocalUserState());
            var places = new[] { OnHead, OnLeftShoulder, OnRightShoulder };
            from = writer.InOrder(from, writer.Set(Yaw, LookYaw(writer)), writer.Set(Chosen, (float)Nowhere), writer.Set(ChosenGap, writer.Times(MySize(writer), PutsWithin)));
            foreach (var place in places)
            {
                var spot = PlaceSpot(writer, head.userPosition, Facing(writer), writer.Item(writer.Get(ReachedPlaces), place - 1), MySize(writer), Of(writer, Sizes, Heard));
                var gap = writer.Length(writer.Less(Position(writer, Bodies, Heard), spot));
                var isNearer = writer.When(writer.Both(writer.IsMore(writer.Get(ChosenGap), gap), IsFree(writer, place)));
                writer.Flow(from, isNearer.enter);
                from = Resting.Joined(writer, writer.InOrder(isNearer.ifTrue, writer.Set(ChosenGap, gap), writer.Set(Chosen, (float)place)), isNearer.ifFalse);
            }
            var up = writer.Read(typeof(Vector3), "y", Turned(writer, head.userRotation, Vector3.forward));
            var looksUp = writer.When(writer.Both(writer.IsSame(writer.Get(Chosen), (float)Nowhere), writer.Both(IsFlatScreen(writer), writer.IsMore(up, LooksUp))));
            writer.Flow(from, looksUp.enter);
            object firstFree = (float)Nowhere;
            foreach (var place in places.Reverse()) firstFree = writer.Choose(IsFree(writer, place), (float)place, firstFree);
            return Resting.Joined(writer, writer.InOrder(looksUp.ifTrue, writer.Set(Chosen, firstFree)), looksUp.ifFalse);
        }

        static ValueOutput IsFlatScreen(GraphWriter writer) => writer.Read(typeof(GameObject), "activeInHierarchy", writer.GetFrom(writer.Get(Player), PlayerSize.FlatScreen));

        // One rider to a place.
        static ValueOutput IsFree(GraphWriter writer, int place) =>
            writer.Not(Enumerable.Range(0, CarryPeople.Slots).Select(slot => writer.IsSame(writer.Item(writer.Get(Bears), slot), (float)place)).Aggregate(writer.Either));

        static void Bear(GraphWriter writer, ControlOutput from)
        {
            var anchor = Of(writer, Anchors, Heard);
            var place = writer.Get(Chosen);
            // The upper arm starts at the shoulder's joint, and every avatar has one; the shoulder bone itself may be missing.
            var bone = writer.Choose(writer.IsSame(place, (float)OnHead), AvatarBoneName.HEAD, writer.Choose(writer.IsSame(place, (float)OnLeftShoulder), AvatarBoneName.LEFTARM_UPPER, AvatarBoneName.RIGHTARM_UPPER));
            writer.InOrder(from, writer.Write(typeof(BSAttachedObject), "AvatarAttachmentPoint", anchor, bone), writer.Call(typeof(BSAttachedObject), "_Attach", new[] { typeof(string) }, anchor, Me),
                Put(writer, Bears, Heard, place), Put(writer, Rides, Heard, place), Put(writer, RidesSince, Heard, SoundGraphs.Now(writer)), Put(writer, BearerSizes, Heard, MySize(writer)),
                Put(writer, BeatsAt, Heard, 0f), writer.Set(Busy, true), Resting.Wake(writer));
        }

        static ValueOutput Turned(GraphWriter writer, object turn, object vector) =>
            writer.Call(typeof(Quaternion), "op_Multiply", new[] { typeof(Quaternion), typeof(Vector3) }, null, turn, vector).result;

        // Where a rider's middle belongs, from a point on the bearer.
        static ValueOutput PlaceSpot(GraphWriter writer, ValueOutput from, object turn, ValueOutput place, ValueOutput bearerSize, ValueOutput riderSize) =>
            writer.Sum(from, Turned(writer, turn, writer.Scaled(place, bearerSize)), writer.Scaled(Vector3.up, writer.Times(riderSize, SitsOver)));

        static ValueOutput PlaceOf(GraphWriter writer, string places, string whose) =>
            writer.Item(writer.Get(places), writer.Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, writer.Subtract(Of(writer, whose, At), 1f)).result);

        static ValueOutput AnchorOf(GraphWriter writer) => writer.Read(typeof(Component), "transform", Of(writer, Anchors, At));

        // From the body to its place on the bearer.
        static ValueOutput Slid(GraphWriter writer, ValueOutput spot) => writer.Call(typeof(Vector3), "Lerp", new[] { typeof(Vector3), typeof(Vector3), typeof(float) }, null, Position(writer, Bodies, At), spot,
            writer.Maths("Clamp01", writer.Over(writer.Subtract(writer.Subtract(SoundGraphs.Now(writer), Of(writer, RidesSince, At)), AnchorWithin), SlidesFor))).result;

        static ValueOutput IsRiding(GraphWriter writer, string index) => writer.IsMore(Of(writer, Rides, index), 0f);

        // On the bearer's own copy: the body goes with their avatar until a hand takes it, its player gets down or the bearer can't bear them any more.
        static void KeepBearing(GraphWriter writer, ControlOutput from, ValueOutput size, ValueOutput isOffered)
        {
            var bears = writer.When(writer.IsMore(Of(writer, Bears, At), 0f));
            writer.Flow(from, bears.enter);
            var isTaken = writer.When(writer.Either(writer.Not(isOffered), writer.Either(writer.IsMore(Of(writer, Hands, At), 0f), writer.Not(Owns(writer, At)))));
            writer.Flow(bears.ifTrue, isTaken.enter);
            var mayBear = writer.When(writer.Both(IsBigEnough(writer, size), writer.Not(IsStunned(writer))));
            writer.Flow(isTaken.ifFalse, mayBear.enter);
            var over = Resting.Joined(writer, isTaken.ifTrue, Tell(writer, mayBear.ifFalse, At, Drops, Vector3.zero));
            writer.InOrder(over, writer.Call(typeof(BSAttachedObject), "_Detach", new[] { typeof(string) }, Of(writer, Anchors, At), Me), Put(writer, Bears, At, 0f), Put(writer, Rides, At, 0f));

            var spot = PlaceSpot(writer, writer.Read(typeof(Transform), "position", AnchorOf(writer)), Facing(writer), PlaceOf(writer, OwnPlaces, Bears), MySize(writer), size);
            var kept = PutBody(writer, writer.InOrder(mayBear.ifTrue, writer.Set(Yaw, LookYaw(writer)), Put(writer, BearerSizes, At, MySize(writer))), At, Slid(writer, spot), Facing(writer));
            Beat(writer, kept, Bearing, writer.Sum(writer.Scaled(Vector3.right, Of(writer, Bears, At)), writer.Scaled(Vector3.up, MySize(writer))));
        }

        static void Beat(GraphWriter writer, ControlOutput from, string kind, object words)
        {
            var now = SoundGraphs.Now(writer);
            var beats = writer.When(writer.Both(writer.IsMore(now, Of(writer, BeatsAt, At)), Owns(writer, At)));
            writer.Flow(from, beats.enter);
            Tell(writer, writer.InOrder(beats.ifTrue, Put(writer, BeatsAt, At, writer.Plus(now, BeatsEvery))), At, kind, words);
        }

        // Every copy hears where somebody rides and how big their bearer is, once a second for those who come late.
        static void HearBearer(GraphWriter writer, ControlOutput from, ValueOutput kind, ValueOutput words)
        {
            // The bearer may still say so for a moment after their rider got down.
            var rides = writer.Both(writer.IsSame(kind, Bearing), IsOfferedAt(writer, Heard));
            ValueOutput Told(string part) => writer.Read(typeof(Vector3), part, words);
            var place = writer.Choose(rides, writer.Maths("Round", writer.Maths("Clamp", Told("x"), (float)Nowhere, (float)OnRightShoulder)), (float)Nowhere);
            var changes = writer.When(writer.Not(writer.IsSame(Of(writer, Rides, Heard), writer.Get(Chosen))));
            writer.Flow(writer.InOrder(from, writer.Set(Chosen, place), Put(writer, BearerSizes, Heard, writer.Choose(rides, writer.Maths("Clamp", Told("y"), PlayerSize.Smallest, PlayerSize.Largest), Of(writer, BearerSizes, Heard)))), changes.enter);
            writer.InOrder(changes.ifTrue, Put(writer, Rides, Heard, writer.Get(Chosen)), Put(writer, RidesSince, Heard, SoundGraphs.Now(writer)));
        }

        static ControlOutput Tell(GraphWriter writer, ControlOutput from, string index, string kind, object speed)
        {
            var tell = writer.Add(new SendOneShot());
            var capped = writer.Call(typeof(Vector3), "ClampMagnitude", new[] { typeof(Vector3), typeof(float) }, null, speed, FastestThrow).result;
            writer.Feed(TimedGame.Joined(writer, writer.Reading(Call, writer.Get(index), kind), GunAim.Told(writer, capped)), tell.data);
            writer.Flow(from, tell.inputTrigger);
            return tell.outputTrigger;
        }

        static void FeelHead(GraphWriter writer, ControlOutput from)
        {
            var head = writer.Add(new GetLocalUserState()).userPosition;
            var moved = writer.Less(head, writer.Get(LastHead));
            var pace = writer.Choose(writer.IsMore(writer.Length(moved), HeadJumps), Vector3.zero, writer.Scaled(moved, writer.Over(1f, StepSeconds(writer))));
            writer.InOrder(from, writer.Set(HeadSpeed, Smoothed(writer, writer.Get(HeadSpeed), pace)), writer.Set(LastHead, head));
        }

        static ValueOutput Smoothed(GraphWriter writer, ValueOutput last, ValueOutput now) =>
            writer.Call(typeof(Vector3), "Lerp", new[] { typeof(Vector3), typeof(Vector3), typeof(float) }, null, last, now, SwingShare).result;

        static void LookAtSeats(GraphWriter writer, ControlOutput from)
        {
            var now = SoundGraphs.Now(writer);
            var due = writer.When(writer.IsMore(now, writer.Get(LooksAt)));
            writer.Flow(from, due.enter);
            var seat = writer.Add(new ForEach());
            writer.Feed(writer.Get(EverySeat), seat.collection);
            writer.Flow(writer.InOrder(due.ifTrue, writer.Set(LooksAt, writer.Plus(now, LooksEvery)), writer.Set(Sits, false)), seat.enter);
            var here = writer.When(writer.Read(typeof(BSSeat), "IsOccupiedByLocalPlayer", seat.currentItem));
            writer.Flow(seat.body, here.enter);
            writer.InOrder(here.ifTrue, writer.Set(Sits, true));
        }

        // On every copy, for each of the bodies in turn.
        static void LookAfter(GraphWriter writer, ControlOutput from)
        {
            var steps = writer.Add(new Sequence { outputCount = 5 });
            var now = SoundGraphs.Now(writer);
            var size = Of(writer, Sizes, At);
            var isOffered = writer.IsMore(size, 0f);
            var isTaken = Mounts.IsTaken(writer, Of(writer, Seats, At));
            var inUse = writer.Either(writer.Either(isOffered, isTaken), writer.Either(IsOut(writer, Bodies), IsOut(writer, SeatBodies)));
            var isTended = writer.When(writer.Either(isOffered, writer.IsMore(Of(writer, TendedUntil, At), now)));
            writer.Flow(from, isTended.enter);
            writer.Flow(writer.InOrder(isTended.ifTrue, writer.Set(Stirs, true), Put(writer, TendedUntil, At, writer.Choose(inUse, writer.Plus(now, StaysTended), Of(writer, TendedUntil, At)))), steps.enter);
            OpenToHands(writer, steps.multiOutputs[0], size, isOffered);
            KeepBearing(writer, steps.multiOutputs[1], size, isOffered);
            MoveSeat(writer, steps.multiOutputs[2], writer.Either(isOffered, isTaken));
            KeepHold(writer, steps.multiOutputs[3], size, isOffered);
            KeepHouse(writer, steps.multiOutputs[4], isOffered);
        }

        static ValueOutput IsOut(GraphWriter writer, string list) => writer.IsMore(Height(writer, Position(writer, list, At)), InUse);

        // Only somebody big enough finds it, and never one's own.
        static void OpenToHands(GraphWriter writer, ControlOutput from, ValueOutput size, ValueOutput isOffered)
        {
            var opens = writer.Both(writer.Both(writer.Both(isOffered, IsBigEnough(writer, size)), writer.Not(writer.IsSame(writer.Get(At), writer.Get(Mine)))), writer.Not(IsBehindAnother(writer)));
            var grip = Of(writer, Grips, At);
            var isOpen = writer.When(opens);
            writer.Flow(from, isOpen.enter);
            var isClosing = writer.When(writer.Read(typeof(Collider), "enabled", grip));
            writer.Flow(isOpen.ifFalse, isClosing.enter);
            writer.InOrder(isClosing.ifTrue, writer.Write(typeof(Collider), "enabled", grip, false));

            var place = writer.Read(typeof(Component), "transform", grip);
            var isFitted = writer.Both(writer.Read(typeof(Collider), "enabled", grip), writer.Both(writer.Not(IsRiding(writer, At)), writer.IsSame(writer.Read(typeof(Vector3), "y", writer.Read(typeof(Transform), "localScale", place)), size)));
            var fits = writer.When(writer.Not(isFitted));
            writer.Flow(isOpen.ifTrue, fits.enter);
            var isLookedUpAt = writer.When(IsBorneOnScreen(writer));
            writer.Flow(fits.ifTrue, isLookedUpAt.enter);
            var head = writer.Add(new GetLocalUserState());
            var turn = writer.Call(typeof(Quaternion), "Euler", new[] { typeof(Vector3) }, null, writer.Scaled(Vector3.up, LookYaw(writer))).result;
            var hung = writer.InOrder(isLookedUpAt.ifTrue, writer.Write(typeof(Transform), "position", place, writer.Sum(head.userPosition, Turned(writer, turn, writer.Scaled(LookedUpAt, MySize(writer))))),
                writer.Write(typeof(Transform), "localScale", place, writer.Scaled(new Vector3(1f, GripRound, 1f), MySize(writer))));
            var seated = writer.InOrder(isLookedUpAt.ifFalse, writer.Write(typeof(Transform), "localPosition", place, writer.Scaled(writer.Choose(IsRiding(writer, At), Vector3.up * SeatedMiddle, Vector3.zero), size)),
                writer.Write(typeof(Transform), "localScale", place, writer.Scaled(writer.Choose(IsRiding(writer, At), new Vector3(1f, SeatedShare, 1f), Vector3.one), size)));
            writer.InOrder(Resting.Joined(writer, hung, seated), writer.Write(typeof(Collider), "enabled", grip, true));
        }

        static ValueOutput IsBorneOnScreen(GraphWriter writer) => writer.Both(writer.IsMore(Of(writer, Bears, At), 0f), IsFlatScreen(writer));

        // Every rider's grip hangs in the same place on a flat screen, so only the first is open: the head's, then the left shoulder's.
        static ValueOutput IsBehindAnother(GraphWriter writer)
        {
            var own = Of(writer, Bears, At);
            ValueOutput IsBefore(int slot) => writer.Both(writer.IsMore(writer.Item(writer.Get(Bears), slot), 0f), writer.IsMore(own, writer.Item(writer.Get(Bears), slot)));
            return writer.Both(IsBorneOnScreen(writer), Enumerable.Range(0, CarryPeople.Slots).Select(IsBefore).Aggregate(writer.Either));
        }

        // The flying player's own copy knows best where they are; everyone else follows the body.
        static void MoveSeat(GraphWriter writer, ControlOutput from, ValueOutput follows)
        {
            var isMine = writer.IsSame(writer.Get(At), writer.Get(Mine));
            var seat = Of(writer, SeatBodies, At);
            var here = writer.Get(SeatSpot);
            var target = writer.Get(SeatGoal);
            var ahead = writer.Get(SeatAhead);
            var away = writer.Get(SeatGap);
            var now = SoundGraphs.Now(writer);
            var goes = writer.When(follows);
            writer.Flow(from, goes.enter);

            var turn = writer.Call(typeof(Quaternion), "LookRotation", new[] { typeof(Vector3) }, null, ahead).result;
            // An anchor hangs under the bearer's avatar on every copy but their own, where the body itself is kept in place.
            var isBorne = writer.Both(IsRiding(writer, At), writer.Not(writer.Call(typeof(Transform), "IsChildOf", new[] { typeof(Transform) }, AnchorOf(writer), writer.Get(Root)).result));
            var place = PlaceSpot(writer, writer.Read(typeof(Transform), "position", AnchorOf(writer)), turn, PlaceOf(writer, SeenPlaces, Rides), Of(writer, BearerSizes, At), Of(writer, Sizes, At));
            var goal = writer.Choose(writer.Both(isMine, writer.IsMore(writer.Get(Mode), Carried)), writer.Get(FliesAt), writer.Choose(isBorne, Slid(writer, place), Position(writer, Bodies, At)));
            var isFar = writer.IsMore(away, Leap);
            var farSince = Of(writer, FarSince, At);
            var waits = writer.Both(isFar, writer.IsMore(LeapLasts, writer.Subtract(now, farSince)));
            var hurry = writer.Product(writer.Maths("Max", LeastHurry, writer.Over(away, HurryWithin)), StepSeconds(writer));
            var next = writer.Call(typeof(Vector3), "MoveTowards", new[] { typeof(Vector3), typeof(Vector3), typeof(float) }, null, here, writer.Choose(waits, here, target), hurry).result;
            var carries = writer.When(Mounts.IsTaken(writer, Of(writer, Seats, At)));
            // Level however the hand turns, and turned with it only while it is upright enough to tell.
            var level = writer.Call(typeof(Vector3), "ProjectOnPlane", new[] { typeof(Vector3), typeof(Vector3) }, null,
                Turned(writer, writer.Read(typeof(Rigidbody), "rotation", Of(writer, Bodies, At)), Vector3.forward), Vector3.up).result;
            writer.Flow(writer.InOrder(goes.ifTrue, Put(writer, UsedAt, At, now), writer.Set(SeatAhead, level), writer.Set(SeatGoal, goal), writer.Set(SeatSpot, Position(writer, SeatBodies, At)),
                writer.Set(SeatGap, writer.Length(writer.Less(target, here)))), carries.enter);
            var moved = writer.InOrder(carries.ifTrue, Put(writer, FarSince, At, writer.Choose(isFar, writer.Choose(writer.IsSame(farSince, 0f), now, farSince), 0f)), writer.Call(typeof(Rigidbody), "MovePosition", new[] { typeof(Vector3) }, seat, next));
            var isTurned = writer.When(writer.IsMore(writer.Length(ahead), LeastFlat));
            writer.Flow(moved, isTurned.enter);
            writer.InOrder(isTurned.ifTrue, writer.Call(typeof(Rigidbody), "MoveRotation", new[] { typeof(Quaternion) }, seat, turn));

            // With nobody on it there is nobody to throw.
            var transform = writer.Read(typeof(Component), "transform", seat);
            var upright = writer.Choose(isMine, Facing(writer), turn);
            writer.InOrder(carries.ifFalse, Homecoming.Place(writer, transform, seat, target, upright));
            var isOut = writer.When(writer.Both(IsOut(writer, SeatBodies), writer.IsMore(writer.Subtract(now, Of(writer, UsedAt, At)), ParksAfter)));
            writer.Flow(goes.ifFalse, isOut.enter);
            writer.InOrder(isOut.ifTrue, Homecoming.Place(writer, transform, seat, Of(writer, Parks, At), Quaternion.identity));
        }

        static ValueOutput Facing(GraphWriter writer) => writer.Call(typeof(Quaternion), "Euler", new[] { typeof(Vector3) }, null, writer.Scaled(Vector3.up, writer.Get(Yaw))).result;

        // Level, however far up or down they look.
        static ValueOutput LookYaw(GraphWriter writer) => writer.Read(typeof(Vector3), "y", writer.Read(typeof(Quaternion), "eulerAngles", writer.Add(new GetLocalUserState()).userRotation));

        static void KeepHold(GraphWriter writer, ControlOutput from, ValueOutput size, ValueOutput isOffered)
        {
            var holds = writer.When(writer.IsMore(Of(writer, Hands, At), 0f));
            writer.Flow(from, holds.enter);
            var mayHold = writer.When(writer.Both(isOffered, IsBigEnough(writer, size)));
            writer.Flow(holds.ifTrue, mayHold.enter);
            writer.InOrder(mayHold.ifFalse, Homecoming.LetGo(writer, GripOf(writer)));
            Beat(writer, writer.InOrder(mayHold.ifTrue, Put(writer, Swings, At, Smoothed(writer, Of(writer, Swings, At), writer.Read(typeof(Rigidbody), "linearVelocity", Of(writer, Bodies, At))))), Holds, Vector3.zero);
        }

        static ValueOutput GripOf(GraphWriter writer) => writer.Read(typeof(Component), "gameObject", Of(writer, Grips, At));

        // Bodies are owned by somebody at all times, also when the player they carried has left: their owner sends them home.
        static void KeepHouse(GraphWriter writer, ControlOutput from, ValueOutput isOffered)
        {
            var now = SoundGraphs.Now(writer);
            var isOurs = writer.When(writer.Both(Owns(writer, At), writer.Not(writer.IsSame(writer.Get(At), writer.Get(Mine)))));
            writer.Flow(from, isOurs.enter);
            var offered = writer.When(isOffered);
            writer.Flow(isOurs.ifTrue, offered.enter);

            var isAlone = writer.When(writer.Not(writer.Read(typeof(BSSeat), "IsOccupiedByOther", Of(writer, Seats, At))));
            writer.Flow(offered.ifTrue, isAlone.enter);
            writer.InOrder(isAlone.ifFalse, Put(writer, AloneSince, At, 0f));
            var isNew = writer.When(writer.IsSame(Of(writer, AloneSince, At), 0f));
            writer.Flow(isAlone.ifTrue, isNew.enter);
            writer.InOrder(isNew.ifTrue, Put(writer, AloneSince, At, now));
            var tooLong = writer.When(writer.IsMore(writer.Subtract(now, Of(writer, AloneSince, At)), AloneFor));
            writer.Flow(isNew.ifFalse, tooLong.enter);
            Free(writer, writer.InOrder(tooLong.ifTrue, Put(writer, AloneSince, At, 0f)), At);

            var isLeft = writer.When(writer.Both(writer.IsSame(Of(writer, Hands, At), 0f), writer.Both(writer.Not(Mounts.IsTaken(writer, Of(writer, Seats, At))), IsOut(writer, Bodies))));
            writer.Flow(writer.InOrder(offered.ifFalse, Put(writer, AloneSince, At, 0f)), isLeft.enter);
            PutBody(writer, isLeft.ifTrue, At, Of(writer, Parks, At), Quaternion.identity);
        }

        static ControlOutput PutBody(GraphWriter writer, ControlOutput from, string index, ValueOutput spot, object turn)
        {
            var body = Of(writer, Bodies, index);
            var placed = writer.InOrder(from, Homecoming.Place(writer, writer.Read(typeof(Component), "transform", body), body, spot, turn));
            // A fixed body has no speed to change, and the app warns about trying.
            var isLoose = writer.When(writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", body)));
            writer.Flow(placed, isLoose.enter);
            var stopped = writer.InOrder(isLoose.ifTrue, writer.Write(typeof(Rigidbody), "linearVelocity", body, Vector3.zero), writer.Write(typeof(Rigidbody), "angularVelocity", body, Vector3.zero));
            return Resting.Joined(writer, stopped, isLoose.ifFalse);
        }

        static void BeSmall(GraphWriter writer, ControlOutput from)
        {
            foreach (var (mode, step) in new (float, Action<GraphWriter, ControlOutput>)[] { (OnFoot, Claim), (Asks, AwaitBody), (Offers, Offer), (Carried, BeCarried), (Flies, Fly), (Lands, Land) })
            {
                var isIn = writer.When(IsIn(writer, mode));
                writer.Flow(from, isIn.enter);
                step(writer, isIn.ifTrue);
                from = isIn.ifFalse;
            }
        }

        // On their own feet, small for good and not about to change.
        static ValueOutput MayBeTaken(GraphWriter writer)
        {
            ValueOutput Is(string flag) => writer.GetFrom(writer.Get(Player), flag);
            var isSmall = writer.Both(writer.IsMore(SmallEnough, MySize(writer)), writer.Both(Unchanged(writer), writer.IsSame(Is(PlayerSize.Step), 0f)));
            var isBusy = writer.Either(writer.Either(Is(PlayerSize.Riding), Is(PlayerSize.Leaving)), writer.Either(writer.Get(Sits), IsStunned(writer)));
            return writer.Both(writer.Both(isSmall, writer.Not(isBusy)), writer.IsMore(SoundGraphs.Now(writer), writer.Get(SafeUntil)));
        }

        // Drawn anew at every try: two players who shrink together seldom draw the same.
        static void Claim(GraphWriter writer, ControlOutput from)
        {
            var now = SoundGraphs.Now(writer);
            var due = writer.When(writer.Both(MayBeTaken(writer), writer.IsMore(now, writer.Get(AsksAt))));
            writer.Flow(from, due.enter);
            var drawn = writer.InOrder(due.ifTrue, writer.Set(Mine, writer.Call(typeof(UnityEngine.Random), "Range", new[] { typeof(int), typeof(int) }, null, 0, CarryPeople.Slots).result),
                writer.Set(AsksAt, writer.Plus(now, AsksEvery)), writer.Set(GivesUpAt, writer.Plus(now, AnswersWithin)));
            var isFree = writer.When(writer.Not(IsUsed(writer)));
            writer.Flow(drawn, isFree.enter);
            writer.InOrder(isFree.ifTrue, writer.Set(Mode, Asks), TakeOver(writer));
            writer.InOrder(isFree.ifFalse, writer.Set(Mine, NoSlot));
        }

        static ValueOutput IsUsed(GraphWriter writer) => writer.Either(writer.IsMore(Of(writer, Sizes, Mine), 0f), Mounts.IsTaken(writer, Of(writer, Seats, Mine)));

        static ControlOutput StandDown(GraphWriter writer, ControlOutput from, float triesIn) => writer.InOrder(from, writer.Set(Mode, OnFoot), writer.Set(Mine, NoSlot),
            writer.Set(AsksAt, writer.Plus(SoundGraphs.Now(writer), triesIn)));

        static void AwaitBody(GraphWriter writer, ControlOutput from)
        {
            var now = SoundGraphs.Now(writer);
            var isLost = writer.When(writer.Either(IsUsed(writer), writer.Either(writer.Not(MayBeTaken(writer)), writer.IsMore(now, writer.Get(GivesUpAt)))));
            writer.Flow(from, isLost.enter);
            StandDown(writer, isLost.ifTrue, AsksEvery);
            var isOurs = writer.When(Owns(writer, Mine));
            writer.Flow(isLost.ifFalse, isOurs.enter);
            writer.InOrder(isOurs.ifTrue, writer.Set(Mode, Offers), writer.Set(LostAt, 0f), Put(writer, Sizes, Mine, MySize(writer)), Store(writer, Mine, MySize(writer)));
            AskAgain(writer, isOurs.ifFalse);
        }

        static void AskAgain(GraphWriter writer, ControlOutput from)
        {
            var now = SoundGraphs.Now(writer);
            var again = writer.When(writer.IsMore(now, writer.Get(AsksAt)));
            writer.Flow(from, again.enter);
            writer.InOrder(again.ifTrue, writer.Set(AsksAt, writer.Plus(now, AsksEvery)), TakeOver(writer));
        }

        // Walks about inside the body until a hand takes it: then its new owner says so (HearHolder), or it was somebody else's all along.
        static void Offer(GraphWriter writer, ControlOutput from)
        {
            var now = SoundGraphs.Now(writer);
            var stays = writer.When(writer.Both(MayBeTaken(writer), writer.IsMore(SameSize, writer.Maths("Abs", writer.Subtract(Of(writer, Sizes, Mine), MySize(writer))))));
            writer.Flow(from, stays.enter);
            StandDown(writer, Free(writer, stays.ifFalse, Mine), 0f);
            var isOurs = writer.When(Owns(writer, Mine));
            writer.Flow(stays.ifTrue, isOurs.enter);

            var head = writer.Add(new GetLocalUserState());
            PutBody(writer, writer.InOrder(isOurs.ifTrue, writer.Set(LostAt, 0f), writer.Set(Yaw, LookYaw(writer)), writer.Set(Clear, Down(writer, head.userPosition, writer.Times(MySize(writer), CarryPeople.UnderEyes)))),
                Mine, writer.Get(Clear), Facing(writer));

            var isNew = writer.When(writer.IsSame(writer.Get(LostAt), 0f));
            writer.Flow(isOurs.ifFalse, isNew.enter);
            writer.InOrder(isNew.ifTrue, writer.Set(LostAt, now));
            var tooLong = writer.When(writer.IsMore(writer.Subtract(now, writer.Get(LostAt)), TakenWithin));
            writer.Flow(isNew.ifFalse, tooLong.enter);
            StandDown(writer, tooLong.ifTrue, AsksEvery);
        }

        // Anyone can send a one-shot from a console, so a short or odd one is dropped rather than read.
        static void HearHolder(GraphWriter writer)
        {
            var heard = writer.Add(new OnOneShot());
            var isCall = writer.When(writer.Call(typeof(string), "StartsWith", new[] { typeof(string) }, heard.result, Call).result);
            writer.Flow(heard.trigger, isCall.enter);
            var isWhole = writer.When(writer.IsSame(writer.Read(typeof(string), "Length", heard.result), SpotAt + GunAim.SpotLength));
            writer.Flow(isCall.ifTrue, isWhole.enter);
            var slot = writer.Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, TimedGame.Number(writer, TimedGame.Part(writer, heard.result, Call.Length, 1))).result;
            var isSlot = writer.When(writer.IsMore((float)CarryPeople.Slots, slot));
            writer.Flow(isWhole.ifTrue, isSlot.enter);
            var kind = TimedGame.Part(writer, heard.result, KindAt, 1);
            var words = GunAim.Heard(writer, heard.result, SpotAt);
            // The rider's own answer first: how they come down depends on whether they rode.
            var parts = writer.Add(new Sequence { outputCount = 2 });
            writer.Flow(writer.InOrder(isSlot.ifTrue, writer.Set(Heard, slot)), parts.enter);
            HearBearer(writer, parts.multiOutputs[1], kind, words);
            var isMine = writer.When(writer.Both(writer.IsMore(writer.Get(Mode), Asks), writer.IsSame(writer.Get(Heard), writer.Get(Mine))));
            writer.Flow(parts.multiOutputs[0], isMine.enter);
            var isHeld = writer.When(writer.Either(writer.IsSame(kind, Holds), writer.IsSame(kind, Bearing)));
            writer.Flow(isMine.ifTrue, isHeld.enter);

            var now = SoundGraphs.Now(writer);
            var isNew = writer.When(IsIn(writer, Offers));
            writer.Flow(writer.InOrder(isHeld.ifTrue, writer.Set(BeatAt, now)), isNew.enter);
            // The seat faces as its rider does, or their view would be turned as they sit.
            var seat = Of(writer, SeatBodies, Mine);
            writer.InOrder(writer.InOrder(isNew.ifTrue, Homecoming.Place(writer, writer.Read(typeof(Component), "transform", seat), seat, writer.Get(Clear), Facing(writer))),
                writer.Set(Mode, Carried), writer.Set(HasSat, false), writer.Set(GivesUpAt, writer.Plus(now, SitsWithin)), writer.Call(typeof(BSSeat), "_Sit", Type.EmptyTypes, Of(writer, Seats, Mine)));

            var isDrop = writer.When(writer.Both(IsIn(writer, Carried), writer.IsSame(kind, Drops)));
            writer.Flow(isHeld.ifFalse, isDrop.enter);
            TakeOff(writer, writer.InOrder(isDrop.ifTrue, writer.Set(Speed, writer.Choose(IsRiding(writer, Mine), PushAside(writer), writer.Call(typeof(Vector3), "ClampMagnitude", new[] { typeof(Vector3), typeof(float) }, null, words, FastestThrow).result))));
        }

        // Away from the bearer's head.
        static ValueOutput Aside(GraphWriter writer) => Turned(writer, writer.Read(typeof(Rigidbody), "rotation", Of(writer, SeatBodies, Mine)),
            writer.Choose(writer.IsSame(Of(writer, Rides, Mine), (float)OnLeftShoulder), Vector3.left, Vector3.right));

        static ValueOutput PushAside(GraphWriter writer) => writer.Scaled(Aside(writer), SidePush);

        // Out of the hand, thrown or let down slowly. Nobody can catch them before they stand.
        static void TakeOff(GraphWriter writer, ControlOutput from)
        {
            var now = SoundGraphs.Now(writer);
            var here = Position(writer, SeatBodies, Mine);
            var gone = Free(writer, writer.InOrder(from, writer.Set(Mode, Flies), writer.Set(FliesFrom, writer.Get(Clear)), writer.Set(FliesAt, writer.Choose(HasRoom(writer, here), here, writer.Get(Clear))),
                writer.Set(FallsAtMost, writer.Choose(writer.IsMore(writer.Length(writer.Get(Speed)), SlowestThrow), FastestFall, GentleFall)), writer.Set(FliesUntil, writer.Plus(now, FliesFor))), Mine);
            writer.InOrder(gone, writer.Set(AsksAt, writer.Plus(now, AsksEvery)), TakeOver(writer));
        }

        // The ends of the capsule that this player fills when they stand, round the middle of the body.
        static (ValueOutput head, ValueOutput feet, ValueOutput radius) Standing(GraphWriter writer, ValueOutput middle)
        {
            var size = MySize(writer);
            return (writer.Sum(middle, writer.Scaled(Vector3.up, writer.Times(size, Head - BodyRadius))),
                Down(writer, middle, writer.Times(size, CarryPeople.FeetUnder - FeetClear - BodyRadius)), writer.Times(size, BodyRadius));
        }

        // Room to stand, and no wall between there and the last place that had it: a hand can reach through one.
        static ValueOutput HasRoom(GraphWriter writer, ValueOutput middle)
        {
            var (head, feet, radius) = Standing(writer, middle);
            var blocked = writer.Call(typeof(Physics), "CheckCapsule", new[] { typeof(Vector3), typeof(Vector3), typeof(float), typeof(int), typeof(QueryTriggerInteraction) }, null,
                head, feet, radius, Solid, QueryTriggerInteraction.Ignore).result;
            var walled = writer.Call(typeof(Physics), "Linecast", new[] { typeof(Vector3), typeof(Vector3), typeof(int), typeof(QueryTriggerInteraction) }, null,
                writer.Get(Clear), middle, Solid, QueryTriggerInteraction.Ignore).result;
            var isElsewhere = writer.IsMore(writer.Length(writer.Less(middle, writer.Get(Clear))), NewPlace);
            return writer.Both(writer.Not(blocked), writer.Either(isElsewhere, writer.Not(walled)));
        }

        static SetMember SetExit(GraphWriter writer, ValueOutput middle) => writer.Write(typeof(BSSeat), "ExitPosition", Of(writer, Seats, Mine),
            writer.Call(typeof(Transform), "InverseTransformPoint", new[] { typeof(Vector3) }, writer.Read(typeof(Component), "transform", Of(writer, Seats, Mine)),
                Down(writer, middle, writer.Times(MySize(writer), CarryPeople.FeetUnder))).result);

        static InvokeMember GetUp(GraphWriter writer) => writer.Call(typeof(BSSeat), "_Stand", Type.EmptyTypes, Of(writer, Seats, Mine));

        // Goes on while this player still sits there. A jump, a teleport and a stun all end here.
        static ControlOutput WhileSeated(GraphWriter writer, ControlOutput from, float safeFor)
        {
            var isHere = writer.When(writer.Get(SitsNow));
            writer.Flow(writer.InOrder(from, writer.Set(SitsNow, writer.Read(typeof(BSSeat), "IsOccupiedByLocalPlayer", Of(writer, Seats, Mine)))), isHere.enter);
            var isOut = writer.When(writer.Either(writer.Get(HasSat), writer.IsMore(SoundGraphs.Now(writer), writer.Get(GivesUpAt))));
            writer.Flow(isHere.ifFalse, isOut.enter);
            StandDown(writer, Free(writer, writer.InOrder(isOut.ifTrue, writer.Set(SafeUntil, writer.Plus(SoundGraphs.Now(writer), safeFor))), Mine), 0f);
            return writer.InOrder(isHere.ifTrue, writer.Set(HasSat, true));
        }

        static void BeCarried(GraphWriter writer, ControlOutput from)
        {
            var here = Position(writer, SeatBodies, Mine);
            var fits = writer.When(HasRoom(writer, here));
            writer.Flow(WhileSeated(writer, from, SafeAfterJump), fits.enter);
            var known = Resting.Joined(writer, writer.InOrder(fits.ifTrue, writer.Set(Clear, here)), fits.ifFalse);
            // A struck or resized player has to stand before anything else can take hold of them.
            var mustStand = writer.When(writer.Either(IsStunned(writer), writer.Not(Unchanged(writer))));
            var beside = writer.Sum(here, writer.Scaled(Aside(writer), writer.Plus(writer.Times(Of(writer, BearerSizes, Mine), BesideBearer), BesideAtLeast)));
            var exit = writer.Choose(writer.Both(IsRiding(writer, Mine), HasRoom(writer, writer.Get(Beside))), writer.Get(Beside), writer.Get(Clear));
            writer.Flow(writer.InOrder(known, writer.Set(Beside, beside), SetExit(writer, exit)), mustStand.enter);
            writer.InOrder(mustStand.ifTrue, GetUp(writer));
            var isForgotten = writer.When(writer.IsMore(writer.Subtract(SoundGraphs.Now(writer), writer.Get(BeatAt)), SilentFor));
            writer.Flow(mustStand.ifFalse, isForgotten.enter);
            TakeOff(writer, writer.InOrder(isForgotten.ifTrue, writer.Set(Speed, writer.Choose(IsRiding(writer, Mine), PushAside(writer), Vector3.zero))));
        }

        // The standing body is swept along, so wherever the flight ends there is room to stand.
        static void Fly(GraphWriter writer, ControlOutput from)
        {
            var now = SoundGraphs.Now(writer);
            var steps = writer.Add(new Sequence { outputCount = 2 });
            writer.Flow(WhileSeated(writer, from, SafeAfterJump), steps.enter);
            var isOurs = writer.When(Owns(writer, Mine));
            writer.Flow(steps.multiOutputs[0], isOurs.enter);
            AskAgain(writer, isOurs.ifFalse);
            PutBody(writer, isOurs.ifTrue, Mine, writer.Get(FliesAt), Facing(writer));

            var speed = writer.Get(Speed);
            var falls = writer.Maths("Max", writer.Subtract(Height(writer, speed), writer.Times(StepSeconds(writer), Gravity)), writer.Times(writer.Get(FallsAtMost), -1f));
            var sideways = writer.Call(typeof(Vector3), "ProjectOnPlane", new[] { typeof(Vector3), typeof(Vector3) }, null, speed, Vector3.up).result;
            var (sweep, hit) = Sweep(writer);
            var meets = writer.When(sweep.result);
            writer.Flow(writer.InOrder(steps.multiOutputs[1], writer.Set(Speed, writer.Sum(sideways, writer.Scaled(Vector3.up, falls))), sweep), meets.enter);
            var goesOn = writer.InOrder(meets.ifFalse, writer.Set(FliesAt, writer.Sum(writer.Get(FliesAt), writer.Scaled(speed, StepSeconds(writer)))));
            var reached = writer.Maths("Max", writer.Subtract(writer.Read(typeof(RaycastHit), "distance", hit), OffSurface), 0f);
            var normal = writer.Read(typeof(RaycastHit), "normal", hit);
            var isFloor = writer.When(writer.IsMore(Height(writer, normal), FloorFacesUp));
            writer.Flow(writer.InOrder(meets.ifTrue, writer.Set(FliesAt, writer.Sum(writer.Get(FliesAt), writer.Scaled(writer.Read(typeof(Vector3), "normalized", speed), reached)))), isFloor.enter);
            var bounced = writer.InOrder(isFloor.ifFalse, writer.Set(Speed, writer.Scaled(writer.Call(typeof(Vector3), "Reflect", new[] { typeof(Vector3), typeof(Vector3) }, null, speed, normal).result, Bounce)));

            var isLost = writer.When(writer.Either(writer.IsMore(now, writer.Get(FliesUntil)), writer.IsMore(UnderLand, Height(writer, writer.Get(FliesAt)))));
            writer.Flow(Resting.Joined(writer, goesOn, bounced), isLost.enter);
            var broughtBack = writer.InOrder(isLost.ifTrue, writer.Set(FliesAt, writer.Get(FliesFrom)));
            var isOver = writer.When(writer.Either(writer.GetFrom(writer.Get(Water), Swimming.Wet), writer.Either(IsStunned(writer), writer.Not(Unchanged(writer)))));
            writer.Flow(isLost.ifFalse, isOver.enter);
            writer.InOrder(Resting.Joined(writer, isFloor.ifTrue, broughtBack, isOver.ifTrue), writer.Set(Mode, Lands), SetExit(writer, writer.Get(FliesAt)), GetUp(writer));
        }

        static (InvokeMember sweep, ValueOutput hit) Sweep(GraphWriter writer)
        {
            var (head, feet, radius) = Standing(writer, writer.Get(FliesAt));
            var sweep = writer.Add(new InvokeMember(new Member(typeof(Physics), "CapsuleCast",
                new[] { typeof(Vector3), typeof(Vector3), typeof(float), typeof(Vector3), typeof(RaycastHit).MakeByRefType(), typeof(float), typeof(int), typeof(QueryTriggerInteraction) })));
            const int hitAt = 4;
            var reach = writer.Plus(writer.Product(writer.Length(writer.Get(Speed)), StepSeconds(writer)), OffSurface);
            var values = new object[] { head, feet, radius, writer.Read(typeof(Vector3), "normalized", writer.Get(Speed)), null, reach, Solid, QueryTriggerInteraction.Ignore };
            for (var index = 0; index < values.Length; index++) if (index != hitAt) writer.Feed(values[index], sweep.inputParameters[index]);
            return (sweep, sweep.outputParameters[hitAt]);
        }

        static void Land(GraphWriter writer, ControlOutput from) =>
            writer.InOrder(WhileSeated(writer, from, SafeAfterLanding), SetExit(writer, writer.Get(FliesAt)), GetUp(writer));
    }
}
