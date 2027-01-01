using System;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // The Latchkey's graphs. Where each doorway stands and whose turn is next live in space state, so whoever joins later finds them.
    // A shot is also told to everyone as "latchkey", the doorway's number, 1 if it took hold, and how far it went (10000 and its
    // centimetres): the flash and the sounds, which belong to that moment alone.
    static class LatchkeyGraphs
    {
        public const string Keys = "try.latchkey.", Nowhere = "-", First = "1", Second = "2", SwapMessage = "Latchkey:swap";
        const string Call = "latchkey";
        internal const string GunSound = "gunSound", HitSound = "hitSound";
        internal static readonly WorldSound Fire = WorldSound.GrappleFire, Opens = WorldSound.SpeedPad, Refused = WorldSound.LaserTrip, Swap = WorldSound.TorchClick;
        const int CallLength = 8, PlaceDigits = GunAim.PlaceDigits, PlaceLength = 4 * PlaceDigits + 1;
        internal const float Reach = 40f, ShotSeconds = 0.6f, BeamSeconds = 0.35f;
        internal const float TriggerTravel = 0.004f;
        const float BeamThickness = 0.022f, GrowSeconds = 0.3f, Flattest = 0.001f;
        // The line's mark asks this often whether a doorway fits, as each answer takes a dozen rays.
        const float ChecksEvery = 0.2f, ClearOfDoorways = 3f, MarkOut = 0.02f;
        internal const string Outline = "outline", Fires = "fires", Clears = "clears", CheckAt = "checkAt";
        // A wall may lean this much off upright (the height of its normal), and the wall behind the rim and the floor may be this uneven.
        const float Lean = 0.03f, Level = 0.995f, Uneven = 0.025f, FloorReach = 5f, StepOut = 0.6f, WallReach = 1.2f;
        const float FloorAcross = 0.8f;
        // Which way a doorway lies, as the last digit of its state.
        internal const string Caster = "caster";
        internal const string OnWall = "0", OnFloor = "1", OnCeiling = "2";
        internal const string Kind = "kind";
        // A flat doorway's upper edge points this way, on floor and ceiling alike, so a fall between them doesn't turn the view.
        internal static readonly Vector3 FlatRise = Vector3.forward;
        // How far a flat doorway's film lies out of its floor, enough for the film's own mesh to clear it.
        internal const float FloorFilm = 0.06f;
        // A flat doorway is moved onto the middle of the other one when it is shot this near its line, and to the nearest free place of a ceiling within this.
        const float LinesUpWithin = 1.5f, CeilingSnaps = 3.5f;
        // The body hangs this far down a floor before the head is through, so the floor has to be no thinner.
        const float ThinnestFloor = 0.45f, UnderFloor = 1f;
        // The one point of the flat rim that a wall's doorway has in the ground.
        static readonly Vector2 LowRim = new Vector2(0f, -0.1f);
        // Just outside the frame, all round it: the wall has to reach this far.
        static readonly Vector2[] Rim = { new Vector2(-0.9f, 0.2f), new Vector2(0.9f, 0.2f), new Vector2(-1.25f, 1.09f), new Vector2(1.25f, 1.09f), new Vector2(-0.9f, 2f), new Vector2(0.9f, 2f), new Vector2(0f, 2.3f) };
        // What has to be free: the frame and room for a player to walk out.
        static readonly Vector3 RoomMiddle = new Vector3(0f, 1.19f, 0.54f), RoomHalf = new Vector3(1.24f, 1.14f, 0.49f);
        internal const string NearestLive = "nearestLive", OtherLive = "otherLive";
        const float StaysLiveBy = 1.1f, StaysNearestBy = 1f, LooksForSeatWithin = 3f;
        // The doorways' graphs run while the player's head is this near one, far enough that a sprint or a fall can't outrun their next look.
        internal const float RunsWithin = 14f;
        // Free all round a flat doorway, and as high as a player who stands on it or drops out of it.
        static readonly Vector3 FlatRoomMiddle = new Vector3(0f, LatchkeyDoorways.Middle, 1.55f), FlatRoomHalf = new Vector3(1.24f, 1.24f, 1.5f);
        internal const int WallLayer = 14;

        public static ScriptGraphAsset Gun()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/LatchkeyGun.asset");
            var whileHeld = Hold(writer);
            var check = Shoot(writer);
            HearShot(writer);
            HearTurn(writer);
            var since = writer.Subtract(Now(writer), writer.Get("firedAt"));
            var fading = Resting.FramesWhile(writer, PhaserGraphs.Fades, writer.IsMore(BeamSeconds * 2f, since));
            Preview(writer, whileHeld, check);
            var share = writer.Maths("Clamp01", writer.Subtract(1f, writer.Over(since, BeamSeconds)));
            var isLit = writer.IsMore(share, 0f);
            writer.InOrder(writer.InOrder(fading, GunAim.Stretch(writer, writer.Get("beam"), writer.Get(GunAim.End), BeamThickness, share)),
                writer.Write(typeof(Renderer), "enabled", writer.Get("beamOne"), writer.Both(isLit, writer.IsSame(writer.Get("shown"), First))),
                writer.Write(typeof(Renderer), "enabled", writer.Get("beamTwo"), writer.Both(isLit, writer.IsSame(writer.Get("shown"), Second))),
                writer.Write(typeof(Transform), "localPosition", writer.Get("trigger"), writer.Scaled(Vector3.back * TriggerTravel, share)));
            return writer.Save();
        }

        // Which hand holds it, and the buttons that swap the turn.
        static ControlOutput Hold(GraphWriter writer)
        {
            foreach (var grip in new[] { PhaserGun.HeadsetGrip, PhaserGun.FlatScreenGrip })
            {
                var grabbed = writer.Add(new OnGrab());
                writer.Feed(writer.Get(grip), grabbed.banterHeldEvents);
                HitSounds.PickUp(writer, writer.InOrder(grabbed.trigger, writer.Set("held", true), writer.Set("isLeft", grabbed.isLeft), Resting.Begin(writer, GunSwap.Holds)));
                var released = writer.Add(new OnRelease());
                writer.Feed(writer.Get(grip), released.banterHeldEvents);
                // Passing it from hand to hand grabs before it lets go.
                var last = writer.When(writer.IsSame(released.isLeft, writer.Get("isLeft")));
                writer.Flow(GunSwap.GivesBack(writer, released), last.enter);
                writer.InOrder(last.ifTrue, writer.Set("held", false), writer.Write(typeof(Renderer), "enabled", writer.Get(Outline), false));
            }
            var whileHeld = GunSwap.KeepsButtons(writer);
            var pressed = writer.Add(new OnControllerButtonPressed());
            var ours = writer.When(GunSwap.IsPressed(writer, pressed));
            writer.Flow(pressed.trigger, ours.enter);
            var key = writer.Add(new OnJsReturnValue());
            key.id.SetDefaultValue(SwapMessage);
            var held = writer.When(writer.Get("held"));
            writer.Flow(key.trigger, held.enter);
            var swap = writer.Set("next", Other(writer));
            writer.Flow(ours.ifTrue, swap.assign);
            writer.Flow(held.ifTrue, swap.assign);
            Sound(writer, writer.InOrder(swap.assigned, TimedGame.Store(writer, "next", writer.Get("next"))), GunSound, Swap);
            return whileHeld;
        }

        internal static string LookOf(int doorway) => "look" + LatchkeyDoorways.Names[doorway];

        static ValueOutput Other(GraphWriter writer) => writer.Choose(writer.IsSame(writer.Get("next"), First), Second, First);

        // The shot, and the way into its check of whether a doorway fits, which the aiming line's mark asks too.
        static ControlInput Shoot(GraphWriter writer)
        {
            var ready = writer.When(writer.IsMore(Now(writer), writer.Get("readyAt")));
            foreach (var grip in new[] { PhaserGun.HeadsetGrip, PhaserGun.FlatScreenGrip })
            {
                var pulled = writer.Add(new OnGunTrigger());
                writer.Feed(writer.Get(grip), pulled.banterHeldEvents);
                writer.Flow(pulled.trigger, ready.enter);
            }
            var (from, along) = GunAim.Sight(writer, writer.Get(GunAim.On));
            // Neither the doorway being moved nor the gun, held low over a floor, stands in the way.
            var stays = writer.Not(writer.Get(Clears));
            Unit Notice(object isOn) => writer.Write(typeof(Rigidbody), "detectCollisions", writer.Get("body"), isOn);
            ValueOutput Moving(string part) => writer.Choose(writer.IsSame(writer.Get("next"), First), writer.Get(part + "One"), writer.Get(part + "Two"));
            var lookPast = Switch(writer, Moving("solids"), stays);
            var putBack = Switch(writer, Moving("solids"), true);
            var putBackstop = Switch(writer, Moving("backstop"), true);
            writer.Flow(putBack.exit, putBackstop.enter);

            var solid = GunAim.Solid(writer, from, along, Reach);
            var wall = solid.ray;
            var check = writer.Set("good", false);
            writer.Flow(writer.InOrder(ready.ifTrue, writer.Set("readyAt", writer.Plus(Now(writer), ShotSeconds)), writer.Set("shown", writer.Get("next")), writer.Set(Fires, true), writer.Set(Clears, true)), check.assign);
            writer.Flow(writer.InOrder(check.assigned, writer.Set("reach", Reach), lookPast, Switch(writer, Moving("backstop"), stays), Notice(stays)), solid.enter);
            writer.Flow(solid.open, putBack.enter);
            var normal = writer.Read(typeof(RaycastHit), "normal", wall.outputParameters[2]);
            var flat = writer.Add(new NullCheck());
            writer.Feed(writer.Read(typeof(Collider), "attachedRigidbody", writer.Read(typeof(RaycastHit), "collider", wall.outputParameters[2])), flat.input);
            var height = writer.Read(typeof(Vector3), "y", normal);
            var isFloor = writer.IsMore(height, 0f);
            writer.Flow(writer.InOrder(solid.met, writer.Set("reach", writer.Read(typeof(RaycastHit), "distance", wall.outputParameters[2])),
                writer.Set("spot", writer.Read(typeof(RaycastHit), "point", wall.outputParameters[2]))), flat.enter);
            // Anything with a body of its own can be carried or driven off.
            writer.Flow(flat.ifNotNull, putBack.enter);
            var upright = writer.When(writer.IsMore(Lean, writer.Maths("Abs", height)));
            writer.Flow(flat.ifNull, upright.enter);
            var onWall = writer.InOrder(upright.ifTrue, writer.Set(Kind, OnWall), writer.Set("rise", Vector3.up), writer.Set("out", writer.Read(typeof(Vector3), "normalized", Flat(writer, normal))));
            // Only what the player's own body is let through at a doorway: LatchkeyWay.
            var layer = writer.Read(typeof(GameObject), "layer", writer.Read(typeof(Component), "gameObject", writer.Read(typeof(RaycastHit), "collider", wall.outputParameters[2])));
            var level = writer.When(writer.Both(writer.IsMore(writer.Maths("Abs", height), Level), writer.IsSame(layer, writer.Choose(isFloor, 0, WallLayer))));
            writer.Flow(upright.ifFalse, level.enter);
            writer.Flow(level.ifFalse, putBack.enter);
            var onFlat = writer.InOrder(level.ifTrue, writer.Set(Kind, writer.Choose(isFloor, OnFloor, OnCeiling)), writer.Set("rise", FlatRise), writer.Set("out", writer.Choose(isFloor, Vector3.up, Vector3.down)));

            var next = Resting.Joined(writer, Floor(writer, onWall, putBack.enter), LieFlat(writer, onFlat, putBack.enter));
            foreach (var spot in Rim) next = Behind(writer, next, spot, putBack.enter);
            var isUpright = writer.IsSame(writer.Get(Kind), OnWall);
            ValueOutput Room(Vector3 upwards, Vector3 lying) => writer.Choose(isUpright, upwards, lying);
            var middle = writer.Sum(writer.Get("foot"), writer.Scaled(writer.Get("out"), writer.Choose(isUpright, RoomMiddle.z, FlatRoomMiddle.z)), writer.Scaled(writer.Get("rise"), writer.Choose(isUpright, RoomMiddle.y, FlatRoomMiddle.y)));
            var room = writer.Call(typeof(Physics), "CheckBox", new[] { typeof(Vector3), typeof(Vector3), typeof(Quaternion), typeof(int), typeof(QueryTriggerInteraction) }, null,
                middle, Room(RoomHalf, FlatRoomHalf), Facing(writer), PhaserGraphs.Solid, QueryTriggerInteraction.Ignore);
            writer.Flow(next, room.enter);
            var free = writer.When(writer.Not(room.result));
            writer.Flow(room.exit, free.enter);
            writer.Flow(free.ifFalse, putBack.enter);
            writer.Flow(writer.InOrder(free.ifTrue, writer.Set("good", true)), putBack.enter);

            var took = writer.When(writer.Get("good"));
            var fires = writer.When(writer.Get(Fires));
            writer.Flow(writer.InOrder(putBackstop.exit, Notice(true)), fires.enter);
            Outlined(writer, fires.ifFalse);
            writer.Flow(writer.InOrder(fires.ifTrue, writer.Set(GunAim.End, GunAim.Reached(writer, from, along, writer.Get("reach")))), took.enter);
            var tell = Tell(writer);
            var key = writer.Choose(writer.IsSame(writer.Get("next"), First), "one", "two");
            writer.Flow(writer.InOrder(took.ifTrue, TimedGame.Store(writer, key, Place(writer)), writer.Set("next", Other(writer)), TimedGame.Store(writer, "next", writer.Get("next"))), tell.inputTrigger);
            writer.Flow(took.ifFalse, tell.inputTrigger);
            Show(writer, tell.outputTrigger);
            return check.assign;
        }

        static void Preview(GraphWriter writer, ControlOutput frame, ControlInput check)
        {
            var due = writer.When(writer.IsMore(Now(writer), writer.Get(CheckAt)));
            writer.Flow(frame, due.enter);
            var head = writer.Add(new GetLocalUserState()).userPosition;
            ValueOutput IsClear(string name) => writer.IsMore(Off(writer, head, MiddleOf(writer, writer.Get("doorway" + name))), ClearOfDoorways);
            // Switching solids off and on around a player who is walking through them would catch them there, so close by it looks without.
            writer.Flow(writer.InOrder(due.ifTrue, writer.Set(CheckAt, writer.Plus(Now(writer), ChecksEvery)), writer.Set(Fires, false),
                writer.Set(Clears, writer.Both(IsClear(LatchkeyDoorways.Names[0]), IsClear(LatchkeyDoorways.Names[1])))), check);
        }

        // Stands where the doorway would; where none fits, the aiming line ends in its cross instead.
        static void Outlined(GraphWriter writer, ControlOutput from)
        {
            var outline = writer.Get(Outline);
            var middle = writer.Sum(writer.Get("foot"), writer.Scaled(writer.Get("rise"), LatchkeyDoorways.Middle), writer.Scaled(writer.Get("out"), MarkOut));
            var fits = writer.When(writer.Get("good"));
            writer.Flow(writer.InOrder(from, writer.Set(GunAim.Markless, writer.Get("good"), writer.Get(GunAim.On)),
                writer.Write(typeof(Renderer), "enabled", outline, writer.Both(writer.Both(writer.Get("held"), writer.Not(writer.Get(GunAim.Teleports, writer.Get(GunAim.On)))), writer.Get("good")))), fits.enter);
            // It shows the doorway's real size, however big its holder sees the gun.
            var outlineAt = writer.Read(typeof(Component), "transform", outline);
            var held = writer.Read(typeof(Vector3), "x", writer.Read(typeof(Transform), "lossyScale", writer.Read(typeof(Transform), "parent", outlineAt)));
            writer.InOrder(fits.ifTrue, GunAim.Put(writer, outlineAt, middle, Facing(writer)), writer.Write(typeof(Transform), "localScale", outlineAt, writer.Scaled(Vector3.one, writer.Over(1f, held))));
        }

        // Level ground across the whole doorway. Leaves the middle of the doorway's foot in "foot".
        static ControlOutput Floor(GraphWriter writer, ControlOutput from, ControlInput refuse)
        {
            var before = writer.Sum(writer.Get("spot"), writer.Scaled(writer.Get("out"), StepOut));
            var middle = writer.RayDown(before, FloorReach, PhaserGraphs.Solid);
            var next = Accept(writer, from, middle, writer.IsMore(writer.Read(typeof(Vector3), "y", writer.Read(typeof(RaycastHit), "normal", middle.outputParameters[2])), Level), refuse);
            next = writer.InOrder(next, writer.Set("down", writer.Read(typeof(RaycastHit), "distance", middle.outputParameters[2])),
                writer.Set("foot", writer.Sum(writer.Get("spot"), writer.Scaled(Vector3.down, writer.Read(typeof(RaycastHit), "distance", middle.outputParameters[2])))));
            foreach (var hand in new[] { -1f, 1f })
            {
                var side = writer.RayDown(writer.Sum(before, writer.Scaled(Side(writer), hand * FloorAcross)), FloorReach, PhaserGraphs.Solid);
                next = Accept(writer, next, side, IsNear(writer, side, writer.Get("down")), refuse);
            }
            return next;
        }

        // Moves "spot" to where the doorway can lie and leaves the lowest point of its circle in "foot".
        static ControlOutput LieFlat(GraphWriter writer, ControlOutput from, ControlInput refuse)
        {
            var other = writer.Choose(writer.IsSame(writer.Get("next"), First), writer.Get("doorwayTwo"), writer.Get("doorwayOne"));
            var across = writer.Less(MiddleOf(writer, other), writer.Get("spot"));
            var aside = writer.Less(across, writer.Scaled(Vector3.up, writer.Read(typeof(Vector3), "y", across)));
            var isOtherFlat = writer.IsMore(writer.Maths("Abs", writer.Read(typeof(Vector3), "y", writer.Read(typeof(Transform), "forward", other))), Level);
            var linesUp = writer.When(writer.Both(isOtherFlat, writer.IsMore(LinesUpWithin, writer.Length(aside))));
            writer.Flow(from, linesUp.enter);
            var aimed = Resting.Joined(writer, writer.InOrder(linesUp.ifTrue, writer.Set("spot", writer.Sum(writer.Get("spot"), aside))), linesUp.ifFalse);
            var isCeiling = writer.When(writer.IsSame(writer.Get(Kind), OnCeiling));
            writer.Flow(aimed, isCeiling.enter);
            var placed = Resting.Joined(writer, isCeiling.ifFalse, FindCeilingPlace(writer, isCeiling.ifTrue, refuse));
            var foot = writer.Less(writer.Get("spot"), writer.Scaled(writer.Get("rise"), LatchkeyDoorways.Middle));
            var next = Behind(writer, writer.InOrder(placed, writer.Set("foot", foot)), LowRim, refuse);
            // From below, back up: whatever is thinner than the reach shows its underside.
            var under = writer.Ray(writer.Less(writer.Get("spot"), writer.Scaled(writer.Get("out"), UnderFloor)), writer.Get("out"), UnderFloor, PhaserGraphs.Solid);
            writer.Flow(next, under.enter);
            var isThin = writer.When(writer.Both(under.result, writer.IsMore(writer.Read(typeof(RaycastHit), "distance", under.outputParameters[2]), UnderFloor - ThinnestFloor)));
            writer.Flow(under.exit, isThin.enter);
            writer.Flow(isThin.ifTrue, refuse);
            return isThin.ifFalse;
        }

        // Trusses, lamps and ducts have no solids of their own, so LatchkeyCeilings lays out beforehand where a doorway fits between them.
        static ControlOutput FindCeilingPlace(GraphWriter writer, ControlOutput from, ControlInput refuse)
        {
            var search = writer.Call(typeof(Physics), "OverlapSphere", new[] { typeof(Vector3), typeof(float), typeof(int), typeof(QueryTriggerInteraction) }, null,
                writer.Get("spot"), CeilingSnaps, 1 << LatchkeyCeilings.PlacesLayer, QueryTriggerInteraction.Collide);
            var each = writer.Add(new ForEach());
            writer.Feed(search.result, each.collection);
            writer.Flow(writer.InOrder(from, writer.Set("nearestPlace", CeilingSnaps), writer.Set("foot", writer.Get("spot")), search), each.enter);
            var isPlace = writer.When(writer.IsSame(writer.Read(typeof(Transform), "parent", writer.Read(typeof(Component), "transform", each.currentItem)), writer.Get("places")));
            writer.Flow(each.body, isPlace.enter);
            var closest = writer.Call(typeof(Collider), "ClosestPoint", new[] { typeof(Vector3) }, each.currentItem, writer.Get("spot")).result;
            var away = Off(writer, closest, writer.Get("spot"));
            var isNearer = writer.When(writer.IsMore(writer.Get("nearestPlace"), away));
            writer.Flow(isPlace.ifTrue, isNearer.enter);
            // Kept apart from "spot" until all are looked at, as each is measured from there.
            writer.InOrder(isNearer.ifTrue, writer.Set("nearestPlace", away), writer.Set("foot", closest));
            var isFound = writer.When(writer.IsMore(CeilingSnaps, writer.Get("nearestPlace")));
            writer.Flow(each.exit, isFound.enter);
            writer.Flow(isFound.ifFalse, refuse);
            var place = writer.Get("foot");
            var level = writer.Scaled(Vector3.up, writer.Subtract(writer.Read(typeof(Vector3), "y", writer.Get("spot")), writer.Read(typeof(Vector3), "y", place)));
            return writer.InOrder(isFound.ifTrue, writer.Set("spot", writer.Sum(place, level)));
        }

        internal static ValueOutput MiddleOf(GraphWriter writer, ValueOutput doorway) =>
            writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(Vector3) }, doorway, Vector3.up * LatchkeyDoorways.Middle).result;

        static ControlOutput Behind(GraphWriter writer, ControlOutput from, Vector2 spot, ControlInput refuse)
        {
            var ray = writer.Ray(From(writer, StepOut, spot.x, spot.y), writer.Scaled(writer.Get("out"), -1f), WallReach, PhaserGraphs.Solid);
            return Accept(writer, from, ray, IsNear(writer, ray, StepOut), refuse);
        }

        static ControlOutput Accept(GraphWriter writer, ControlOutput from, InvokeMember ray, ValueOutput condition, ControlInput refuse)
        {
            var hit = writer.When(ray.result);
            var isRight = writer.When(condition);
            writer.Flow(from, ray.enter);
            writer.Flow(ray.exit, hit.enter);
            writer.Flow(hit.ifTrue, isRight.enter);
            writer.Flow(hit.ifFalse, refuse);
            writer.Flow(isRight.ifFalse, refuse);
            return isRight.ifTrue;
        }

        static ValueOutput IsNear(GraphWriter writer, InvokeMember ray, object distance) =>
            writer.IsMore(Uneven, writer.Maths("Abs", writer.Subtract(writer.Read(typeof(RaycastHit), "distance", ray.outputParameters[2]), distance)));

        // A spot measured from the doorway's foot: out of the wall, along it and up.
        static ValueOutput From(GraphWriter writer, float outward, float across, float up) =>
            writer.Sum(writer.Get("foot"), writer.Scaled(writer.Get("out"), outward), writer.Scaled(Side(writer), across), writer.Scaled(writer.Get("rise"), up));

        static ValueOutput Side(GraphWriter writer) => writer.Call(typeof(Vector3), "Cross", new[] { typeof(Vector3), typeof(Vector3) }, null, writer.Get("rise"), writer.Get("out")).result;

        static ValueOutput Flat(GraphWriter writer, ValueOutput vector) => writer.Less(vector, writer.Scaled(Vector3.up, writer.Read(typeof(Vector3), "y", vector)));

        static ValueOutput Facing(GraphWriter writer) => writer.Call(typeof(Quaternion), "LookRotation", new[] { typeof(Vector3), typeof(Vector3) }, null, writer.Get("out"), writer.Get("rise")).result;

        static InvokeMember Switch(GraphWriter writer, object thing, object isOn) => writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, thing, isOn);

        static ValueOutput Place(GraphWriter writer)
        {
            var foot = writer.Get("foot");
            var turn = writer.Choose(writer.IsSame(writer.Get(Kind), OnWall), writer.Read(typeof(Vector3), "y", writer.Read(typeof(Quaternion), "eulerAngles", Facing(writer))), 0f);
            var place = TimedGame.Joined(writer, TimedGame.Joined(writer, Digits(writer, writer.Read(typeof(Vector3), "x", foot)), Digits(writer, writer.Read(typeof(Vector3), "y", foot))),
                TimedGame.Joined(writer, Digits(writer, writer.Read(typeof(Vector3), "z", foot)), Digits(writer, turn)));
            return TimedGame.Joined(writer, place, writer.Get(Kind));
        }

        static ValueOutput Digits(GraphWriter writer, ValueOutput number) => GunAim.Digits(writer, number);

        static SendOneShot Tell(GraphWriter writer)
        {
            var tell = writer.Add(new SendOneShot());
            var which = TimedGame.Joined(writer, Call, writer.Get("shown"));
            writer.Feed(TimedGame.Joined(writer, which, TimedGame.Joined(writer, writer.Choose(writer.Get("good"), "1", "0"), GunAim.Told(writer, writer.Get(GunAim.End)))), tell.data);
            return tell;
        }

        // Anyone can send a one-shot from a console, so one of another length is dropped.
        static void HearShot(GraphWriter writer)
        {
            var heard = writer.Add(new OnOneShot());
            var ours = writer.When(writer.Call(typeof(string), "StartsWith", new[] { typeof(string) }, heard.result, Call).result);
            var whole = writer.When(writer.IsSame(writer.Read(typeof(string), "Length", heard.result), CallLength + 2 + GunAim.SpotLength));
            writer.Flow(heard.trigger, ours.enter);
            writer.Flow(ours.ifTrue, whole.enter);
            Show(writer, writer.InOrder(whole.ifTrue, writer.Set(GunAim.End, GunAim.Heard(writer, heard.result, CallLength + 2)),
                writer.Set("shown", TimedGame.Part(writer, heard.result, CallLength, 1)),
                writer.Set("good", writer.IsSame(TimedGame.Part(writer, heard.result, CallLength + 1, 1), "1"))));
        }

        static void Show(GraphWriter writer, ControlOutput from)
        {
            var burst = writer.Choose(writer.Get("good"), writer.Choose(writer.IsSame(writer.Get("shown"), First), writer.Get("burstOne"), writer.Get("burstTwo")), writer.Get("fizzle"));
            var shown = writer.InOrder(from, writer.Set("firedAt", Now(writer)), Resting.Begin(writer, PhaserGraphs.Fades), writer.Write(typeof(Transform), "position", writer.Get("hit"), writer.Get(GunAim.End)),
                writer.Call(typeof(ParticleSystem), "Play", Type.EmptyTypes, burst));
            var took = writer.When(writer.Get("good"));
            writer.Flow(Sound(writer, shown, GunSound, Fire), took.enter);
            Sound(writer, took.ifTrue, HitSound, Opens);
            Sound(writer, took.ifFalse, GunSound, Refused);
        }

        static ControlOutput Sound(GraphWriter writer, ControlOutput from, string source, WorldSound sound) => SoundGraphs.Play(writer, from, source, sound.Name, sound.Volume);

        static void HearTurn(GraphWriter writer)
        {
            var (from, value) = TimedGame.Changed(writer, "next");
            var isSecond = writer.IsSame(value, Second);
            writer.InOrder(from, writer.Set("next", writer.Choose(isSecond, Second, First)), Switch(writer, writer.Get("lampOne"), writer.Not(isSecond)), Switch(writer, writer.Get("lampTwo"), isSecond),
                Paint("line"), Paint("cross"), Paint(Outline));

            Unit Paint(string part) => writer.Write(typeof(Renderer), "sharedMaterial", writer.Get(part), writer.Choose(isSecond, writer.Get(LookOf(1)), writer.Get(LookOf(0))));
        }

        // Every copy stands its own two doorways where space state says, grows them up from the floor and links them once both are up.
        public static ScriptGraphAsset Doorways()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/LatchkeyDoorways.asset");
            foreach (var name in LatchkeyDoorways.Names) Stand(writer, name);
            var steps = writer.Add(new Sequence { outputCount = 4 });
            var head = writer.Add(new GetLocalUserState()).userPosition;
            writer.Flow(Resting.Frames(writer, 0f, writer.Either(IsAwake(LatchkeyDoorways.Names[0]), IsAwake(LatchkeyDoorways.Names[1]))), steps.enter);
            for (var index = 0; index < LatchkeyDoorways.Names.Length; index++) Grow(writer, steps.multiOutputs[index], LatchkeyDoorways.Names[index]);
            var both = writer.Both(IsUp(writer, LatchkeyDoorways.Names[0]), IsUp(writer, LatchkeyDoorways.Names[1]));
            var changes = writer.When(writer.Not(writer.IsSame(both, writer.Get("linked"))));
            writer.Flow(steps.multiOutputs[2], changes.enter);
            var next = writer.InOrder(changes.ifTrue, writer.Set("linked", both));
            foreach (var name in LatchkeyDoorways.Names)
                next = writer.InOrder(next, writer.Write(typeof(BS.BSTeleporter), "enabled", writer.Get("teleporter" + name), writer.Get("linked")),
                    Switch(writer, writer.Get("shut" + name), writer.Not(writer.Both(writer.Get("linked"), writer.Get("takes")))));
            TakeOnlyStanding(writer, steps.multiOutputs[3]);
            return writer.Save();

            ValueOutput IsAwake(string name) => writer.Both(writer.Get("open" + name),
                writer.Either(writer.Not(writer.Read(typeof(Renderer), "enabled", writer.Get("film" + name))), writer.IsMore(RunsWithin, Off(writer, head, Place(writer, name)))));
        }

        // A seated player's body hangs below the floor, and a doorway would set it down there: for them the film is solid.
        static void TakeOnlyStanding(GraphWriter writer, ControlOutput from)
        {
            var head = writer.Add(new GetLocalUserState());
            var near = writer.When(writer.Both(writer.Get("linked"), writer.Either(IsWithin(LatchkeyDoorways.Names[0]), IsWithin(LatchkeyDoorways.Names[1]))));
            writer.Flow(from, near.enter);
            var seats = writer.Add(new ForEach());
            writer.Feed(writer.Get("seats"), seats.collection);
            writer.Flow(writer.InOrder(near.ifTrue, writer.Set("sits", false)), seats.enter);
            var here = writer.When(writer.Read(typeof(BS.BSSeat), "IsOccupiedByLocalPlayer", seats.currentItem));
            writer.Flow(seats.body, here.enter);
            writer.Flow(here.ifTrue, writer.Set("sits", true).assign);
            var changes = writer.When(writer.IsSame(writer.Get("sits"), writer.Get("takes")));
            writer.Flow(seats.exit, changes.enter);
            var next = writer.InOrder(changes.ifTrue, writer.Set("takes", writer.Not(writer.Get("sits"))));
            foreach (var name in LatchkeyDoorways.Names)
                next = writer.InOrder(next, writer.Write(typeof(Collider), "enabled", writer.Get("opening" + name), writer.Get("takes")),
                    Switch(writer, writer.Get("shut" + name), writer.Not(writer.Get("takes"))));

            ValueOutput IsWithin(string name) => writer.IsMore(LooksForSeatWithin, writer.Call(typeof(Vector3), "Distance", new[] { typeof(Vector3), typeof(Vector3) }, null, head.userPosition,
                writer.Read(typeof(Transform), "position", writer.Get("doorway" + name))).result);
        }

        // What a hand holds hangs on a joint of the hand's own.
        internal static (ControlInput enter, ControlOutput ifHeld, ValueOutput body) Held(GraphWriter writer, ValueOutput hand)
        {
            var joint = writer.Call(typeof(Component), "GetComponent", new[] { typeof(System.Type) }, hand, typeof(ConfigurableJoint)).result;
            var isTied = writer.Add(new NullCheck());
            writer.Feed(joint, isTied.input);
            var body = writer.Read(typeof(Joint), "connectedBody", joint);
            var isBody = writer.Add(new NullCheck());
            writer.Feed(body, isBody.input);
            writer.Flow(isTied.ifNotNull, isBody.enter);
            return (isTied.enter, isBody.ifNotNull, body);
        }

        internal static ValueOutput Place(GraphWriter writer, string name) => writer.Read(typeof(Transform), "position", writer.Get("doorway" + name));

        internal static ValueOutput Off(GraphWriter writer, ValueOutput from, ValueOutput to) =>
            writer.Call(typeof(Vector3), "Distance", new[] { typeof(Vector3), typeof(Vector3) }, null, from, to).result;

        // Goes through the bodies in a list, past those that are gone.
        internal static (ControlOutput body, ValueOutput item, ControlOutput exit) Each(GraphWriter writer, ControlOutput from, string list)
        {
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get(list), each.collection);
            writer.Flow(from, each.enter);
            var isThere = writer.Add(new NullCheck());
            writer.Feed(each.currentItem, isThere.input);
            writer.Flow(each.body, isThere.enter);
            return (isThere.ifNotNull, each.currentItem, each.exit);
        }

        internal static ClearList Clear(GraphWriter writer, string list)
        {
            var clear = writer.Add(new ClearList());
            writer.Feed(writer.Get(list), clear.listInput);
            return clear;
        }

        internal static AddListItem Remember(GraphWriter writer, string list, ValueOutput item)
        {
            var add = writer.Add(new AddListItem());
            writer.Feed(writer.Get(list), add.listInput);
            writer.Feed(item, add.item);
            return add;
        }

        internal static ValueOutput Has(GraphWriter writer, string list, ValueOutput item)
        {
            var has = writer.Add(new ListContainsItem());
            writer.Feed(writer.Get(list), has.list);
            writer.Feed(item, has.item);
            return has.contains;
        }

        internal static ValueOutput Count(GraphWriter writer, string list)
        {
            var count = writer.Add(new CountItems());
            writer.Feed(writer.Get(list), count.collection);
            return count.count;
        }

        static void Stand(GraphWriter writer, string name)
        {
            var (from, value) = TimedGame.Changed(writer, name.ToLowerInvariant());
            var isPlace = writer.When(writer.IsSame(writer.Read(typeof(string), "Length", value), PlaceLength));
            writer.Flow(writer.InOrder(from, Resting.Wake(writer)), isPlace.enter);
            ValueOutput Read(int which) => writer.Times(writer.Subtract(TimedGame.Number(writer, TimedGame.Part(writer, value, which * PlaceDigits, PlaceDigits)), GunAim.PlaceStart), 1f / GunAim.PerUnit);
            var foot = writer.Sum(writer.Scaled(Vector3.right, Read(0)), writer.Scaled(Vector3.up, Read(1)), writer.Scaled(Vector3.forward, Read(2)));
            var kind = writer.Get(Kind + name);
            var isWall = writer.IsSame(kind, OnWall);
            var isFloor = writer.IsSame(kind, OnFloor);
            var turn = writer.Times(Read(3), Mathf.Deg2Rad);
            var outOfWall = writer.Sum(writer.Scaled(Vector3.right, writer.Maths("Sin", turn)), writer.Scaled(Vector3.forward, writer.Maths("Cos", turn)));
            var outward = writer.Choose(isWall, outOfWall, writer.Choose(isFloor, Vector3.up, Vector3.down));
            var into = writer.Call(typeof(Quaternion), "LookRotation", new[] { typeof(Vector3), typeof(Vector3) }, null, writer.Scaled(outward, -1f), writer.Choose(isWall, Vector3.up, FlatRise)).result;
            var film = writer.Choose(isFloor, FloorFilm, LatchkeyDoorways.FilmFromWall);
            writer.InOrder(isPlace.ifTrue, writer.Set(Kind + name, TimedGame.Part(writer, value, PlaceLength - 1, 1)), Move(writer, name, writer.Sum(foot, writer.Scaled(outward, film)), into),
                Switch(writer, writer.Get("upright" + name), isWall), Switch(writer, writer.Get("shaft" + name), isFloor),
                writer.Set("open" + name, true), writer.Set("since" + name, Now(writer)), writer.Write(typeof(Transform), "localScale", Frame(writer, name), Grown(writer, name, Flattest)),
                // A frame at the ceiling would lay a dark ring on the floor metres below it.
                writer.Write(typeof(Renderer), "enabled", writer.Get(Caster + name), writer.Not(writer.IsSame(kind, OnCeiling))),
                Switch(writer, writer.Get("frame" + name), true), Film(writer, name, false));
            writer.InOrder(isPlace.ifFalse, writer.Set("open" + name, false), Switch(writer, writer.Get("frame" + name), false), Film(writer, name, false),
                Move(writer, name, LatchkeyDoorways.Parked, Quaternion.identity));
        }

        static InvokeMember Move(GraphWriter writer, string name, object place, object turn) => writer.Call(typeof(Transform), "SetPositionAndRotation", new[] { typeof(Vector3), typeof(Quaternion) },
            writer.Get("doorway" + name), place, turn);

        static ValueOutput Frame(GraphWriter writer, string name) => writer.Read(typeof(GameObject), "transform", writer.Get("frame" + name));

        static SetMember Film(GraphWriter writer, string name, object isShown) => writer.Write(typeof(Renderer), "enabled", writer.Get("film" + name), isShown);

        static ValueOutput Age(GraphWriter writer, string name) => writer.Subtract(Now(writer), writer.Get("since" + name));

        static ValueOutput IsUp(GraphWriter writer, string name) => writer.Both(writer.Get("open" + name), writer.IsMore(Age(writer, name), GrowSeconds));

        // A doorway grows up a wall from its foot, and straight out of a floor or a ceiling.
        static ValueOutput Grown(GraphWriter writer, string name, object share)
        {
            var isWall = writer.IsSame(writer.Get(Kind + name), OnWall);
            return writer.Sum(writer.Choose(isWall, new Vector3(1f, 0f, 1f), new Vector3(1f, 1f, 0f)), writer.Scaled(writer.Choose(isWall, Vector3.up, Vector3.forward), share));
        }

        static void Grow(GraphWriter writer, ControlOutput from, string name)
        {
            var growing = writer.When(writer.Both(writer.Get("open" + name), writer.Not(writer.Read(typeof(Renderer), "enabled", writer.Get("film" + name)))));
            writer.Flow(from, growing.enter);
            var share = writer.Maths("SmoothStep", Flattest, 1f, writer.Maths("Clamp01", writer.Over(Age(writer, name), GrowSeconds)));
            writer.InOrder(growing.ifTrue, writer.Write(typeof(Transform), "localScale", Frame(writer, name), Grown(writer, name, share)),
                Film(writer, name, writer.IsMore(Age(writer, name), GrowSeconds)));
        }

        // A live view draws the scene again, so each doorway has one only as near as its device can afford; farther off it keeps the SDK's still picture.
        public static ScriptGraphAsset Views()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/LatchkeyViews.asset");
            var head = writer.Add(new GetLocalUserState()).userPosition;
            ValueOutput Away(string name) => Off(writer, head, Place(writer, name));
            var steps = writer.Add(new Sequence { outputCount = 2 });
            var isAnyNear = writer.IsMore(writer.Plus(writer.Get(NearestLive), RunsWithin), writer.Maths("Min", Away(LatchkeyDoorways.Names[0]), Away(LatchkeyDoorways.Names[1])));
            writer.Flow(Resting.Frames(writer, 0f, writer.Both(writer.Get("linked", writer.Get("pair")), isAnyNear)), steps.enter);
            for (var index = 0; index < 2; index++)
            {
                string name = LatchkeyDoorways.Names[index], other = LatchkeyDoorways.Names[1 - index];
                var isLive = writer.Read(typeof(BS.BSTeleporter), "RealtimeWhenNearby", writer.Get("teleporter" + name));
                // What is live stays so a little longer, so that it doesn't flicker on the border.
                var isNearest = writer.IsMore(writer.Plus(Away(other), writer.Choose(isLive, StaysNearestBy, 0f)), Away(name));
                var within = writer.Product(writer.Choose(isNearest, writer.Get(NearestLive), writer.Get(OtherLive)), writer.Choose(isLive, StaysLiveBy, 1f));
                var isNear = writer.IsMore(within, Away(name));
                var changes = writer.When(writer.Not(writer.IsSame(isNear, isLive)));
                writer.Flow(steps.multiOutputs[index], changes.enter);
                writer.InOrder(changes.ifTrue, writer.Write(typeof(BS.BSTeleporter), "RealtimeWhenNearby", writer.Get("teleporter" + name), isNear));
            }
            return writer.Save();
        }

        internal static ValueOutput Now(GraphWriter writer) => writer.Read(typeof(Time), "time");
    }
}
