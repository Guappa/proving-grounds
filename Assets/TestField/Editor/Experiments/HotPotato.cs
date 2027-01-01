using System;
using AltspaceVRKit.SceneColliders;
using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Area 03: a ball with a fuse that every new pair of hands winds up again, a little shorter each time. Whoever grabs it
    // says so from their own copy, on the clock all devices share.
    public static class HotPotato
    {
        const string RootName = "HotPotato", Goal = "Grab the ball and pass it on";
        const int Hands = 8;
        const float FirstFuse = 15f, LongestFuse = 9f, ShortestFuse = 4.5f, NearMetres = 12f;
        // The holder's copy pops the ball. The others wait a little, as word of a last-moment pass takes time to reach them.
        const float HolderWaits = 0.4f, OthersWait = 2f;
        const float AloneAgainAfter = 1f, HomingSeconds = 2f, OffStand = 0.1f, PassIsNews = 3f;
        const float Radius = 0.12f, Kilograms = 0.5f, StandHeight = 0.95f, CupRadius = 0.13f, RingRadius = 2f;
        static readonly Vector3 Spot = new Vector3(-24f, 0f, 40f);

        [MenuItem("Tools/Test Field/Experiments/Build Hot Potato")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            root.SetPositionAndRotation(Spot, Quaternion.Euler(0f, ExperimentParts.FacingWestAreaEntrance, 0f));
            WorldSound.ImportAll();
            ExperimentParts.Part(root, "PotatoStand", Stand(), FacilityBuilder.MetalMaterial(), true);
            var ring = new MeshDraft();
            FloorPaint.Ring(ring, RingRadius, 0.05f);
            FloorPaint.Lay(root, "PotatoRing", ring);
            CatapultGolf.CupSolids(root, StandHeight, CupRadius, 0.05f, 0.05f);
            var ball = Ball(root);
            var glow = ExperimentParts.Part(ball.transform, "PotatoGlow", Glow(), ExperimentParts.MaterialOnce("PotatoGlow", "Universal Render Pipeline/Unlit", made => made.SetColor("_BaseColor", new Color(1f, 0.32f, 0.08f))), false);
            glow.SetActive(false);
            var board = TimedGame.Place(root, new Vector3(-3.7f, 0f, -1f), 0f, "HOT POTATO", $"Grab the ball, then hand or throw it to someone else.\nGet it through {Hands} pairs of hands before it pops.",
                "Each turn is shorter. On your own: let go and grab it again.\nSHOWS: a thing that changes owner from hand to hand, and one clock that every device shares.");
            board.Line.richText = false;
            board.Line.enableAutoSizing = true;
            (board.Line.fontSizeMin, board.Line.fontSizeMax) = (0.5f, board.Line.fontSize);

            var variables = ExperimentParts.Run(ExperimentParts.Child(root, "Game", Vector3.zero), Graph());
            TimedGame.Tell(variables, "potato", board, FirstFuse, 1);
            variables.Set("ball", ball);
            variables.Set("body", ball.GetComponent<Rigidbody>());
            variables.Set("sync", ball.GetComponent<BSSyncedObject>());
            variables.Set("glow", glow);
            variables.Set("home", ball.transform.position);
            foreach (var number in new[] { "hands", "heldAt", "grabbedAt", "homeUntil", "beat" }) variables.Set(number, 0f);
            foreach (var words in new[] { "by", "name" }) variables.Set(words, "");
            variables.Set("wasBurning", false);
            variables.Set("atRest", true);
            var look = ExperimentParts.MaterialOnce("PotatoSpark", "Universal Render Pipeline/Unlit", made => made.SetColor("_BaseColor", ExperimentParts.Amber));
            variables.Set("burst", ParticleKit.Burst(ball.transform, "Sparks", Chip(), look));
            foreach (var sound in new[] { WorldSound.PotatoPop, WorldSound.GateChime }) SoundGraphs.GiveTakes(variables, sound.Name, sound);
            variables.Set("ballSound", WorldSound.PotatoPop.SourceOn(ball.transform, "Ball sound", Vector3.zero));
            variables.Set("tick", WorldSound.PotatoTick.SourceOn(ball.transform, "Tick", Vector3.zero));
        });

        [MenuItem("Tools/Test Field/Experiments/Refresh Hot Potato")]
        public static void Refresh() => Graph();

        // The post the ball waits on, in the middle of the ring players stand round.
        static MeshDraft Stand()
        {
            Rect dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel");
            const float foot = 0.19f, post = 0.06f, under = StandHeight - 0.06f, rim = StandHeight + 0.03f, wall = 0.01f;
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.Turned(new[]
            {
                new Vector2(foot, 0f), new Vector2(foot, 0.03f), new Vector2(foot - 0.01f, 0.04f), new Vector2(post + 0.012f, 0.055f), new Vector2(post, 0.07f), new Vector2(post, under - 0.04f), new Vector2(post + 0.03f, under),
            }, 32, white);
            draft.Turned(new[]
            {
                new Vector2(0f, under), new Vector2(CupRadius * 0.75f, under), new Vector2(CupRadius, under + 0.04f), new Vector2(CupRadius, rim), new Vector2(CupRadius - wall, rim), new Vector2(CupRadius - wall, under + 0.045f),
                new Vector2(CupRadius * 0.75f - 0.004f, StandHeight - 0.03f), new Vector2(0f, StandHeight - 0.03f),
            }, 40, dark);
            return draft;
        }

        static GameObject Ball(Transform root)
        {
            const float cap = 0.03f, neck = Radius - 0.004f, proud = Radius + 0.003f, band = 0.014f, sunk = 0.016f;
            var ball = VaultHeist.Loose(root, "Hot potato", Kilograms, BSGrabType.Ball, Radius, true, made => made.AddComponent<SphereCollider>().radius = Radius);
            ball.transform.localPosition = Vector3.up * (StandHeight + Radius);
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.Sphere(Vector3.zero, Radius, 32, 20, ControlMeshes.Paint("steelDark"));
            foreach (var height in new[] { -0.052f, 0.052f })
            {
                var round = Mathf.Sqrt(proud * proud - height * height);
                draft.Placement = Matrix4x4.Translate(Vector3.up * height);
                draft.Turned(new[] { new Vector2(round - sunk, -band), new Vector2(round, -band + 0.003f), new Vector2(round, band - 0.003f), new Vector2(round - sunk, band) }, 32, ControlMeshes.Paint("amber"));
            }
            draft.Placement = Matrix4x4.identity;
            draft.Turned(new[] { new Vector2(cap, neck - 0.02f), new Vector2(cap, neck + 0.012f), new Vector2(cap - 0.004f, neck + 0.016f), new Vector2(0f, neck + 0.016f) }, 24, ControlMeshes.Paint("steelLight"));
            VaultHeist.Finish(ball, "PotatoBall", draft, Kilograms, new Vector3(0f, 0.001f, -Radius - 0.0012f), Quaternion.identity, 0.24f);
            ball.transform.Find("Weight").GetComponent<TMPro.TextMeshPro>().color = ExperimentParts.OffWhite;
            return ball;
        }

        // Rings beside the amber bands, lit while the fuse burns.
        static MeshDraft Glow()
        {
            var draft = new MeshDraft();
            foreach (var height in new[] { -0.03f, 0.03f })
            {
                const float half = 0.004f, proud = Radius + 0.002f;
                var round = Mathf.Sqrt(proud * proud - height * height);
                draft.Placement = Matrix4x4.Translate(Vector3.up * height);
                draft.Turned(new[] { new Vector2(round - 0.006f, -half), new Vector2(round, -half), new Vector2(round, half), new Vector2(round - 0.006f, half) }, 32, new Rect(0f, 0f, 1f, 1f));
            }
            draft.Placement = Matrix4x4.identity;
            return draft;
        }

        static Mesh Chip()
        {
            var draft = new MeshDraft();
            draft.Box(Vector3.zero, Vector3.one, (_, __) => new Rect(0f, 0f, 1f, 1f));
            return draft.Save("Assets/TestField/Meshes/PotatoChip.asset", false);
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/HotPotato.asset");
            TimedGame.Rules(writer, Goal, writer.Choose(TimedGame.Owns(writer, "sync"), HolderWaits, OthersWait), TellWhoLost(writer));
            NewRound(writer);
            FollowPasses(writer);
            Pass(writer);
            var turns = writer.Add(new Sequence { outputCount = 2 });
            var busy = writer.Either(writer.Either(writer.Get("running"), writer.Get("wasBurning")), writer.IsMore(writer.Get("homeUntil"), SoundGraphs.Now(writer)));
            writer.Flow(Resting.Frames(writer, NearMetres, busy), turns.enter);
            Burn(writer, turns.multiOutputs[0]);
            SendHome(writer, turns.multiOutputs[1]);
            return writer.Save();
        }

        static SetMember TellWhoLost(GraphWriter writer) => TimedGame.Say(writer, writer.Choose(writer.Both(writer.Get("lost"), writer.IsMore(writer.Get("hands"), 0.5f)),
            TimedGame.Joined(writer, "It popped on ", writer.Get("name")), writer.Read(typeof(TMPro.TMP_Text), "text", writer.Get("lineText"))));

        // How many hands so far plus 100, then the milliseconds into the round of the last of them.
        static SetSpaceStateValue StorePass(GraphWriter writer, ValueOutput hands, ValueOutput seconds) => TimedGame.Store(writer, "pass",
            TimedGame.Joined(writer, writer.Reading("", writer.Plus(hands, (float)TimedGame.RoundBase), ""), TimedGame.Milliseconds(writer, "", seconds)));

        static void NewRound(GraphWriter writer)
        {
            foreach (var button in new[] { "startButton", "resetButton" })
            {
                var click = writer.Add(new OnClick());
                writer.Feed(writer.Get(button), click.banterPlayerEvents);
                writer.InOrder(click.trigger, TimedGame.Store(writer, "pass", $"{TimedGame.RoundBase}0"), TimedGame.Store(writer, "by", "-"));
            }
            writer.InOrder(Homecoming.OnReset(writer), LetGo(writer), CallHome(writer));
        }

        static SetVariable CallHome(GraphWriter writer) => writer.Set("homeUntil", Homecoming.Until(writer, HomingSeconds));

        static ReleaseGrab LetGo(GraphWriter writer) => Homecoming.LetGo(writer, writer.Get("ball"));

        static void FollowPasses(GraphWriter writer)
        {
            var digits = TimedGame.RoundBase.ToString().Length;
            var (from, value) = TimedGame.Changed(writer, "pass");
            var made = writer.Call(typeof(string), "Substring", new[] { typeof(int), typeof(int) }, value, 0, digits).result;
            var fuse = writer.Maths("Lerp", LongestFuse, ShortestFuse, writer.Times(writer.Subtract(writer.Get("hands"), 1f), 1f / (Hands - 1)));
            var burns = writer.When(writer.Both(writer.Get("running"), writer.IsMore(writer.Get("hands"), 0.5f)));
            writer.Flow(writer.InOrder(from, writer.Set("hands", writer.Subtract(TimedGame.Number(writer, made), (float)TimedGame.RoundBase)),
                writer.Set("heldAt", writer.Times(TimedGame.Number(writer, writer.Call(typeof(string), "Substring", new[] { typeof(int) }, value, digits).result), 0.001f)),
                writer.Set("limit", writer.Choose(writer.IsMore(writer.Get("hands"), 0.5f), writer.Plus(writer.Get("heldAt"), fuse), FirstFuse))), burns.enter);
            // RESET stores the round before the passes, so the board wrote its time while the last fuse still counted.
            var resting = writer.When(writer.Not(writer.Either(writer.Get("running"), writer.Either(writer.Get("won"), writer.Get("lost")))));
            writer.Flow(burns.ifFalse, resting.enter);
            writer.Flow(resting.ifTrue, TimedGame.Show(writer, "timeText", writer.OneDecimal(writer.Get("limit"), "")).assign);
            var isNews = writer.When(writer.IsMore(PassIsNews, writer.Subtract(TimedGame.Elapsed(writer), writer.Get("heldAt"))));
            writer.Flow(writer.InOrder(burns.ifTrue, SayWhoHasIt(writer)), isNews.enter);
            SoundGraphs.Play(writer, isNews.ifTrue, "ballSound", WorldSound.GateChime.Name, WorldSound.GateChime.Volume, 0f);

            var (fromBy, by) = TimedGame.Changed(writer, "by");
            writer.InOrder(fromBy, writer.Set("by", by));
            var (fromName, name) = TimedGame.Changed(writer, "name");
            var shown = writer.When(writer.Both(writer.Get("running"), writer.IsMore(writer.Get("hands"), 0.5f)));
            writer.Flow(writer.InOrder(fromName, writer.Set("name", name)), shown.enter);
            writer.InOrder(shown.ifTrue, SayWhoHasIt(writer));
        }

        static SetMember SayWhoHasIt(GraphWriter writer) =>
            TimedGame.Say(writer, TimedGame.Joined(writer, writer.Reading("Hands: ", writer.Get("hands"), $" of {Hands}, now "), writer.Get("name")));

        // Runs for the player who grabs it, on that player's copy alone.
        static void Pass(GraphWriter writer)
        {
            var grab = writer.Add(new OnGrab());
            writer.Feed(writer.Get("ball"), grab.banterHeldEvents);
            ValueOutput Mine(string part) => writer.Read(typeof(BSUser), part, writer.Add(new GetLocalUserInfo()).info);
            var players = writer.Add(new CountItems());
            writer.Feed(writer.Add(new GetUsers()).info, players.collection);
            var again = writer.Both(writer.IsMore(1.5f, players.count), writer.IsMore(writer.Subtract(SoundGraphs.Now(writer), writer.Get("grabbedAt")), AloneAgainAfter));
            var same = writer.Call(typeof(string), "Equals", new[] { typeof(string), typeof(string) }, null, writer.Get("by"), Mine("uid")).result;
            var inTime = writer.Both(writer.Both(writer.Get("running"), writer.Not(writer.Get("done"))), writer.IsMore(writer.Get("limit"), TimedGame.Elapsed(writer)));
            var counts = writer.When(writer.Both(inTime, writer.Either(writer.Not(same), again)));
            writer.Flow(grab.trigger, counts.enter);
            var after = writer.InOrder(counts.ifTrue, writer.Set("grabbedAt", SoundGraphs.Now(writer)), writer.Set("hands", writer.Plus(writer.Get("hands"), 1f)), writer.Set("by", Mine("uid")),
                TimedGame.Store(writer, "name", Mine("name")), TimedGame.Store(writer, "by", Mine("uid")), StorePass(writer, writer.Get("hands"), TimedGame.Elapsed(writer)));
            var all = writer.When(writer.IsMore(writer.Get("hands"), Hands - 0.5f));
            writer.Flow(after, all.enter);
            TimedGame.Win(writer, all.ifTrue);
        }

        // Every copy blinks and ticks faster as the fuse runs down, and pops the ball when a round is lost.
        static void Burn(GraphWriter writer, ControlOutput from)
        {
            const float slowest = 1.5f, fastest = 9f, highest = 1.9f;
            var share = SoundGraphs.Share(writer, 0f, LongestFuse, writer.Get("left"));
            var burning = writer.Both(writer.Get("running"), writer.Not(writer.Get("done")));
            var shown = writer.InOrder(from,
                writer.Set("beat", writer.Maths("Repeat", writer.Plus(writer.Get("beat"), writer.Product(SoundGraphs.FrameSeconds(writer), SoundGraphs.Mix(writer, fastest, slowest, share))), 1f)),
                writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get("glow"), writer.Both(burning, writer.IsMore(0.5f, writer.Get("beat")))),
                SoundGraphs.Volume(writer, "tick", writer.Choose(burning, WorldSound.PotatoTick.Volume, 0f)), SoundGraphs.Pitch(writer, "tick", SoundGraphs.Mix(writer, highest, 1f, share)));
            var ended = writer.When(writer.Both(writer.Get("wasBurning"), writer.Both(writer.Get("lost"), writer.Not(writer.Get("running")))));
            writer.Flow(shown, ended.enter);
            var popped = SoundGraphs.Play(writer, writer.InOrder(ended.ifTrue, writer.Set("wasBurning", false), writer.Call(typeof(ParticleSystem), "Play", Type.EmptyTypes, writer.Get("burst"))),
                "ballSound", WorldSound.PotatoPop.Name, WorldSound.PotatoPop.Volume);
            var keep = writer.Set("wasBurning", writer.Get("running"));
            writer.Flow(popped, keep.assign);
            writer.Flow(ended.ifFalse, keep.assign);
        }

        // Back on its stand after a pop and after RESET. A won round leaves it in the winner's hand.
        static void SendHome(GraphWriter writer, ControlOutput from)
        {
            var resting = writer.Not(writer.Either(writer.Get("running"), writer.Get("won")));
            var came = writer.When(writer.Both(resting, writer.Not(writer.Get("atRest"))));
            writer.Flow(from, came.enter);
            var due = writer.When(Homecoming.IsCalled(writer, "homeUntil"));
            var keep = writer.Set("atRest", resting);
            writer.Flow(writer.InOrder(came.ifTrue, CallHome(writer)), keep.assign);
            writer.Flow(came.ifFalse, keep.assign);
            writer.Flow(keep.assigned, due.enter);
            var fromHome = writer.Length(writer.Less(writer.Read(typeof(Transform), "position", writer.Read(typeof(GameObject), "transform", writer.Get("ball"))), writer.Get("home")));
            var isAway = writer.When(writer.IsMore(fromHome, OffStand));
            writer.Flow(due.ifTrue, isAway.enter);
            writer.InOrder(isAway.ifFalse, writer.Set("homeUntil", 0f));
            var handsAreOff = writer.When(Homecoming.HandsAreOff(writer, "homeUntil", HomingSeconds));
            writer.Flow(writer.InOrder(isAway.ifTrue, LetGo(writer)), handsAreOff.enter);
            var isFree = writer.When(writer.Both(TimedGame.Owns(writer, "sync"), writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", writer.Get("body")))));
            writer.Flow(handsAreOff.ifTrue, isFree.enter);
            TimedGame.PutBack(writer, isFree.ifTrue, writer.Get("body"), writer.Get("home"));
            var isLate = writer.When(Homecoming.OwnerIsLate(writer, "homeUntil", HomingSeconds));
            writer.Flow(isFree.ifFalse, isLate.enter);
            writer.InOrder(isLate.ifTrue, TimedGame.TakeOwnership(writer, "sync"));
        }
    }
}
