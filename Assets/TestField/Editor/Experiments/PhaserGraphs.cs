using System;
using System.Linq;
using BS;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // The phaser's three graphs: the gun, the stun and the practice dummy. A shot is told to everyone as
    // "phaser", where it ended (GunAim.Told) and who it struck, by both their ids; the struck player's own copy
    // does the stunning, as no one can seat anyone else.
    static class PhaserGraphs
    {
        public const float StunSeconds = 5f, ShotSeconds = 1.5f, SafeSeconds = 3f, StandingHeight = 1.58f;
        // A hanging player's legs are bent. Water has no floor to catch them, so feet set any lower take the view down with them.
        const float FloatingHeight = 1.3f;
        public const int Seats = 4;
        const string Call = "phaser", Dummy = "dummy";
        const int CallLength = 6;
        internal const float Reach = 30f, BeamSeconds = 0.4f, BeamThickness = 0.03f, TriggerTravel = 0.004f;
        // A seat takes a round trip and more to be handed over, and a request can be refused or lost, so it is asked for again.
        const float AnswerSeconds = 4f, ClaimSeconds = 1f;
        internal const float SlumpDegrees = 44f, SlumpsPerSecond = 2.4f, RingsPerSecond = 4f, GroundReach = 2.2f, FeetClear = 0.02f;
        internal const int Pointer = 1 << 5;
        // Players' own bodies and hands, menus, unseen walls and zones never stop a beam.
        internal const int Solid = ~(1 << 2 | Pointer | 1 << 13 | 1 << 21 | 1 << 22 | 1 << 23 | 1 << 24);

        internal const string Fades = "fades";

        public static ScriptGraphAsset Gun()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/PhaserGun.asset");
            Shoot(writer);
            HearShot(writer);
            var since = writer.Subtract(Now(writer), writer.Get("firedAt"));
            var fading = Resting.FramesWhile(writer, Fades, writer.IsMore(BeamSeconds * 2f, since));
            var share = Clamp(writer, writer.Subtract(1f, writer.Over(since, BeamSeconds)));
            writer.InOrder(writer.InOrder(fading, GunAim.Stretch(writer, writer.Get("beam"), writer.Get(GunAim.End), BeamThickness, share)),
                writer.Write(typeof(Renderer), "enabled", writer.Get("beamLook"), writer.IsMore(share, 0f)),
                writer.Write(typeof(Transform), "localPosition", writer.Get("trigger"), writer.Scaled(Vector3.back * TriggerTravel, share)));
            return writer.Save();
        }

        static void Shoot(GraphWriter writer)
        {
            var stunned = writer.GetFrom(writer.Get("stun"), "stunned");
            var ready = writer.When(writer.Both(writer.IsMore(Now(writer), writer.Get("readyAt")), writer.Not(stunned)));
            foreach (var grip in new[] { PhaserGun.HeadsetGrip, PhaserGun.FlatScreenGrip })
            {
                var pulled = writer.Add(new OnGunTrigger());
                writer.Feed(writer.Get(grip), pulled.banterHeldEvents);
                writer.Flow(pulled.trigger, ready.enter);
                var grabbed = writer.Add(new OnGrab());
                writer.Feed(writer.Get(grip), grabbed.banterHeldEvents);
                HitSounds.PickUp(writer, grabbed.trigger);
            }
            var (from, along) = GunAim.Sight(writer, writer.Get(GunAim.On));
            // The gun can hang in the view of the player who holds it.
            Unit Notice(bool isOn) => writer.Write(typeof(Rigidbody), "detectCollisions", null, isOn);
            var solid = GunAim.Solid(writer, from, along, Reach);
            writer.Flow(writer.InOrder(ready.ifTrue, writer.Set("readyAt", writer.Plus(Now(writer), ShotSeconds)), writer.Set("reach", Reach), writer.Set("target", ""), Struck(writer, "nobody"), Notice(false)), solid.enter);
            var onDummy = writer.IsSame(writer.Read(typeof(RaycastHit), "collider", solid.ray.outputParameters[2]), writer.Get("dummySolid"));
            var stopped = writer.InOrder(solid.met, writer.Set("reach", writer.Read(typeof(RaycastHit), "distance", solid.ray.outputParameters[2])),
                writer.Set("target", writer.Choose(onDummy, Dummy, "")), Struck(writer, writer.Choose(onDummy, "the dummy", "nobody")));
            var player = GunAim.Player(writer, from, along, writer.Get("reach"));
            writer.Flow(Resting.Joined(writer, stopped, solid.open), player.enter);
            var someone = writer.InOrder(player.met, writer.Set("reach", writer.Read(typeof(RaycastHit), "distance", player.ray.outputParameters[2])),
                writer.Set("target", writer.Call(typeof(string), "Concat", new[] { typeof(string), typeof(string), typeof(string) }, null,
                    writer.Read(typeof(BSUser), "uid", player.who.userInfo), "/", writer.Read(typeof(BSUser), "id", player.who.userInfo)).result),
                Struck(writer, writer.Read(typeof(BSUser), "name", player.who.userInfo)));
            var tell = Tell(writer);
            writer.Flow(writer.InOrder(Resting.Joined(writer, someone, player.open), Notice(true), writer.Set(GunAim.End, GunAim.Reached(writer, from, along, writer.Get("reach")))), tell.inputTrigger);
            var stun = writer.Get("stun");
            Show(writer, writer.InOrder(tell.outputTrigger, writer.Write(typeof(TMP_Text), "text", writer.GetFrom(stun, "lastLine"),
                BoardLine(writer, writer.GetFrom(stun, "how"), writer.GetFrom(stun, "shot")))));
        }

        // Kept with the stun, whose board shows it under the reader's own last stun.
        static SetVariable Struck(GraphWriter writer, object who)
        {
            var shot = writer.Set("shot", who);
            writer.Feed(writer.Get("stun"), shot.@object);
            return shot;
        }

        static ValueOutput BoardLine(GraphWriter writer, object how, ValueOutput shot) => writer.Call(typeof(string), "Concat",
            new[] { typeof(string), typeof(string), typeof(string) }, null, how, "\nYour last shot hit: ", shot).result;

        static SendOneShot Tell(GraphWriter writer)
        {
            var tell = writer.Add(new SendOneShot());
            writer.Feed(TimedGame.Joined(writer, TimedGame.Joined(writer, Call, GunAim.Told(writer, writer.Get(GunAim.End))), writer.Get("target")), tell.data);
            return tell;
        }

        // Anyone can send a one-shot from a console, so a short or odd one is dropped rather than read.
        static void HearShot(GraphWriter writer)
        {
            var heard = writer.Add(new OnOneShot());
            var ours = writer.When(IsCall(writer, heard));
            writer.Flow(heard.trigger, ours.enter);
            var whole = writer.When(writer.IsMore(writer.Read(typeof(string), "Length", heard.result), CallLength + GunAim.SpotLength - 1f));
            writer.Flow(ours.ifTrue, whole.enter);
            var target = writer.Call(typeof(string), "Substring", new[] { typeof(int) }, heard.result, CallLength + GunAim.SpotLength).result;
            Show(writer, writer.InOrder(whole.ifTrue, writer.Set(GunAim.End, GunAim.Heard(writer, heard.result, CallLength)), writer.Set("target", target)));
        }

        static void Show(GraphWriter writer, ControlOutput from)
        {
            var struck = writer.When(writer.IsSame(writer.Get("target"), Dummy));
            writer.Flow(writer.InOrder(from, writer.Set("firedAt", Now(writer)), Resting.Begin(writer, Fades),
                writer.Write(typeof(Transform), "position", writer.Get("hit"), writer.Get(GunAim.End)),
                writer.Call(typeof(ParticleSystem), "Play", Type.EmptyTypes, writer.Get("burst")),
                writer.Call(typeof(AudioSource), "Play", Type.EmptyTypes, writer.Get("sound"))), struck.enter);
            var shove = writer.Set("struck", true);
            writer.Feed(writer.Get("dummy"), shove.@object);
            writer.InOrder(struck.ifTrue, shove, Resting.Wake(writer, writer.Get("dummy")));
        }

        // One for the whole world: whoever is struck, wherever they are, takes a free seat and hangs in it.
        public static ScriptGraphAsset Stun()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/PlayerStun.asset");
            var heard = writer.Add(new OnOneShot());
            var ours = writer.When(IsCall(writer, heard));
            writer.Flow(heard.trigger, ours.enter);
            var me = writer.Add(new GetLocalUserInfo()).info;
            var mine = writer.When(writer.Either(Names(writer, heard.result, me, "uid"), Names(writer, heard.result, me, "id")));
            writer.Flow(ours.ifTrue, mine.enter);
            var click = writer.Add(new OnClick());
            writer.Feed(writer.Get("button"), click.banterPlayerEvents);
            var busy = writer.When(writer.Either(writer.Get("asked"), writer.Get("stunned")));
            writer.Flow(mine.ifTrue, busy.enter);
            writer.Flow(click.trigger, busy.enter);
            Report(writer, busy.ifTrue, "Hit again while stunned");
            var open = writer.When(writer.IsMore(Now(writer), writer.Get("safeUntil")));
            writer.Flow(busy.ifFalse, open.enter);
            Report(writer, open.ifFalse, "Hit within 3 s of a stun: still safe");
            var asked = writer.InOrder(open.ifTrue, writer.Set("askedAt", Now(writer)));
            var draw = TakeSeat(writer);
            writer.Flow(asked, draw);

            var held = Enumerable.Range(0, Seats).Select(seat => Taken(writer, seat)).Aggregate((all, one) => writer.Either(all, one));
            var steps = writer.Add(new Sequence { outputCount = 2 + Seats });
            writer.Flow(Resting.Frames(writer, 0f, writer.Either(writer.Either(writer.Get("asked"), writer.Get("stunned")), held)), steps.enter);
            Seat(writer, steps.multiOutputs[0], writer.Add(new GetLocalUserState()), draw);
            Hold(writer, steps.multiOutputs[1]);
            for (var seat = 0; seat < Seats; seat++) Ring(writer, steps.multiOutputs[2 + seat], Taken(writer, seat), seat.ToString());
            return writer.Save();
        }

        // The app can know a player by either id alone, and an empty one is in every text.
        internal static ValueOutput Names(GraphWriter writer, ValueOutput text, ValueOutput user, string which) => writer.Both(
            writer.Not(writer.Call(typeof(string), "IsNullOrEmpty", new[] { typeof(string) }, null, writer.Read(typeof(BSUser), which, user)).result),
            writer.Call(typeof(string), "Contains", new[] { typeof(string) }, text, writer.Read(typeof(BSUser), which, user)).result);

        static ControlOutput Report(GraphWriter writer, ControlOutput from, string how) => writer.InOrder(from, writer.Set("how", how),
            writer.Write(typeof(TMP_Text), "text", writer.Get("lastLine"), BoardLine(writer, how, writer.Get("shot"))));

        // A seat drawn at random, or the first free one when it is taken: two players struck in the same instant seldom draw the same.
        static ControlInput TakeSeat(GraphWriter writer)
        {
            var drawn = writer.Set("pick", writer.Call(typeof(UnityEngine.Random), "Range", new[] { typeof(int), typeof(int) }, null, 0, Seats).result);
            ValueOutput drawnFree = null;
            object firstFree = -1;
            for (var seat = Seats - 1; seat >= 0; seat--)
            {
                var free = writer.Not(Taken(writer, seat));
                firstFree = writer.Choose(free, seat, firstFree);
                var isFreeDraw = writer.Both(writer.IsSame(writer.Get("pick"), seat), free);
                drawnFree = drawnFree == null ? isFreeDraw : writer.Either(drawnFree, isFreeDraw);
            }
            var some = writer.When(writer.Not(writer.IsSame(writer.Get("pick"), -1)));
            writer.Flow(writer.InOrder(drawn.assigned, writer.Set("pick", writer.Choose(drawnFree, writer.Get("pick"), firstFree))), some.enter);
            writer.InOrder(some.ifTrue, writer.Set("seat", Picked(writer, "seat")), writer.Set("seatRoot", Picked(writer, "root")), writer.Set("sync", Picked(writer, "sync")),
                writer.Set("asked", true), Resting.Wake(writer), Claim(writer), writer.Set("claimedAt", Now(writer)));
            writer.InOrder(Report(writer, some.ifFalse, "No free seat: four are stunned"), writer.Set("asked", false));
            return drawn.assign;
        }

        static InvokeMember Claim(GraphWriter writer) => writer.Call(typeof(BSSyncedObject), "_TakeOwnership", Type.EmptyTypes, writer.Get("sync"));

        // For the first moments after a handover the seat's last place under its old owner can still arrive and pull it there.
        static InvokeMember HoldPlace(GraphWriter writer) => writer.Call(typeof(Transform), "SetPositionAndRotation", new[] { typeof(Vector3), typeof(Quaternion) },
            writer.Get("seatRoot"), writer.Get("seatAt"), writer.Get("seatTurn"));

        static ValueOutput Picked(GraphWriter writer, string name)
        {
            var picked = writer.Get(name + 0);
            for (var seat = 1; seat < Seats; seat++) picked = writer.Choose(writer.IsSame(writer.Get("pick"), seat), writer.Get(name + seat), picked);
            return picked;
        }

        static ValueOutput Taken(GraphWriter writer, int seat) => writer.Either(
            writer.Read(typeof(BSSeat), "IsOccupiedByLocalPlayer", writer.Get("seat" + seat)), writer.Read(typeof(BSSeat), "IsOccupiedByOther", writer.Get("seat" + seat)));

        // The seat's middle is the struck player's eyes, so it holds them the same way in the air as on the ground.
        // It moves only once it is this player's, or its old owner would pull it back.
        static void Seat(GraphWriter writer, ControlOutput from, GetLocalUserState head, ControlInput drawAgain)
        {
            var asked = writer.When(writer.Get("asked"));
            writer.Flow(from, asked.enter);
            var lost = writer.When(writer.Read(typeof(BSSeat), "IsOccupiedByOther", writer.Get("seat")));
            writer.Flow(asked.ifTrue, lost.enter);
            writer.Flow(lost.ifTrue, drawAgain);
            var owned = writer.When(writer.Call(typeof(BSSyncedObject), "_DoIOwn", Type.EmptyTypes, writer.Get("sync")).result);
            writer.Flow(lost.ifFalse, owned.enter);
            var turn = writer.Call(typeof(Quaternion), "Euler", new[] { typeof(Vector3) }, null,
                writer.Scaled(Vector3.up, writer.Read(typeof(Vector3), "y", writer.Read(typeof(Quaternion), "eulerAngles", head.userRotation)))).result;
            var words = writer.Call(typeof(Transform), "SetPositionAndRotation", new[] { typeof(Vector3), typeof(Quaternion) }, writer.Get("words"), head.userPosition, turn);
            var mayTeleport = writer.Add(new SetCanTeleport());
            mayTeleport.canTeleport.SetDefaultValue(false);
            // A held thing keeps its arm straight out, whatever the seat's pose.
            var letGo = writer.Add(new ReleaseGrab());
            writer.InOrder(owned.ifTrue, letGo, writer.Set("seatAt", head.userPosition), writer.Set("seatTurn", turn), HoldPlace(writer), words, writer.Call(typeof(BSSeat), "_Sit", Type.EmptyTypes, writer.Get("seat")), mayTeleport,
                writer.Set("asked", false), writer.Set("seated", false), writer.Set("stunned", true), writer.Set("since", Now(writer)),
                writer.Call(typeof(AudioSource), "Play", Type.EmptyTypes, writer.Get("sound")));
            var tooLate = writer.When(writer.IsMore(writer.Subtract(Now(writer), writer.Get("askedAt")), AnswerSeconds));
            writer.Flow(owned.ifFalse, tooLate.enter);
            writer.InOrder(Report(writer, tooLate.ifTrue, "Hit, but no seat came in time"), writer.Set("asked", false));
            var again = writer.When(writer.IsMore(writer.Subtract(Now(writer), writer.Get("claimedAt")), ClaimSeconds));
            writer.Flow(tooLate.ifFalse, again.enter);
            writer.InOrder(again.ifTrue, writer.Set("claimedAt", Now(writer)), Claim(writer));
        }

        static void Hold(GraphWriter writer, ControlOutput from)
        {
            var stunned = writer.When(writer.Get("stunned"));
            writer.Flow(from, stunned.enter);
            var held = writer.Subtract(Now(writer), writer.Get("since"));
            var here = writer.Read(typeof(BSSeat), "IsOccupiedByLocalPlayer", writer.Get("seat"));
            var over = writer.When(writer.IsMore(held, StunSeconds));
            writer.Flow(writer.InOrder(stunned.ifTrue, HoldPlace(writer)), over.enter);
            var ground = writer.RayDown(writer.Read(typeof(Transform), "position", writer.Get("seatRoot")), GroundReach, Solid);
            writer.Flow(over.ifTrue, ground.enter);
            var drop = writer.Choose(ground.result, writer.Subtract(writer.Read(typeof(RaycastHit), "distance", ground.outputParameters[2]), FeetClear), StandingHeight);
            var afloat = writer.Call(typeof(Mathf), "Min", new[] { typeof(float), typeof(float) }, null, drop, FloatingHeight).result;
            var feet = writer.Choose(writer.GetFrom(writer.Get("swimming"), Swimming.Wet), afloat, drop);
            var stand = writer.InOrder(ground.exit, writer.Write(typeof(BSSeat), "ExitPosition", writer.Get("seat"), writer.Scaled(Vector3.down, feet)),
                writer.Call(typeof(BSSeat), "_Stand", Type.EmptyTypes, writer.Get("seat")));
            Release(writer, stand, held, "Held the full time");
            var early = writer.When(writer.Both(writer.Get("seated"), writer.Not(here)));
            writer.Flow(over.ifFalse, early.enter);
            Release(writer, early.ifTrue, held, "Got out early");
            writer.InOrder(early.ifFalse, writer.Set("seated", here), writer.Write(typeof(TMP_Text), "text", writer.Get("count"), Left(writer, held)));
        }

        static void Release(GraphWriter writer, ControlOutput from, ValueOutput held, string how) => writer.InOrder(
            Report(writer, writer.InOrder(from, writer.Write(typeof(TMP_Text), "text", writer.Get("lastValue"), writer.OneDecimal(held, " s"))), how),
            writer.Set("stunned", false), writer.Set("safeUntil", writer.Plus(Now(writer), SafeSeconds)),
            writer.Write(typeof(TMP_Text), "text", writer.Get("count"), ""), writer.Add(new SetCanTeleport()));

        public static ScriptGraphAsset PracticeDummy()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/PracticeDummy.asset");
            var steps = writer.Add(new Sequence { outputCount = 2 });
            writer.Flow(Resting.Frames(writer, 0f, writer.Either(writer.Get("struck"), writer.IsMore(writer.Get("lean"), 0f))), steps.enter);
            var struck = writer.When(writer.Get("struck"));
            writer.Flow(steps.multiOutputs[0], struck.enter);
            var up = writer.When(writer.IsMore(writer.Subtract(Now(writer), writer.Get("since")), StunSeconds + SafeSeconds / 3f));
            writer.Flow(writer.InOrder(struck.ifTrue, writer.Set("struck", false)), up.enter);
            writer.InOrder(up.ifTrue, writer.Set("since", Now(writer)), writer.Call(typeof(AudioSource), "Play", Type.EmptyTypes, writer.Get("sound")));

            var held = writer.Subtract(Now(writer), writer.Get("since"));
            var stunned = writer.IsMore(StunSeconds, held);
            var lean = writer.Call(typeof(Mathf), "MoveTowards", new[] { typeof(float), typeof(float), typeof(float) }, null, writer.Get("lean"), writer.Choose(stunned, 1f, 0f),
                writer.Times(writer.Read(typeof(Time), "deltaTime"), SlumpsPerSecond)).result;
            var eased = writer.Call(typeof(Mathf), "SmoothStep", new[] { typeof(float), typeof(float), typeof(float) }, null, 0f, 1f, writer.Get("lean")).result;
            var sway = writer.Call(typeof(Mathf), "Sin", new[] { typeof(float) }, null, writer.Times(held, 2.6f)).result;
            var turn = writer.Sum(writer.Scaled(Vector3.right * SlumpDegrees, eased), writer.Scaled(writer.Scaled(new Vector3(1.5f, 0f, 4f), sway), eased));
            var next = writer.InOrder(steps.multiOutputs[1], writer.Set("lean", lean), writer.Write(typeof(Transform), "localEulerAngles", writer.Get("body"), turn),
                writer.Write(typeof(TMP_Text), "text", writer.Get("count"), writer.Choose(stunned, Left(writer, held), "")));
            Ring(writer, next, stunned, "");
            return writer.Save();
        }

        // Grows out from the middle while someone is held there, on every player's own copy.
        static void Ring(GraphWriter writer, ControlOutput from, ValueOutput lit, string which)
        {
            var size = writer.Call(typeof(Mathf), "MoveTowards", new[] { typeof(float), typeof(float), typeof(float) }, null, writer.Get("ringSize" + which), writer.Choose(lit, 1f, 0f),
                writer.Times(writer.Read(typeof(Time), "deltaTime"), RingsPerSecond)).result;
            writer.InOrder(from, writer.Set("ringSize" + which, size), writer.Write(typeof(Renderer), "enabled", writer.Get("ringLook" + which), writer.IsMore(writer.Get("ringSize" + which), 0f)),
                writer.Write(typeof(Transform), "localScale", writer.Get("ring" + which), writer.Sum(Vector3.up, writer.Scaled(new Vector3(1f, 0f, 1f), writer.Get("ringSize" + which)))));
        }

        static ValueOutput Left(GraphWriter writer, ValueOutput held)
        {
            var whole = writer.Call(typeof(Mathf), "Ceil", new[] { typeof(float) }, null, writer.Subtract(StunSeconds, held)).result;
            return writer.Reading("STUNNED\n", whole, "");
        }

        static ValueOutput IsCall(GraphWriter writer, OnOneShot heard) => writer.Call(typeof(string), "StartsWith", new[] { typeof(string) }, heard.result, Call).result;

        static ValueOutput Clamp(GraphWriter writer, ValueOutput value) => writer.Call(typeof(Mathf), "Clamp01", new[] { typeof(float) }, null, value).result;

        static ValueOutput Now(GraphWriter writer) => writer.Read(typeof(Time), "time");

        internal static InvokeMember Ray(GraphWriter writer, ValueOutput from, ValueOutput along, object reach, int layers, QueryTriggerInteraction triggers)
        {
            var ray = writer.Add(new InvokeMember(new Member(typeof(Physics), "Raycast",
                new[] { typeof(Vector3), typeof(Vector3), typeof(RaycastHit).MakeByRefType(), typeof(float), typeof(int), typeof(QueryTriggerInteraction) })));
            var values = new object[] { from, along, null, reach, layers, triggers };
            for (var index = 0; index < values.Length; index++) if (values[index] != null) writer.Feed(values[index], ray.inputParameters[index]);
            return ray;
        }
    }
}
