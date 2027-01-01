using System;
using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // The Resizer's graph. A shot is told to everyone as "resize", 1 to grow or 2 to shrink, where it ended (GunAim.Told)
    // and who it struck, by both their ids, or which thing (ThingSize.cs). The struck player's own copy changes their size, as no one can change anyone else's.
    static class ResizerGraphs
    {
        public const string Keys = "try.resizer.", Grow = "1", Shrink = "2", SwapMessage = "Resizer:swap";
        const string Call = "resize", Mode = "mode", Moves = "moves";
        internal const string GunSound = "gunSound", HitSound = "hitSound";
        internal static readonly WorldSound Fire = WorldSound.GrappleFire, Resizes = WorldSound.SpeedPad, Swap = WorldSound.TorchClick;
        const int CallLength = 6, HeadLength = CallLength + 1 + GunAim.SpotLength;
        internal const float Reach = 30f, ShotSeconds = 0.6f, BeamSeconds = 0.35f, BeamThickness = 0.03f, TriggerTravel = 0.004f;
        // tools/craft/resizer.py folds its cups by the same step.
        internal const float CupSlide = 0.0205f;
        const float FoldsPerSecond = 5f, MovesFor = 0.8f;
        // A shot at the floor this near one's own feet, at one's own size, is meant for oneself.
        const float AtOwnFeet = 0.8f, EyesUpTo = 2.3f;

        public static ScriptGraphAsset Gun()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/ResizerGun.asset");
            Hold(writer);
            Shoot(writer);
            HearShot(writer);
            HearMode(writer);
            Move(writer);
            return writer.Save();
        }

        static ValueOutput Now(GraphWriter writer) => SoundGraphs.Now(writer);

        static ValueOutput Grows(GraphWriter writer, string mode) => writer.IsSame(writer.Get(mode), Grow);

        static void Hold(GraphWriter writer)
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
                writer.InOrder(last.ifTrue, writer.Set("held", false));
            }
            GunSwap.KeepsButtons(writer);
            var pressed = writer.Add(new OnControllerButtonPressed());
            var ours = writer.When(GunSwap.IsPressed(writer, pressed));
            writer.Flow(pressed.trigger, ours.enter);
            var held = writer.When(writer.Get("held"));
            writer.Flow(Mounts.HearId(writer, SwapMessage).trigger, held.enter);
            var swap = writer.Set(Mode, writer.Choose(Grows(writer, Mode), Shrink, Grow));
            writer.Flow(ours.ifTrue, swap.assign);
            writer.Flow(held.ifTrue, swap.assign);
            ShowMode(writer, writer.InOrder(swap.assigned, TimedGame.Store(writer, Mode, writer.Get(Mode))), true);
        }

        static void HearMode(GraphWriter writer)
        {
            var (from, value) = TimedGame.Changed(writer, Mode);
            var differs = writer.When(writer.Not(writer.IsSame(writer.Choose(writer.IsSame(value, Shrink), Shrink, Grow), writer.Get(Mode))));
            writer.Flow(from, differs.enter);
            ShowMode(writer, writer.InOrder(differs.ifTrue, writer.Set(Mode, writer.Choose(writer.IsSame(value, Shrink), Shrink, Grow))), false);
        }

        static void ShowMode(GraphWriter writer, ControlOutput from, bool isHeard)
        {
            ControlOutput lit = writer.InOrder(from, Switch(writer, "lampGrow", Grows(writer, Mode)), Switch(writer, "lampShrink", writer.Not(Grows(writer, Mode))),
                writer.Write(typeof(Renderer), "sharedMaterial", writer.Get("line"), writer.Choose(Grows(writer, Mode), writer.Get("lineGrow"), writer.Get("lineShrink"))),
                writer.Set("movesUntil", writer.Plus(Now(writer), MovesFor)), Resting.Begin(writer, Moves));
            if (isHeard) Sound(writer, lit, GunSound, Swap);
        }

        static InvokeMember Switch(GraphWriter writer, string thing, ValueOutput isOn) => writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get(thing), isOn);

        static void Shoot(GraphWriter writer)
        {
            var ready = writer.When(writer.IsMore(Now(writer), writer.Get("readyAt")));
            foreach (var grip in new[] { PhaserGun.HeadsetGrip, PhaserGun.FlatScreenGrip })
            {
                var pulled = writer.Add(new OnGunTrigger());
                writer.Feed(writer.Get(grip), pulled.banterHeldEvents);
                writer.Flow(pulled.trigger, ready.enter);
            }
            var (from, along) = GunAim.Sight(writer, writer.Get(GunAim.On));
            // The gun can hang in the view of the player who holds it.
            Unit Notice(bool isOn) => writer.Write(typeof(Rigidbody), "detectCollisions", null, isOn);
            var solid = GunAim.Solid(writer, from, along, Reach);
            writer.Flow(writer.InOrder(ready.ifTrue, writer.Set("readyAt", writer.Plus(Now(writer), ShotSeconds)), writer.Set("reach", Reach),
                writer.Set("target", ""), writer.Set("thing", -1), writer.Set("shown", writer.Get(Mode)), writer.Set("isMe", false), Notice(false)), solid.enter);
            var spot = writer.Read(typeof(RaycastHit), "point", solid.ray.outputParameters[2]);
            var stopped = writer.InOrder(solid.met, writer.Set("reach", writer.Read(typeof(RaycastHit), "distance", solid.ray.outputParameters[2])), writer.Set("isMe", IsAtOwnFeet(writer, spot)));
            var looked = ThingSize.Find(writer, stopped, writer.Read(typeof(RaycastHit), "rigidbody", solid.ray.outputParameters[2]), writer.Get("things"));
            var player = GunAim.Player(writer, from, along, writer.Get("reach"));
            writer.Flow(Resting.Joined(writer, looked, solid.open), player.enter);
            var someone = writer.InOrder(player.met, writer.Set("reach", writer.Read(typeof(RaycastHit), "distance", player.ray.outputParameters[2])), writer.Set("isMe", false), writer.Set("thing", -1),
                writer.Set("target", TimedGame.Joined(writer, TimedGame.Joined(writer, writer.Read(typeof(BSUser), "uid", player.who.userInfo), "/"), writer.Read(typeof(BSUser), "id", player.who.userInfo))));
            var tell = Tell(writer);
            writer.Flow(writer.InOrder(Resting.Joined(writer, someone, player.open), Notice(true), writer.Set(GunAim.End, GunAim.Reached(writer, from, along, writer.Get("reach")))), tell.inputTrigger);

            var isMe = writer.When(writer.Get("isMe"));
            writer.Flow(Show(writer, tell.outputTrigger), isMe.enter);
            var size = writer.Get("size");
            Strike(writer, isMe.ifTrue, Grows(writer, "shown"), size);
            var isThing = writer.When(MetThing(writer));
            writer.Flow(isMe.ifFalse, isThing.enter);
            ThingSize.Strike(writer, isThing.ifTrue, writer.Get("thing"), Grows(writer, "shown"), writer.Get("things"));
        }

        static ValueOutput MetThing(GraphWriter writer) => writer.IsMore(writer.Get("thing"), -0.5f);

        static ValueOutput IsAtOwnFeet(GraphWriter writer, ValueOutput spot)
        {
            var off = writer.Less(spot, CourseGates.Head(writer));
            var aside = writer.Length(SoundGraphs.Flat(writer, off));
            var size = writer.GetFrom(writer.Get("size"), PlayerSize.Wanted);
            var below = writer.Times(writer.Read(typeof(Vector3), "y", off), -1f);
            return writer.Both(writer.IsMore(writer.Times(size, AtOwnFeet), aside), writer.Both(writer.IsMore(below, writer.Times(size, 0.5f)), writer.IsMore(writer.Times(size, EyesUpTo), below)));
        }

        // Twice or half the size, from a quarter to four times. Whoever has just pressed the button is left alone for a moment.
        static void Strike(GraphWriter writer, ControlOutput from, ValueOutput grows, object owner)
        {
            ValueOutput Of(string name) => owner == null ? writer.Get(name) : writer.GetFrom(owner, name);
            SetVariable Change(string name, object value) => owner == null ? writer.Set(name, value) : writer.Set(name, value, owner);
            var open = writer.When(writer.IsMore(Now(writer), Of(PlayerSize.SafeUntil)));
            writer.Flow(from, open.enter);
            var next = writer.Product(Of(PlayerSize.Wanted), writer.Choose(grows, 2f, 0.5f));
            writer.InOrder(open.ifTrue, Change(PlayerSize.Wanted, writer.Maths("Clamp", next, PlayerSize.Smallest, PlayerSize.Largest)), Change(PlayerSize.Rests, false));
        }

        // On the PlayerSize object, so that it works for everyone wherever the gun is.
        internal static void HearHit(GraphWriter writer)
        {
            var heard = writer.Add(new OnOneShot());
            var me = writer.Add(new GetLocalUserInfo()).info;
            var mine = writer.When(writer.Either(PhaserGraphs.Names(writer, heard.result, me, "uid"), PhaserGraphs.Names(writer, heard.result, me, "id")));
            writer.Flow(IfWhole(writer, heard), mine.enter);
            Strike(writer, mine.ifTrue, writer.IsSame(TimedGame.Part(writer, heard.result, CallLength, 1), Grow), null);
        }

        // For ThingSize: a shot that struck a thing, which, and whether it is to grow.
        internal static (ControlOutput From, ValueOutput Words, ValueOutput Grows) HearThing(GraphWriter writer)
        {
            var heard = writer.Add(new OnOneShot());
            var isThing = writer.When(StruckThing(writer, heard.result));
            writer.Flow(IfWhole(writer, heard), isThing.enter);
            return (isThing.ifTrue, writer.Call(typeof(string), "Substring", new[] { typeof(int) }, heard.result, HeadLength + ThingSize.Mark.Length).result,
                writer.IsSame(TimedGame.Part(writer, heard.result, CallLength, 1), Grow));
        }

        // The second question is asked only when the words are long enough for it.
        static ValueOutput StruckThing(GraphWriter writer, ValueOutput words) =>
            writer.Choose(writer.IsMore(writer.Read(typeof(string), "Length", words), HeadLength + 1.5f), writer.IsSame(TimedGame.Part(writer, words, HeadLength, 1), ThingSize.Mark), false);

        // Anyone can send a one-shot from a console, so a short or odd one is dropped.
        static ControlOutput IfWhole(GraphWriter writer, OnOneShot heard)
        {
            var ours = writer.When(writer.Call(typeof(string), "StartsWith", new[] { typeof(string) }, heard.result, Call).result);
            var whole = writer.When(writer.IsMore(writer.Read(typeof(string), "Length", heard.result), HeadLength - 1f));
            writer.Flow(heard.trigger, ours.enter);
            writer.Flow(ours.ifTrue, whole.enter);
            return whole.ifTrue;
        }

        static SendOneShot Tell(GraphWriter writer)
        {
            var tell = writer.Add(new SendOneShot());
            writer.Feed(TimedGame.Joined(writer, TimedGame.Joined(writer, Call, writer.Get("shown")), TimedGame.Joined(writer, GunAim.Told(writer, writer.Get(GunAim.End)), writer.Get("target"))), tell.data);
            return tell;
        }

        static void HearShot(GraphWriter writer)
        {
            var heard = writer.Add(new OnOneShot());
            var isShrink = writer.IsSame(TimedGame.Part(writer, heard.result, CallLength, 1), Shrink);
            Show(writer, writer.InOrder(IfWhole(writer, heard), writer.Set(GunAim.End, GunAim.Heard(writer, heard.result, CallLength + 1)), writer.Set("shown", writer.Choose(isShrink, Shrink, Grow)),
                writer.Set("target", writer.Choose(writer.IsMore(writer.Read(typeof(string), "Length", heard.result), HeadLength + 0.5f), writer.Choose(StruckThing(writer, heard.result), "", "someone"), "")),
                writer.Set("thing", -1), writer.Set("isMe", false)));
        }

        static ControlOutput Show(GraphWriter writer, ControlOutput from)
        {
            var shown = writer.InOrder(from, writer.Set("firedAt", Now(writer)), writer.Set("movesUntil", writer.Plus(Now(writer), MovesFor)), Resting.Begin(writer, Moves), writer.Write(typeof(Transform), "position", writer.Get("hit"), writer.Get(GunAim.End)),
                writer.Call(typeof(ParticleSystem), "Play", Type.EmptyTypes, writer.Choose(Grows(writer, "shown"), writer.Get("burstGrow"), writer.Get("burstShrink"))));
            // A thing sounds by itself, once it has changed.
            var struck = writer.When(writer.Both(writer.Not(MetThing(writer)), writer.Either(writer.Get("isMe"), writer.Not(writer.IsSame(writer.Get("target"), "")))));
            writer.Flow(Sound(writer, shown, GunSound, Fire), struck.enter);
            return Resting.Joined(writer, Sound(writer, struck.ifTrue, HitSound, Resizes), struck.ifFalse);
        }

        static ControlOutput Sound(GraphWriter writer, ControlOutput from, string source, WorldSound sound) => SoundGraphs.Play(writer, from, source, sound.Name, sound.Volume);

        // The beam, the trigger and the horn, for a moment after a shot or a swap.
        static void Move(GraphWriter writer)
        {
            var moves = Resting.FramesWhile(writer, Moves, writer.IsMore(writer.Get("movesUntil"), Now(writer)));
            var share = writer.Maths("Clamp01", writer.Subtract(1f, writer.Over(writer.Subtract(Now(writer), writer.Get("firedAt")), BeamSeconds)));
            var isLit = writer.IsMore(share, 0f);
            var folds = writer.Maths("MoveTowards", writer.Get("folded"), writer.Choose(Grows(writer, Mode), 0f, 1f), writer.Times(writer.Read(typeof(Time), "deltaTime"), FoldsPerSecond));
            SetMember Slide(string cup, float steps) => writer.Write(typeof(Transform), "localPosition", writer.Get(cup), writer.Scaled(Vector3.back * CupSlide * steps, writer.Maths("SmoothStep", 0f, 1f, writer.Get("folded"))));
            writer.InOrder(writer.InOrder(moves, GunAim.Stretch(writer, writer.Get("beam"), writer.Get(GunAim.End), BeamThickness, share)),
                writer.Write(typeof(Renderer), "enabled", writer.Get("beamGrow"), writer.Both(isLit, Grows(writer, "shown"))),
                writer.Write(typeof(Renderer), "enabled", writer.Get("beamShrink"), writer.Both(isLit, writer.Not(Grows(writer, "shown")))),
                writer.Write(typeof(Transform), "localPosition", writer.Get("trigger"), writer.Scaled(Vector3.back * TriggerTravel, share)),
                writer.Set("folded", folds), Slide("cupTwo", 1f), Slide("cupThree", 2f));
        }
    }
}
