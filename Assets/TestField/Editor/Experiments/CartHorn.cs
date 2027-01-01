using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // One honk at a press, and a steady tone for as long as the button stays down. How often the horn was pressed and let go is one
    // number in the space state, odd while it is held, so every copy hears the same and a late joiner the steady tone alone.
    static class CartHorn
    {
        internal const string HolderName = "Horn";
        const string Cart = "cart", Seat = "seat", Key = "key", Source = "hornSource", Takes = "hornTakes", Steady = "steadySource", Level = "level";
        const string Count = "count", Held = "held", Mine = "mine", HeldSince = "heldSince", New = "new", QuietUntil = "quietUntil", SettledAt = "settledAt", Sounds = "sounds";
        const float SteadyAfterSeconds = 0.18f, SteadyPerSecond = 16f, SecondsBetweenHonks = 0.1f, SecondsBetweenHeard = 0.05f, SettlingSeconds = 3f;
        static readonly Vector3 Spot = new Vector3(0f, 0.55f, 0.8f);

        public static void Fit(GameObject cart, ScriptGraphAsset graph)
        {
            var holder = SoundFitter.FindOrMake(cart.transform, HolderName);
            holder.localPosition = Spot;
            var variables = SoundGraphs.Attach(holder.gameObject, graph);
            HandsInUse.Tell(variables);
            variables.Set(Cart, cart);
            variables.Set(Seat, cart.GetComponentInChildren<BSSeat>(true));
            // page/src/games.ts names the same path.
            variables.Set(Key, $"try.horn.{cart.name}");
            variables.Set(Source, WorldSound.CartHonk.SourceOn(holder, "Honk", Vector3.zero));
            SoundGraphs.GiveTakes(variables, Takes, WorldSound.CartHonk);
            variables.Set(Steady, WorldSound.CartHonkHeld.SourceOn(holder, "Steady honk", Vector3.zero));
            foreach (var number in new[] { QuietUntil, SettledAt, HeldSince, Count, Level }) variables.Set(number, 0f);
            foreach (var flag in new[] { Held, Mine, New }) variables.Set(flag, false);
        }

        public static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/CartHorn.asset");
            var now = SoundGraphs.Now(writer);
            writer.InOrder(writer.Add(new Start()).trigger, writer.Set(SettledAt, writer.Plus(now, SettlingSeconds)));
            HearDriver(writer, now);
            HearOthers(writer, now);
            Sound(writer, now);
            return writer.Save();
        }

        static ValueOutput Riding(GraphWriter writer) => writer.GetFrom(writer.Get(Cart), "riding");

        static ValueOutput IsOdd(GraphWriter writer, ValueOutput number) => writer.IsMore(writer.Maths("Repeat", number, 2f), 0.5f);

        static SetSpaceStateValue Tell(GraphWriter writer) => TimedGame.StoreAt(writer, writer.Get(Key), writer.Reading("", writer.Get(Count), ""));

        static void HearDriver(GraphWriter writer, ValueOutput now)
        {
            var riding = Riding(writer);
            var click = writer.When(riding);
            writer.Flow(Mounts.HearId(writer, "Ride:horn").trigger, click.enter);
            var pressed = writer.Add(new OnControllerButtonPressed());
            var stick = writer.When(writer.Both(riding, IsRightStick(pressed.buttonType, pressed.handSide)));
            writer.Flow(pressed.trigger, stick.enter);

            var free = writer.When(writer.IsMore(now, writer.Get(QuietUntil)));
            HandsInUse.WhenNoGun(writer, click.ifTrue, free.enter, "left", "right");
            writer.Flow(stick.ifTrue, free.enter);
            var next = writer.Plus(writer.Get(Count), writer.Choose(IsOdd(writer, writer.Get(Count)), 2f, 1f));
            Honk(writer, writer.InOrder(free.ifTrue, writer.Set(QuietUntil, writer.Plus(now, SecondsBetweenHonks)), writer.Set(Count, next),
                writer.Set(Held, true), writer.Set(Mine, true), writer.Set(HeldSince, now), Resting.Begin(writer, Sounds), Tell(writer)));

            var letGo = writer.When(writer.Get(Mine));
            writer.Flow(Mounts.HearId(writer, "Ride:hornOff").trigger, letGo.enter);
            var released = writer.Add(new OnControllerButtonReleased());
            var stickUp = writer.When(IsRightStick(released.buttonType, released.handSide));
            writer.Flow(released.trigger, stickUp.enter);
            writer.Flow(stickUp.ifTrue, letGo.enter);
            LetGo(writer, letGo.ifTrue);

            ValueOutput IsRightStick(ValueOutput button, ValueOutput hand) =>
                writer.Both(writer.IsSame(button, (int)ButtonType.THUMBSTICKCLICK), writer.IsSame(hand, (int)HandSide.RIGHT));
        }

        static void LetGo(GraphWriter writer, ControlOutput from) =>
            writer.InOrder(from, writer.Set(Mine, false), writer.Set(Held, false), writer.Set(Count, writer.Plus(writer.Get(Count), 1f)), Tell(writer));

        // Two presses that arrive as one value still give a honk. A cart nobody else rides stays silent, whatever a console writes.
        static void HearOthers(GraphWriter writer, ValueOutput now)
        {
            var (from, value) = TimedGame.ChangedAt(writer, writer.Get(Key));
            var told = writer.When(writer.Not(Riding(writer)));
            writer.Flow(from, told.enter);
            var number = writer.Add(new ParseStringInvariant());
            writer.Feed(value, number.stringInput);
            var ridden = writer.Read(typeof(BSSeat), "IsOccupiedByOther", writer.Get(Seat));
            var isNew = writer.Both(writer.IsMore(Presses(number.floatOutput), Presses(writer.Get(Count))),
                writer.Both(ridden, writer.Both(writer.IsMore(now, writer.Get(SettledAt)), writer.IsMore(now, writer.Get(QuietUntil)))));
            var honks = writer.When(writer.Get(New));
            writer.Flow(writer.InOrder(told.ifTrue, writer.Set(New, isNew), writer.Set(Count, number.floatOutput),
                writer.Set(Held, writer.Both(ridden, IsOdd(writer, writer.Get(Count)))), writer.Set(HeldSince, now), Resting.Begin(writer, Sounds)), honks.enter);
            Honk(writer, writer.InOrder(honks.ifTrue, writer.Set(QuietUntil, writer.Plus(now, SecondsBetweenHeard))));

            ValueOutput Presses(ValueOutput count) => writer.Maths("Floor", writer.Times(writer.Plus(count, 1f), 0.5f));
        }

        // The steady tone starts over with the honk, so a horn that comes in squeezes keeps its time.
        static void Honk(GraphWriter writer, ControlOutput from) => SoundGraphs.Play(writer,
            writer.InOrder(from, writer.Call(typeof(AudioSource), "Stop", System.Type.EmptyTypes, writer.Get(Source)), writer.Write(typeof(AudioSource), "volume", writer.Get(Source), 1f),
                writer.Write(typeof(AudioSource), "time", writer.Get(Steady), 0f)),
            Source, Takes, WorldSound.CartHonk.Volume, 0f);

        // Held on, the honk passes into the steady tone. A driver who gets off, leaves or loses the cart lets go of the horn too.
        static void Sound(GraphWriter writer, ValueOutput now)
        {
            var steps = writer.Add(new Sequence { outputCount = 2 });
            writer.Flow(Resting.FramesWhile(writer, Sounds, writer.Either(writer.Get(Held), writer.IsMore(writer.Get(Level), 0f))), steps.enter);

            var left = writer.When(writer.Both(writer.Get(Held), writer.Not(writer.Either(Riding(writer), writer.Read(typeof(BSSeat), "IsOccupiedByOther", writer.Get(Seat))))));
            writer.Flow(steps.multiOutputs[0], left.enter);
            var mine = writer.When(writer.Get(Mine));
            writer.Flow(left.ifTrue, mine.enter);
            LetGo(writer, mine.ifTrue);
            writer.InOrder(mine.ifFalse, writer.Set(Held, false));

            var goesOn = writer.Both(writer.Get(Held), writer.IsMore(writer.Subtract(now, writer.Get(HeldSince)), SteadyAfterSeconds));
            var honk = writer.Read(typeof(AudioSource), "volume", writer.Get(Source));
            writer.InOrder(steps.multiOutputs[1], SoundGraphs.Ease(writer, Level, writer.Choose(goesOn, 1f, 0f), SteadyPerSecond),
                SoundGraphs.Volume(writer, Steady, writer.Times(writer.Get(Level), WorldSound.CartHonkHeld.Volume)),
                SoundGraphs.Volume(writer, Source, writer.Maths("Min", honk, writer.Subtract(1f, writer.Get(Level)))));
        }
    }
}
