using System;
using BS;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Area 06: a ball that floats as high as its player hums, along a road drawn on a panel. The copy of whoever pressed START
    // moves the ball, and every copy works out the ring and the sound from where the ball is.
    public static class HumBall
    {
        const string RootName = "HumBall", Goal = "Hum to lift the ball";
        const float Limit = 60f, SecondsAlong = 20f, NearMetres = 15f;
        internal const float HalfRoad = 1.6f, Lowest = 0.72f, Lift = 1f, InFront = -0.17f, Radius = 0.08f;
        const float RoadMiddle = 0.5f, RoadSwing = 0.2f, RoadWaves = 1.5f;
        const float RingInner = 0.17f, RingOuter = 0.19f, InsideBy = 0.13f;
        // Microphones differ, so a level counts against the loudest this player has been, which slowly fades.
        const float LoudestAtFirst = 0.35f, LoudestFades = 0.02f, Heard = 0.05f, SilentFor = 4f;
        const float RisesPerSecond = 2.5f, SinksPerSecond = 0.9f, HomePerSecond = 2f, AskEvery = 0.5f;
        const float BaseHeight = 0.6f, PanelTop = 1.95f, HalfPanel = 1.95f;
        static readonly Vector3 Spot = new Vector3(27f, 0f, 24.4f);

        [MenuItem("Tools/Test Field/Experiments/Build Hum the Ball Home")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            root.SetPositionAndRotation(Spot, Quaternion.Euler(0f, ExperimentParts.FacingEastAreaEntrance, 0f));
            WorldSound.ImportAll();
            ExperimentParts.Part(root, "HumPanel", Panel(), FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Solid(root, "Base solid", new Vector3(0f, BaseHeight / 2f, -0.07f), new Vector3(2f * HalfPanel, BaseHeight, 0.54f));
            ExperimentParts.Solid(root, "Panel solid", new Vector3(0f, (BaseHeight + PanelTop) / 2f, 0.1f), new Vector3(2f * HalfPanel, PanelTop - BaseHeight, 0.2f));
            Print("Home", "HOME", HalfRoad, RoadHeight(1f) + 0.36f);
            Print("Loud", "LOUD", -HalfRoad, Lowest + Lift);
            Print("Soft", "SOFT", -HalfRoad + 0.45f, Lowest);

            var ball = ExperimentParts.Child(root, "Humming ball", new Vector3(-HalfRoad, Lowest, InFront));
            ExperimentParts.Part(ball.transform, "HumBall", Ball(), FacilityBuilder.MetalMaterial(), false);
            ContactShadows.AddTo(ball);
            ball.AddComponent<BSObjectId>();
            FacilityBuilder.Set(ball.AddComponent<BSSyncedObject>(), synced =>
            {
                foreach (var way in new[] { "takeOwnershipOnCollision", "takeOwnershipOnProximity", "takeOwnershipOnGrab" }) synced.FindProperty(way).boolValue = false;
                synced.FindProperty("resetAfterSeconds").floatValue = 0f;
            });
            var ring = ExperimentParts.Child(root, "Ring", new Vector3(-HalfRoad, RoadHeight(0f), InFront)).transform;
            ExperimentParts.Part(ring, "HumRing", Hoop(RingInner, RingOuter, 0.02f, ControlMeshes.Paint("steelLight"), true), FacilityBuilder.MetalMaterial(), false);
            var glow = ExperimentParts.Part(ring, "HumRingGlow", Hoop(RingInner - 0.004f, RingOuter + 0.004f, 0.026f, new Rect(0f, 0f, 1f, 1f), false), CourseGates.Glowing(), false);
            glow.SetActive(false);
            var board = TimedGame.Place(root, new Vector3(-3.6f, 0f, -0.3f), -12f, "HUM THE BALL HOME", "Press START and hum. Louder lifts the ball, softer lowers it.\nKeep it inside the ring all the way to HOME.",
                "Microphone on first. Whoever presses START does the humming.\nSHOWS: a world reads how loud your own voice is, never the words,\nand a sound that comes from one place.");

            var variables = ExperimentParts.Run(ExperimentParts.Child(root, "Game", Vector3.zero), Graph());
            TimedGame.Tell(variables, "hum", board, Limit, 1);
            variables.Set("ball", ball.transform);
            variables.Set("sync", ball.GetComponent<BSSyncedObject>());
            variables.Set("ring", ring);
            variables.Set("glow", glow);
            foreach (var number in new[] { "along", "height", "level", "share", "off", "hum", "heardAt", "askedAt" }) variables.Set(number, 0f);
            variables.Set("loudest", LoudestAtFirst);
            variables.Set("by", "");
            foreach (var flag in new[] { "burning", "inside" }) variables.Set(flag, false);
            variables.Set("sound", WorldSound.HoverBall.SourceOn(ball.transform, "Ball sound", Vector3.zero));

            void Print(string name, string words, float across, float height) =>
                ExperimentParts.Words(root, name, words, 0.9f, ExperimentParts.OffWhite, new Vector3(across, height, BoardMeshes.WordsDepth), new Vector2(0.4f, 0.12f), TextAlignmentOptions.Center);
        });

        [MenuItem("Tools/Test Field/Experiments/Refresh Hum the Ball Home")]
        public static void Refresh() => Graph();

        static float RoadHeight(float share) => Lowest + Lift * (RoadMiddle - RoadSwing * Mathf.Cos(2f * Mathf.PI * RoadWaves * share));

        // One housing from the floor to the panel's top, its foot reaching forward under the ball.
        static MeshDraft Panel()
        {
            Rect dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel"), amber = ControlMeshes.Paint("amber");
            const int Points = 72;
            const float border = 0.04f, faceFrom = BaseHeight + 0.03f, faceTop = PanelTop - border, step = 2f * HalfRoad / Points, line = 0.012f;
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(new Vector3(0f, PanelTop / 2f, 0.1f), new Vector3(2f * HalfPanel, PanelTop, 0.2f), 0.012f, (_, __) => white);
            draft.ChamferedBox(new Vector3(0f, BaseHeight / 2f, -0.17f), new Vector3(2f * HalfPanel, BaseHeight, 0.34f), 0.012f, (_, __) => white);
            draft.ChamferedBox(new Vector3(0f, 0.05f, -0.15f), new Vector3(2f * HalfPanel + 0.004f, 0.1f, 0.384f), 0.004f, (_, __) => dark);
            BoardMeshes.Face(draft, new Vector3(0f, (faceFrom + faceTop) / 2f, 0f), new Vector2(2f * (HalfPanel - border), faceTop - faceFrom), _ => dark);
            draft.ChamferedBox(new Vector3(0f, BaseHeight, -0.17f), new Vector3(2f * (HalfPanel - border), 0.008f, 0.27f), 0.003f, (_, __) => dark);
            for (var point = 0; point < Points; point++)
                draft.Patch(new[] { On(point, -line), On(point, line), On(point + 1, line), On(point + 1, -line) }, Vector3.back, amber);
            draft.Placement = Matrix4x4.TRS(new Vector3(HalfRoad, RoadHeight(1f), BoardMeshes.WordsDepth), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            draft.Turned(new[] { new Vector2(RingOuter + 0.02f, 0f), new Vector2(RingOuter + 0.05f, 0f) }, 48, amber);
            draft.Placement = Matrix4x4.Translate(new Vector3(-HalfRoad, BaseHeight, InFront));
            draft.Turned(new[] { new Vector2(0.075f, 0f), new Vector2(0.075f, 0.045f), new Vector2(0.066f, 0.045f), new Vector2(0.045f, 0.02f), new Vector2(0f, 0.02f) }, 32, ControlMeshes.Paint("steelLight"));
            draft.Placement = Matrix4x4.identity;
            return draft;

            // Square to the road at each point, so its line keeps one width.
            Vector3 On(int point, float aside)
            {
                Vector3 At(float place) => new Vector3(-HalfRoad + place * step, RoadHeight(place / Points), BoardMeshes.WordsDepth);
                var way = (At(point + 0.5f) - At(point - 0.5f)).normalized;
                return At(point) + new Vector3(-way.y, way.x, 0f) * aside;
            }
        }

        static MeshDraft Ball()
        {
            const float band = 0.012f, proud = Radius + 0.002f;
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.Sphere(Vector3.zero, Radius, 32, 20, ControlMeshes.Paint("steelLight"));
            draft.Turned(new[] { new Vector2(proud - 0.006f, -band), new Vector2(proud, -band + 0.002f), new Vector2(proud, band - 0.002f), new Vector2(proud - 0.006f, band) }, 40, ControlMeshes.Paint("amber"));
            return draft;
        }

        static MeshDraft Hoop(float inner, float outer, float deep, Rect uv, bool metal)
        {
            var draft = new MeshDraft();
            if (metal) draft.StartMetal();
            draft.Placement = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
            draft.Turned(new[] { new Vector2(inner, -deep / 2f), new Vector2(outer, -deep / 2f), new Vector2(outer, deep / 2f), new Vector2(inner, deep / 2f), new Vector2(inner, -deep / 2f) }, 48, uv);
            draft.Placement = Matrix4x4.identity;
            return draft;
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/HumBall.asset");
            TimedGame.Rules(writer, Goal);
            TakeTurn(writer);
            var shown = ShowRing(writer, Resting.Frames(writer, NearMetres, writer.Either(writer.Get("running"), writer.IsMore(writer.Get("hum"), 0f))));
            var hums = writer.When(writer.Both(writer.Get("burning"), writer.Call(typeof(string), "Equals", new[] { typeof(string), typeof(string) }, null, writer.Get("by"), MyId(writer)).result));
            writer.Flow(shown, hums.enter);
            Hum(writer, hums.ifTrue);
            SinkHome(writer, hums.ifFalse);
            return writer.Save();
        }

        static ValueOutput MyId(GraphWriter writer) => writer.Read(typeof(BSUser), "uid", writer.Add(new GetLocalUserInfo()).info);

        static void TakeTurn(GraphWriter writer)
        {
            var click = writer.Add(new OnClick());
            writer.Feed(writer.Get("startButton"), click.banterPlayerEvents);
            writer.InOrder(click.trigger, writer.Set("by", MyId(writer)), writer.Set("along", 0f), writer.Set("height", 0f), writer.Set("loudest", LoudestAtFirst),
                writer.Set("heardAt", SoundGraphs.Now(writer)), TimedGame.Store(writer, "by", MyId(writer)), TimedGame.TakeOwnership(writer, "sync"));
            var (from, by) = TimedGame.Changed(writer, "by");
            writer.InOrder(from, writer.Set("by", by));
        }

        static ValueOutput BallAt(GraphWriter writer, string axis) => writer.Read(typeof(Vector3), axis, writer.Read(typeof(Transform), "localPosition", writer.Get("ball")));

        static ValueOutput RoadAt(GraphWriter writer, ValueOutput share) => writer.Plus(Lowest + Lift * RoadMiddle, writer.Times(writer.Maths("Cos", writer.Times(share, 2f * Mathf.PI * RoadWaves)), -Lift * RoadSwing));

        static SetMember PutAt(GraphWriter writer, string thing, ValueOutput across, ValueOutput height) => writer.Write(typeof(Transform), "localPosition", writer.Get(thing),
            writer.Sum(writer.Scaled(Vector3.right, across), writer.Scaled(Vector3.up, height), Vector3.forward * InFront));

        static ControlOutput ShowRing(GraphWriter writer, ControlOutput from)
        {
            const float lowPitch = 0.8f, highPitch = 1.6f, easePerSecond = 3f;
            var lift = SoundGraphs.Share(writer, Lowest, Lowest + Lift, BallAt(writer, "y"));
            return writer.InOrder(from, writer.Set("burning", writer.Both(writer.Get("running"), writer.Not(writer.Get("done")))),
                writer.Set("share", SoundGraphs.Share(writer, -HalfRoad, HalfRoad, BallAt(writer, "x"))),
                PutAt(writer, "ring", BallAt(writer, "x"), RoadAt(writer, writer.Get("share"))),
                writer.Set("off", writer.Subtract(BallAt(writer, "y"), RoadAt(writer, writer.Get("share")))),
                writer.Set("inside", writer.IsMore(InsideBy, writer.Maths("Abs", writer.Get("off")))),
                writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get("glow"), writer.Both(writer.Get("burning"), writer.Get("inside"))),
                SoundGraphs.Ease(writer, "hum", writer.Choose(writer.Get("burning"), 1f, 0f), easePerSecond),
                SoundGraphs.Volume(writer, "sound", writer.Times(writer.Get("hum"), WorldSound.HoverBall.Volume)), SoundGraphs.Pitch(writer, "sound", SoundGraphs.Mix(writer, lowPitch, highPitch, lift)));
        }

        // Only for the player whose turn it is, on their own copy.
        static void Hum(GraphWriter writer, ControlOutput from)
        {
            var voice = writer.Maths("Sqrt", writer.Maths("Clamp", writer.Add(new GetVoiceVolume()).volume, 0f, 1f));
            var wanted = writer.Over(writer.Get("level"), writer.Get("loudest"));
            var pace = writer.Choose(writer.IsMore(wanted, writer.Get("height")), RisesPerSecond, SinksPerSecond);
            var frame = writer.Read(typeof(Time), "deltaTime");
            var moved = writer.InOrder(from, writer.Set("level", voice),
                writer.Set("loudest", writer.Maths("Max", writer.Get("level"), writer.Maths("MoveTowards", writer.Get("loudest"), LoudestAtFirst, writer.Times(frame, LoudestFades)))),
                writer.Set("heardAt", writer.Choose(writer.IsMore(writer.Get("level"), Heard), SoundGraphs.Now(writer), writer.Get("heardAt"))),
                writer.Set("height", writer.Maths("MoveTowards", writer.Get("height"), wanted, writer.Product(frame, pace))),
                writer.Set("along", writer.Maths("Clamp", writer.Plus(writer.Get("along"), writer.Choose(writer.Get("inside"), writer.Times(frame, 1f / SecondsAlong), 0f)), 0f, 1f)),
                PutAt(writer, "ball", SoundGraphs.Mix(writer, -HalfRoad, HalfRoad, writer.Get("along")), SoundGraphs.Mix(writer, Lowest, Lowest + Lift, writer.Get("height"))),
                TimedGame.Say(writer, writer.Choose(writer.IsMore(writer.Subtract(SoundGraphs.Now(writer), writer.Get("heardAt")), SilentFor), "No voice yet. Turn your microphone on",
                    writer.Choose(writer.Get("inside"), "That's it, hold it", writer.Choose(writer.IsMore(writer.Get("off"), 0f), "Softer", "Louder")))));
            var home = writer.When(writer.IsMore(writer.Get("along"), 0.999f));
            writer.Flow(moved, home.enter);
            TimedGame.Win(writer, home.ifTrue);

            var asks = writer.When(writer.Both(writer.Not(TimedGame.Owns(writer, "sync")), writer.IsMore(writer.Subtract(SoundGraphs.Now(writer), writer.Get("askedAt")), AskEvery)));
            writer.Flow(home.ifFalse, asks.enter);
            writer.InOrder(asks.ifTrue, writer.Set("askedAt", SoundGraphs.Now(writer)), TimedGame.TakeOwnership(writer, "sync"));
        }

        // Whoever owns the ball lets it sink back to its cup, unless it has just come home.
        static void SinkHome(GraphWriter writer, ControlOutput from)
        {
            var due = writer.When(writer.Both(TimedGame.Owns(writer, "sync"), writer.Not(writer.Either(writer.Get("running"), writer.Get("won")))));
            writer.Flow(from, due.enter);
            writer.Flow(due.ifTrue, writer.Write(typeof(Transform), "localPosition", writer.Get("ball"), writer.Call(typeof(Vector3), "MoveTowards", new[] { typeof(Vector3), typeof(Vector3), typeof(float) }, null,
                writer.Read(typeof(Transform), "localPosition", writer.Get("ball")), new Vector3(-HalfRoad, Lowest, InFront), writer.Times(writer.Read(typeof(Time), "deltaTime"), HomePerSecond)).result).assign);
        }
    }
}
