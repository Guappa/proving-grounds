using System;
using System.Linq;
using BS;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // A motor that winds up, hums at one level and winds down, once for driving and once more for the boost, and what the ride runs on.
    // Every copy works it out from how fast it moves itself, so everyone hears it; with nobody in the seat it is silent.
    public static class VehicleSounds
    {
        internal const string HolderName = "Ride sounds", Pace = "pace";
        const string Motor = "motor", Whine = "whine", Rolling = "rolling", Seat = "seat", Was = "was", SlowPace = "slowPace", Awake = "awake";
        const string TopSpeed = "topSpeed", BurstSpeed = "burstSpeed", MotorLevel = "motorLevel", WhineLevel = "whineLevel", RollingLevel = "rollingLevel";
        const string Driving = "driving", Drive = "drive", Boosting = "boosting", Boost = "boost", Work = "work", Winds = "winds";
        const string Marked = "marked", Span = "span", Seen = "seen";
        const float RollsFrom = 0.05f, WakesPerSecond = 1.2f, PaceFollows = 10f, SlowPaceFollows = 4f, WorkFollows = 5f, JumpMetres = 1f;
        // A vehicle another player drives moves in steps here, so its pace is read over longer and followed more slowly.
        const float WatchedSeconds = 0.25f, WatchedFollows = 0.6f, WatchedJumpMetres = 3f;
        // How far the pace runs ahead of its slower follower while the vehicle gains speed, in metres a second.
        const float Gaining = 0.15f, Steady = 0.05f;
        const float StandingShare = 0.04f, CruisingShare = 0.15f, SlowedShare = 0.97f, BoostFromShare = 1.12f, BoostToShare = 1.08f, WindDownWork = 0.55f;
        const float LowPitch = 0.5f, HumPitch = 1.12f, BoostPitch = 1.3f, BoostLevel = 1.12f, SlowRollPitch = 0.95f, FastRollPitch = 1.05f, BoostRollPitch = 1.1f;

        // Winds: how many seconds the drive takes to wind up and down, then the boost up and down.
        static readonly (string Path, float TopSpeed, float BurstSpeed, WorldSound Motor, WorldSound Whine, WorldSound Rolling, Vector4 Winds)[] Vehicles = HillCart.Names.Select(cart =>
            ("CartTrial/" + cart, HillCart.TopSpeed, HillCart.BurstSpeed, WorldSound.CartMotor, WorldSound.CartWhine, WorldSound.CartTyres, new Vector4(1.5f, 1.8f, 1f, 1.1f))).Append(
            ("TestBoat/Boat", TestBoat.TopSpeed, TestBoat.BurstSpeed, WorldSound.BoatMotor, WorldSound.BoatWhine, WorldSound.BoatWash, new Vector4(1.9f, 2.2f, 1.2f, 1.3f))).ToArray();

        public static void Fit()
        {
            var graph = Graph();
            foreach (var vehicle in Vehicles)
            {
                var body = GameObject.Find(vehicle.Path);
                if (body == null) throw new InvalidOperationException($"No '{vehicle.Path}' in the open scene, so it got no motor. If it was renamed, change its path in VehicleSounds.cs.");
                var holder = SoundFitter.FindOrMake(body.transform, HolderName);
                var variables = SoundGraphs.Attach(holder.gameObject, graph);
                variables.Set(Motor, vehicle.Motor.SourceOn(holder, "Motor", Vector3.up * 0.3f));
                variables.Set(Whine, vehicle.Whine.SourceOn(holder, "Whine", Vector3.up * 0.3f));
                variables.Set(Rolling, vehicle.Rolling.SourceOn(holder, "Rolling", Vector3.zero));
                variables.Set(Seat, body.GetComponentInChildren<BSSeat>(true));
                variables.Set(TopSpeed, vehicle.TopSpeed);
                variables.Set(BurstSpeed, vehicle.BurstSpeed);
                variables.Set(MotorLevel, vehicle.Motor.Volume);
                variables.Set(WhineLevel, vehicle.Whine.Volume);
                variables.Set(RollingLevel, vehicle.Rolling.Volume);
                variables.Set(Winds, vehicle.Winds);
                variables.Set(Was, Vector3.zero);
                foreach (var number in new[] { Pace, SlowPace, Awake, Driving, Drive, Boosting, Boost, Work, Marked, Span, Seen }) variables.Set(number, 0f);
            }
        }

        static ScriptGraphAsset Graph()
        {
            var writer = SoundGraphs.Writer("VehicleSounds");
            var spot = writer.Read(typeof(Transform), "position");
            var driven = writer.Read(typeof(BSSeat), "IsOccupiedByLocalPlayer", writer.Get(Seat));
            var ridden = writer.Either(driven, writer.Read(typeof(BSSeat), "IsOccupiedByOther", writer.Get(Seat)));
            ValueOutput pace = writer.Get(Pace), awake = writer.Get(Awake), share = writer.Call(typeof(Mathf), "Clamp01", new[] { typeof(float) }, null, writer.Over(pace, writer.Get(TopSpeed))).result;
            var over = writer.Maths("InverseLerp", writer.Get(TopSpeed), writer.Get(BurstSpeed), pace);
            ValueOutput drive = Smooth(writer.Get(Drive)), boost = Smooth(writer.Get(Boost));
            var pitch = writer.Product(SoundGraphs.Mix(writer, LowPitch, HumPitch, drive), SoundGraphs.Mix(writer, 1f, BoostPitch, boost));
            var steps = writer.Add(new Sequence { outputCount = 2 });
            var winding = writer.Either(writer.IsMore(writer.Get(Drive), 0f), writer.IsMore(writer.Get(Boost), 0f));
            var heard = writer.Either(writer.IsMore(awake, 0f), writer.Either(winding, writer.IsMore(pace, RollsFrom)));
            writer.Flow(Resting.Frames(writer, 0f, writer.Either(heard, ridden)), steps.enter);
            Look(steps.multiOutputs[0]);
            var follows = writer.Choose(driven, 1f, WatchedFollows);
            writer.InOrder(steps.multiOutputs[1],
                Follow(Pace, writer.Get(Seen), writer.Times(follows, PaceFollows)), Follow(SlowPace, pace, writer.Times(follows, SlowPaceFollows)),
                SoundGraphs.Ease(writer, Awake, writer.Choose(ridden, 1f, 0f), WakesPerSecond),
                writer.Set(Driving, WantsDrive(writer, ridden)), writer.Set(Boosting, WantsBoost(writer, ridden)),
                Follow(Work, Working(writer), WorkFollows),
                Wind(Drive, Driving, "x", "y"), Wind(Boost, Boosting, "z", "w"),
                SoundGraphs.Volume(writer, Motor, Level(MotorLevel, writer.Product(Smooth(Power(Drive, 0.7f)), SoundGraphs.Mix(writer, 1f, BoostLevel, writer.Get(Boost))))),
                SoundGraphs.Pitch(writer, Motor, pitch),
                SoundGraphs.Volume(writer, Whine, Level(WhineLevel, writer.Product(Smooth(Power(Drive, 0.6f)), writer.Get(Work)))),
                SoundGraphs.Pitch(writer, Whine, pitch),
                SoundGraphs.Volume(writer, Rolling, Level(RollingLevel, share)),
                SoundGraphs.Pitch(writer, Rolling, writer.Product(SoundGraphs.Mix(writer, SlowRollPitch, FastRollPitch, share), SoundGraphs.Mix(writer, 1f, BoostRollPitch, over))));
            return writer.Save();

            void Look(ControlOutput from)
            {
                var now = SoundGraphs.Now(writer);
                var since = writer.Subtract(now, writer.Get(Marked));
                var due = writer.When(writer.IsMore(since, writer.Choose(driven, 0f, WatchedSeconds)));
                writer.Flow(from, due.enter);
                var moved = SoundGraphs.PaceOver(writer, writer.Less(spot, writer.Get(Was)), writer.Choose(driven, JumpMetres, WatchedJumpMetres), writer.Get(Span));
                writer.InOrder(due.ifTrue, writer.Set(Span, since), writer.Set(Seen, writer.Length(SoundGraphs.Flat(writer, moved))), writer.Set(Was, spot), writer.Set(Marked, now));
            }

            ValueOutput Smooth(ValueOutput value) => writer.Maths("SmoothStep", 0f, 1f, value);

            ValueOutput Power(string name, float power) => writer.Maths("Pow", writer.Get(name), power);

            ValueOutput Level(string level, ValueOutput heard) => writer.Product(writer.Get(level), writer.Product(awake, heard));

            SetVariable Follow(string name, ValueOutput wanted, object perSecond) =>
                writer.Set(name, writer.Maths("Lerp", writer.Get(name), wanted, writer.Product(writer.Read(typeof(Time), "deltaTime"), perSecond)));

            // From where it is, so a quick tap turns back instead of starting over.
            SetVariable Wind(string name, string wanted, string up, string down)
            {
                var seconds = writer.Choose(writer.IsMore(writer.Get(wanted), writer.Get(name)), writer.Read(typeof(Vector4), up, writer.Get(Winds)), writer.Read(typeof(Vector4), down, writer.Get(Winds)));
                return writer.Set(name, writer.Maths("MoveTowards", writer.Get(name), writer.Get(wanted), writer.Over(writer.Read(typeof(Time), "deltaTime"), seconds)));
            }
        }

        static ValueOutput Trend(GraphWriter writer) => writer.Subtract(writer.Get(Pace), writer.Get(SlowPace));

        static ValueOutput Above(GraphWriter writer, float share) => writer.IsMore(writer.Get(Pace), writer.Times(writer.Get(TopSpeed), share));

        // Gaining speed or cruising keeps the motor up; losing speed or standing lets it down.
        static ValueOutput WantsDrive(GraphWriter writer, ValueOutput ridden)
        {
            var trend = Trend(writer);
            var losing = writer.Both(writer.IsMore(-Gaining, trend), writer.Not(Above(writer, SlowedShare)));
            var cruising = writer.Both(Above(writer, CruisingShare), writer.IsMore(Steady, writer.Call(typeof(Mathf), "Abs", new[] { typeof(float) }, null, trend).result));
            var held = writer.Choose(losing, 0f, writer.Choose(cruising, 1f, writer.Get(Driving)));
            return writer.Choose(writer.Both(ridden, Above(writer, StandingShare)), writer.Choose(writer.IsMore(trend, Gaining), 1f, held), 0f);
        }

        static ValueOutput WantsBoost(GraphWriter writer, ValueOutput ridden)
        {
            var over = writer.Both(ridden, writer.Both(Above(writer, BoostToShare), writer.IsMore(Trend(writer), -2f * Gaining)));
            return writer.Choose(over, writer.Choose(Above(writer, BoostFromShare), 1f, writer.Get(Boosting)), 0f);
        }

        // The whine is heard while the motor winds, less on the way down, and not in the steady hum.
        static ValueOutput Working(GraphWriter writer)
        {
            var up = writer.Either(writer.IsMore(writer.Get(Driving), writer.Get(Drive)), writer.IsMore(writer.Get(Boosting), writer.Get(Boost)));
            var down = writer.Either(writer.IsMore(writer.Get(Drive), writer.Get(Driving)), writer.IsMore(writer.Get(Boost), writer.Get(Boosting)));
            return writer.Choose(up, 1f, writer.Choose(down, WindDownWork, 0f));
        }
    }
}
