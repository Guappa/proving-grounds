using System;
using System.Collections.Generic;
using System.Linq;
using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // A knock, a splash and a grab for everything loose, louder the harder it hits. One graph for all; the clips come from the object.
    public static class HitSounds
    {
        const string HolderName = "Hit sound", Source = "hitSource", Hits = "hitTakes", Splashes = "hitSplashes", Grabs = "hitGrabs", Level = "hitLevel";
        const string QuietUntil = "hitQuietUntil", DryUntil = "hitDryUntil", Was = "hitWas", Pace = "hitPace", Carried = "hitCarried";
        const string Marked = "hitMarked", Span = "hitSpan", Call = "hitCall", ToldUntil = "hitToldUntil", LookCall = "hit look";
        const string LooseGraph = "HitSounds", VehicleGraph = "VehicleHitSounds", WatchGraph = "HitWatch", Watched = "watched", Moved = "hasChanged";
        const float SoftestHit = 0.7f, HardestHit = 6f, SoftShare = 0.2f, SecondsBetweenHits = 0.12f, SecondsBetweenSplashes = 1f, SettlingSeconds = 3f, PickUpVolume = 0.18f;
        // A copy another player moves has no collisions of its own: a change of pace no arm or fall makes this suddenly is a hit.
        const float SeenHit = 2.5f, ArmPerSecond = 15f, JumpMetres = 3f, SecondsBetweenLooks = 0.2f;
        // Few enough messages that a vehicle scraping along a wall doesn't flood the room.
        const float SecondsBetweenCalls = 0.4f, LoudestMark = 9f;
        const int WaterLayer = 4;

        static readonly WorldSound[] VehicleBumps = { WorldSound.VehicleBump, WorldSound.HullBump };

        static readonly (string Start, WorldSound Sound)[] Kinds =
        {
            ("Ball", WorldSound.BallBounce), ("Vault ball", WorldSound.BallBounce), ("Shared ball", WorldSound.BallBounce), ("Your ball", WorldSound.BallBounce),
            ("Hot potato", WorldSound.BallBounce), ("Rod", WorldSound.MetalHit), ("Vault", WorldSound.MetalHit), ("Gold", WorldSound.MetalHit), ("Treasure", WorldSound.MetalHit),
            ("Hand lamp", WorldSound.MetalHit), ("Reins", WorldSound.MetalHit), ("Crate20", WorldSound.HeavyCrateHit), ("Crate", WorldSound.CrateHit), ("Mallet", WorldSound.MalletHit),
            ("Phaser", WorldSound.MetalHit), ("Latchkey", WorldSound.MetalHit), ("Resizer", WorldSound.MetalHit), ("WreckingBall", WorldSound.WreckingHit), ("HillCart", WorldSound.VehicleBump), ("Boat", WorldSound.HullBump),
        };

        // Answers which loose things it left silent, so that a new kind is noticed.
        public static List<string> Fit(IEnumerable<Rigidbody> bodies)
        {
            ScriptGraphAsset loose = LooseThings(), vehicles = Vehicles();
            var silent = new List<string>();
            foreach (var body in bodies)
            {
                var kind = Kinds.FirstOrDefault(entry => body.name.StartsWith(entry.Start, StringComparison.Ordinal)).Sound;
                if (kind == null && (body.GetComponentInChildren<BSGrabHandle>(true) != null || body.GetComponentInChildren<BSGrababble>(true) != null)) kind = WorldSound.CrateHit;
                if (kind == null) silent.Add(body.name);
                else if (VehicleBumps.Contains(kind))
                {
                    SoundGraphs.Detach(body.gameObject, LooseGraph);
                    var variables = SoundGraphs.Attach(body.gameObject, vehicles);
                    Give(variables, body, kind);
                    variables.Set(Call, $"BUMP:{body.name}:");
                }
                else Give(SoundGraphs.Attach(body.gameObject, loose), body, kind);
            }
            return silent;
        }

        // One graph looks after all copies, as nearly all of them lie still. Their sounds' own places tell that they moved, so nobody else's mark is wiped.
        public static void Watch(Transform root)
        {
            var places = SoundFitter.All<ScriptMachine>(root.gameObject.scene).Where(machine => machine.nest.macro != null && machine.nest.macro.name == LooseGraph)
                .Select(machine => machine.transform.Find(HolderName)).ToList();
            SoundGraphs.Attach(SoundFitter.FindOrMake(root, WatchGraph).gameObject, Watching()).Set(Watched, places);
        }

        static ScriptGraphAsset Watching()
        {
            var writer = SoundGraphs.Writer(WatchGraph);
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get(Watched), each.collection);
            writer.Flow(Resting.Every(writer, SecondsBetweenLooks), each.enter);
            var moved = writer.When(writer.Read(typeof(Transform), Moved, each.currentItem));
            writer.Flow(writer.WhenThere(each.body, each.currentItem), moved.enter);
            var thing = writer.Read(typeof(Component), "gameObject", writer.Read(typeof(Transform), "parent", each.currentItem));
            writer.InOrder(moved.ifTrue, writer.Write(typeof(Transform), Moved, each.currentItem, false), Resting.Begin(writer, LookCall, thing));
            return writer.Save();
        }

        static void Give(VariableDeclarations variables, Rigidbody body, WorldSound kind)
        {
            variables.Set(Source, kind.SourceOn(body.transform, HolderName, body.centerOfMass));
            SoundGraphs.GiveTakes(variables, Hits, kind);
            SoundGraphs.GiveTakes(variables, Splashes, WorldSound.PropSplash);
            SoundGraphs.GiveTakes(variables, Grabs, WorldSound.GripBar);
            variables.Set(Level, kind.Volume);
            foreach (var time in new[] { QuietUntil, DryUntil, Marked, Span, ToldUntil }) variables.Set(time, 0f);
            foreach (var vector in new[] { Was, Pace, Carried }) variables.Set(vector, Vector3.zero);
        }

        static ScriptGraphAsset LooseThings()
        {
            var writer = SoundGraphs.Writer(LooseGraph);
            Settle(writer);
            Struck(writer, out var struck, out var share);
            Hit(writer, struck, share, SecondsBetweenHits);
            WatchCopy(writer);
            Splash(writer);
            PickUp(writer, writer.Add(new OnGrab()).trigger);
            return writer.Save();
        }

        // The driver's copy is the one that really collides, so it tells the others how hard.
        static ScriptGraphAsset Vehicles()
        {
            var writer = SoundGraphs.Writer(VehicleGraph);
            Settle(writer);
            Struck(writer, out var struck, out var share);
            var mine = writer.When(writer.Not(IsMovedByAnother(writer)));
            writer.Flow(struck, mine.enter);
            var tell = writer.Add(new SendOneShot());
            var words = writer.Call(typeof(string), "Concat", new[] { typeof(string), typeof(string) }, null, writer.Get(Call), writer.Reading("", writer.Times(share, LoudestMark), "")).result;
            writer.Feed(words, tell.data);
            var now = SoundGraphs.Now(writer);
            var due = writer.When(writer.IsMore(now, writer.Get(ToldUntil)));
            writer.Flow(Hit(writer, mine.ifTrue, share, SecondsBetweenHits), due.enter);
            writer.InOrder(due.ifTrue, writer.Set(ToldUntil, writer.Plus(now, SecondsBetweenCalls)), tell);
            HearBump(writer);
            Splash(writer);
            return writer.Save();
        }

        static void Settle(GraphWriter writer)
        {
            // What settles or stands in water as the world loads makes no sound.
            var settled = writer.Plus(SoundGraphs.Now(writer), SettlingSeconds);
            writer.InOrder(writer.Add(new Start()).trigger, writer.Set(QuietUntil, settled), writer.Set(DryUntil, settled));
        }

        internal static ValueOutput FirstContact(GraphWriter writer, OnCollisionEnter touch) => writer.Call(typeof(Collision), "GetContact", new[] { typeof(int) }, touch.data, 0).result;

        // The speed into the surface, as a heavy thing hardly slows when it strikes a light one.
        internal static ValueOutput SpeedInto(GraphWriter writer, OnCollisionEnter touch)
        {
            var normal = writer.Read(typeof(ContactPoint), "normal", FirstContact(writer, touch));
            return writer.Maths("Abs", writer.Dot(touch.relativeVelocity, normal));
        }

        static void Struck(GraphWriter writer, out ControlOutput struck, out ValueOutput share)
        {
            var touch = writer.Add(new OnCollisionEnter());
            var speed = SpeedInto(writer, touch);
            var hard = writer.When(writer.IsMore(speed, SoftestHit));
            writer.Flow(touch.trigger, hard.enter);
            (struck, share) = (hard.ifTrue, Hardness(writer, speed));
        }

        // Anyone can send a one-shot from a console: only a call for this vehicle with one digit after it is heard.
        static void HearBump(GraphWriter writer)
        {
            var heard = writer.Add(new OnOneShot());
            var ours = writer.When(writer.Both(IsMovedByAnother(writer), writer.Call(typeof(string), "StartsWith", new[] { typeof(string) }, heard.result, writer.Get(Call)).result));
            writer.Flow(heard.trigger, ours.enter);
            var mark = writer.Call(typeof(string), "Substring", new[] { typeof(int) }, heard.result, writer.Read(typeof(string), "Length", writer.Get(Call))).result;
            var number = writer.Add(new InvokeMember(new Member(typeof(int), "TryParse", new[] { typeof(string), typeof(int).MakeByRefType() })));
            writer.Feed(mark, number.inputParameters[0]);
            writer.Flow(ours.ifTrue, number.enter);
            var isNumber = writer.When(number.result);
            writer.Flow(number.exit, isNumber.enter);
            Hit(writer, isNumber.ifTrue, writer.Maths("Clamp01", writer.Over(number.outputParameters[1], LoudestMark)), SecondsBetweenHits);
        }

        static ValueOutput IsMovedByAnother(GraphWriter writer) => writer.Read(typeof(Rigidbody), "isKinematic");

        static ValueOutput Hardness(GraphWriter writer, ValueOutput speed) => SoundGraphs.Share(writer, SoftestHit, HardestHit, speed);

        // For a thing whose hold is a child of its own, which this graph doesn't hear.
        internal static void PickUp(GraphWriter writer, ControlOutput grabbed) => SoundGraphs.Play(writer, grabbed, Source, Grabs, PickUpVolume);

        static ControlOutput Hit(GraphWriter writer, ControlOutput from, ValueOutput share, float secondsBetween)
        {
            var now = SoundGraphs.Now(writer);
            var free = writer.When(writer.IsMore(now, writer.Get(QuietUntil)));
            writer.Flow(from, free.enter);
            var loudness = writer.Product(writer.Get(Level), SoundGraphs.Mix(writer, SoftShare, 1f, share));
            return SoundGraphs.Play(writer, writer.InOrder(free.ifTrue, writer.Set(QuietUntil, writer.Plus(now, secondsBetween))), Source, Hits, loudness);
        }

        static void WatchCopy(GraphWriter writer)
        {
            // Its middle, as the pivot of a thing that rolls swings round it.
            var spot = writer.Read(typeof(Rigidbody), "worldCenterOfMass");
            var now = SoundGraphs.Now(writer);
            var since = writer.Subtract(now, writer.Get(Marked));
            var copied = writer.When(IsMovedByAnother(writer));
            writer.Flow(Resting.Heard(writer, LookCall), copied.enter);
            writer.Flow(copied.ifFalse, writer.Set(Carried, Vector3.zero).assign);
            var looked = writer.InOrder(copied.ifTrue, writer.Set(Span, since),
                writer.Set(Pace, SoundGraphs.PaceOver(writer, writer.Less(spot, writer.Get(Was)), JumpMetres, writer.Get(Span))), writer.Set(Was, spot), writer.Set(Marked, now));
            var change = writer.Length(writer.Less(writer.Get(Carried), writer.Get(Pace)));
            var slowed = writer.IsMore(writer.Length(writer.Get(Carried)), writer.Length(writer.Get(Pace)));
            var hit = writer.When(writer.Both(slowed, writer.IsMore(change, SeenHit)));
            writer.Flow(looked, hit.enter);
            var turns = writer.Add(new Sequence { outputCount = 2 });
            writer.Flow(hit.ifTrue, turns.enter);
            Hit(writer, turns.multiOutputs[0], Hardness(writer, change), SecondsBetweenHits);
            var stopped = writer.InOrder(turns.multiOutputs[1], writer.Set(Carried, writer.Get(Pace)));
            var eased = writer.InOrder(hit.ifFalse, writer.Set(Carried, writer.Call(typeof(Vector3), "MoveTowards", new[] { typeof(Vector3), typeof(Vector3), typeof(float) }, null,
                writer.Get(Carried), writer.Get(Pace), writer.Times(writer.Get(Span), ArmPerSecond)).result));
            // One that has just been stopped still has its hit to give, so it asks for another look.
            writer.InOrder(Resting.Joined(writer, stopped, eased), writer.Write(typeof(Transform), Moved, SoundGraphs.TransformOf(writer, Source), writer.IsMore(writer.Length(writer.Get(Carried)), 0f)));
        }

        static void Splash(GraphWriter writer)
        {
            var entered = writer.Add(new OnTriggerEnter());
            var layer = writer.Read(typeof(GameObject), "layer", writer.Read(typeof(Component), "gameObject", entered.collider));
            var now = SoundGraphs.Now(writer);
            var wet = writer.When(writer.Both(writer.IsMore(now, writer.Get(DryUntil)), writer.Both(writer.IsMore(layer, WaterLayer - 0.5f), writer.IsMore(WaterLayer + 0.5f, layer))));
            writer.Flow(entered.trigger, wet.enter);
            SoundGraphs.Play(writer, writer.InOrder(wet.ifTrue, writer.Set(DryUntil, writer.Plus(now, SecondsBetweenSplashes))), Source, Splashes, WorldSound.PropSplash.Volume);
        }
    }
}
