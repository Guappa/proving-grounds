using System.Collections.Generic;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using BS;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Area 02: a catapult that throws whatever lies in its cup, a player's own item too, at three rings. The cup stands still
    // and the frame turns about it, so aiming never shakes out what lies in it.
    public static class CatapultGolf
    {
        const string RootName = "CatapultGolf", Throws = "throws", Watches = "watches", Moves = "moves";
        const float Limit = 90f;
        const float CupHeight = 0.8f, CupRadius = 0.24f, PivotAhead = 0.95f, PivotHeight = 0.78f, FrameHalf = 0.32f;
        const float LiftDegrees = 35f, DegreesAStep = 4f, SlowestThrow = 6f, SpeedAStep = 0.75f, TurnStepsASecond = 5f;
        internal const float SwingDegrees = 80f, SwingSeconds = 0.12f, RestsFrom = 0.5f, ReturnSeconds = 1.2f, SettlesWithin = 0.5f;
        // A shot that a late joiner hears of is long over.
        const float ShotIsNews = 3f, BackAfter = 3f, AboveCup = 0.16f;
        // How long a throw waits for a thing at rest to come free.
        const float ThrowsWithin = 1.5f;
        const float RingRadius = 0.62f, RingWire = 0.03f;
        const int Rings = 3, MostAim = 5, MostPower = 10, FirstPower = 5;
        static readonly Vector3 Spot = new Vector3(-18.6f, 0f, 27f), CupMiddle = new Vector3(0f, CupHeight + 0.15f, 0f), CupReach = new Vector3(0.24f, 0.22f, 0.24f);
        // How far off each ring stands, how high its middle is and how many degrees to the right. Each lies on the way of a throw
        // the steps can make.
        static readonly (float Away, float Height, float Aside)[] Greens = { (5f, 1.72f, -12f), (10f, 2.13f, 8f), (13.5f, 2.16f, -4f) };

        [MenuItem("Tools/Test Field/Experiments/Build Catapult Golf")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            root.SetPositionAndRotation(Spot, Quaternion.Euler(0f, 270f, 0f));
            WorldSound.ImportAll();
            ExperimentParts.Part(root, "CatapultTurntable", Turntable(), FacilityBuilder.MetalMaterial(), true);
            Cup(root);
            var frame = ExperimentParts.Child(root, "Frame", Vector3.zero).transform;
            ExperimentParts.Part(frame, "CatapultFrame", Frame(), FacilityBuilder.MetalMaterial(), false);
            foreach (var side in new[] { -1f, 1f })
                ExperimentParts.Solid(frame, "Side solid", new Vector3(side * FrameHalf, PivotHeight / 2f, 0.75f), new Vector3(0.1f, PivotHeight, 1.1f));
            var arm = ExperimentParts.Child(frame, "Arm", new Vector3(0f, PivotHeight, PivotAhead)).transform;
            ExperimentParts.Part(arm, "CatapultArm", Arm(), FacilityBuilder.MetalMaterial(), false);
            OutlineShadows.AddTo(frame.gameObject);
            var ball = Ball(root);
            var greens = Greens.Select((green, index) => Ring(root, index, green)).ToArray();

            var bench = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TestField/Prefabs/TestBench.prefab"), root);
            bench.transform.SetPositionAndRotation(new Vector3(-14.2f, 0f, 22.4f), Quaternion.identity);
            var board = TimedGame.Place(root, new Vector3(4f, 0f, -1.6f), 0f, "CATAPULT GOLF", "Lay an item of your own, or the ball, in the cup. Press FIRE.\nSend it through all three rings before the time is up.",
                "Set aim and power first. What you fire comes back by itself.\nSHOWS: a player's own item obeys this world's gravity, weight and walls, and everyone sees it fly.");
            const float step = 0.18f;
            var across = new[] { -2f * step, -step, 0f, step, 2f * step };
            var console = ControlParts.Console(root, "AimConsole", new Vector3(-2.1f, 0f, -0.1f), 1.06f, across);
            var (power, aim) = ExperimentParts.Readout(root, "Aim readout", new Vector3(-2.1f, 0f, 0.9f), 0f, "POWER", FirstPower.ToString(), "Aim: straight ahead");

            var variables = ExperimentParts.Run(ExperimentParts.Child(root, "Game", Vector3.zero), Graph());
            TimedGame.Tell(variables, "golf", board, Limit, 1);
            SharedMarks.Tell(variables, root, greens.Select(green => green.Glow), WorldSound.SecretFound);
            foreach (var ((name, label, paint, icon), index) in new[]
                     {
                         ("left", "LEFT", "steelLight", ControlMeshes.Icon.Plain), ("right", "RIGHT", "steelLight", ControlMeshes.Icon.Plain), ("fire", "FIRE", "amber", ControlMeshes.Icon.StartStop),
                         ("softer", "SOFTER", "steelLight", ControlMeshes.Icon.Plain), ("harder", "HARDER", "steelLight", ControlMeshes.Icon.Plain),
                     }.Select((item, index) => (item, index)))
            {
                var button = ControlParts.Button(console, name, label, across[index], paint, icon);
                variables.Set(name + "Button", button.Target);
                variables.Set(name + "Cap", button.Cap);
            }
            variables.Set("powerText", power);
            variables.Set("aimText", aim);
            variables.Set("frame", frame);
            variables.Set("arm", arm);
            variables.Set("cup", root.TransformPoint(CupMiddle));
            variables.Set("back", root.TransformPoint(Vector3.up * (CupHeight + AboveCup)));
            variables.Set("thing", ball.GetComponent<Collider>());
            variables.Set("ballSync", ball.GetComponent<BSSyncedObject>());
            variables.Set("rings", greens.Select(green => green.Middle).ToList());
            foreach (var flag in new[] { "found", "watching" }) variables.Set(flag, false);
            foreach (var number in new[] { "aim", "aimShown", "since", "throwUntil" }) variables.Set(number, 0f);
            variables.Set("power", (float)FirstPower);
            variables.Set("swungAt", -100f);
            variables.Set("was", Vector3.zero);
            foreach (var sound in new[] { WorldSound.CatapultFire, WorldSound.CatapultLoad }) SoundGraphs.GiveTakes(variables, sound.Name, sound);
            variables.Set("catapultSound", WorldSound.CatapultFire.SourceOn(root, "Catapult sound", new Vector3(0f, PivotHeight, PivotAhead)));
        });

        [MenuItem("Tools/Test Field/Experiments/Refresh Catapult Golf")]
        public static void Refresh() => Graph();

        static MeshDraft Metal()
        {
            var draft = new MeshDraft();
            draft.StartMetal();
            return draft;
        }

        // Printed on the floor, so nobody trips on it, with the post that carries the cup. Its flat top shows while the arm is up.
        static MeshDraft Turntable()
        {
            Rect dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel"), amber = ControlMeshes.Paint("amber");
            const float radius = 1.55f, thick = 0.008f, line = 0.05f, foot = 0.17f, post = 0.07f, top = CupHeight - 0.06f, head = post + 0.05f;
            var draft = Metal();
            draft.Turned(new[] { new Vector2(radius, 0f), new Vector2(radius, thick), new Vector2(radius - line, thick) }, 64, amber);
            draft.Turned(new[] { new Vector2(radius - line, thick), new Vector2(foot, thick) }, 64, dark);
            draft.Turned(new[]
            {
                new Vector2(foot, thick), new Vector2(foot, 0.035f), new Vector2(foot - 0.01f, 0.045f), new Vector2(post + 0.012f, 0.06f), new Vector2(post, 0.075f), new Vector2(post, top - 0.05f),
                new Vector2(head, top - 0.008f), new Vector2(head, top - 0.003f), new Vector2(head - 0.003f, top), new Vector2(0f, top),
            }, 32, white);
            return draft;
        }

        // What an item lies in while the arm waits under it: a bowl with its front lip low, for things fly out that way.
        static void Cup(Transform root)
        {
            ExperimentParts.Solid(root, "Post solid", Vector3.up * (CupHeight / 2f - 0.05f), new Vector3(0.14f, CupHeight - 0.1f, 0.14f));
            CupSolids(root, CupHeight, CupRadius, 0.1f, 0.05f);
        }

        // Boxes that keep a thing in a round cup, its floor's top at `height`.
        internal static void CupSolids(Transform root, float height, float radius, float wall, float frontWall)
        {
            const float floor = 0.03f, thick = 0.03f;
            var corner = radius * 0.72f;
            ExperimentParts.Solid(root, "Cup floor", Vector3.up * (height - floor / 2f), new Vector3(2f * corner, floor, 2f * corner));
            foreach (var (name, across, along, tall) in new[] { ("Cup left", -1f, 0f, wall), ("Cup right", 1f, 0f, wall), ("Cup back", 0f, -1f, wall), ("Cup front", 0f, 1f, frontWall) })
                ExperimentParts.Solid(root, name, new Vector3(across * corner, height + tall / 2f - floor, along * corner), new Vector3(across == 0f ? 2f * corner : thick, tall, along == 0f ? 2f * corner : thick));
        }

        static MeshDraft Frame()
        {
            Rect dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel"), amber = ControlMeshes.Paint("amber"), light = ControlMeshes.Paint("steelLight");
            const float rail = 0.09f, low = 0.02f, back = -0.42f, front = 1.42f, bevel = 0.01f;
            var draft = Metal();
            foreach (var side in new[] { -1f, 1f })
            {
                draft.ChamferedBox(new Vector3(side * FrameHalf, low + rail / 2f, (back + front) / 2f), new Vector3(rail, rail, front - back), bevel, (_, __) => white);
                foreach (var foot in new[] { PivotAhead - 0.42f, PivotAhead + 0.38f })
                    draft.Tube(new Vector3(side * FrameHalf, low + rail / 2f, foot), new Vector3(side * FrameHalf, PivotHeight, PivotAhead), 0.03f, 16, dark);
                draft.ChamferedBox(new Vector3(side * FrameHalf, PivotHeight, PivotAhead), new Vector3(0.08f, 0.13f, 0.13f), 0.012f, (_, __) => amber);
            }
            foreach (var along in new[] { back + rail / 2f, front - rail / 2f })
                draft.ChamferedBox(new Vector3(0f, low + rail / 2f, along), new Vector3(2f * FrameHalf - rail + 0.02f, rail - 0.02f, rail - 0.02f), bevel, (_, __) => dark);
            draft.Rod(new Vector3(-FrameHalf - 0.07f, PivotHeight, PivotAhead), new Vector3(FrameHalf + 0.07f, PivotHeight, PivotAhead), 0.022f, 20, light);
            return draft;
        }

        // Seen from its pivot, lying back with the bowl at the cup's place and the weight ahead.
        static MeshDraft Arm()
        {
            Rect dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel"), amber = ControlMeshes.Paint("amber");
            const float beam = 0.07f, weightAhead = 0.3f, bowlFloor = CupHeight - PivotHeight - 0.03f, rim = bowlFloor + 0.1f, wall = 0.012f;
            var draft = Metal();
            const float from = -PivotAhead + CupRadius - 0.006f, tongueFrom = -PivotAhead + 0.125f, tongueTo = from + 0.2f;
            draft.ChamferedBox(new Vector3(0f, 0f, (from + weightAhead) / 2f), new Vector3(beam, beam, weightAhead - from), 0.01f, (_, __) => white);
            // Carries the bowl from below, clear of the post's head.
            draft.ChamferedBox(new Vector3(0f, bowlFloor - 0.034f, (tongueFrom + tongueTo) / 2f), new Vector3(beam + 0.03f, 0.03f, tongueTo - tongueFrom), 0.006f, (_, __) => dark);
            draft.ChamferedBox(Vector3.zero, new Vector3(0.12f, 0.12f, 0.14f), 0.012f, (_, __) => dark);
            draft.ChamferedBox(new Vector3(0f, -0.06f, weightAhead), new Vector3(0.36f, 0.3f, 0.24f), 0.02f, (_, __) => amber);
            draft.Placement = Matrix4x4.Translate(Vector3.back * PivotAhead);
            draft.Turned(new[]
            {
                new Vector2(0f, bowlFloor - 0.02f), new Vector2(CupRadius * 0.7f, bowlFloor - 0.02f), new Vector2(CupRadius, bowlFloor + 0.03f), new Vector2(CupRadius, rim), new Vector2(CupRadius - wall, rim),
                new Vector2(CupRadius - wall, bowlFloor + 0.035f), new Vector2(CupRadius * 0.7f - 0.004f, bowlFloor), new Vector2(0f, bowlFloor),
            }, 40, dark);
            draft.Placement = Matrix4x4.identity;
            return draft;
        }

        static GameObject Ball(Transform root)
        {
            const float radius = 0.11f, kilograms = 1f, band = 0.018f, proud = radius + 0.002f;
            var ball = VaultHeist.Loose(root, "Ball for the catapult", kilograms, BSGrabType.Ball, radius, true, made => made.AddComponent<SphereCollider>().radius = radius);
            ball.transform.localPosition = Vector3.up * (CupHeight + radius);
            var draft = Metal();
            draft.Sphere(Vector3.zero, radius, 32, 20, ControlMeshes.Paint("steelLight"));
            draft.Turned(new[] { new Vector2(radius - 0.003f, -band), new Vector2(proud, -band + 0.002f), new Vector2(proud, band - 0.002f), new Vector2(radius - 0.003f, band) }, 32, ControlMeshes.Paint("amber"));
            return VaultHeist.Finish(ball, "CatapultBall", draft, kilograms, new Vector3(0f, 0.045f, -0.102f), Quaternion.Euler(24f, 0f, 0f));
        }

        static (Transform Middle, GameObject Glow) Ring(Transform root, int index, (float Away, float Height, float Aside) green)
        {
            const int around = 40, solids = 12;
            const float post = 0.035f, plate = 0.26f;
            Rect dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel");
            var turn = Quaternion.Euler(0f, green.Aside, 0f);
            var ring = ExperimentParts.Child(root, $"Ring {index + 1}", turn * Vector3.forward * green.Away, green.Aside).transform;
            var foot = green.Height - RingRadius;
            var draft = Metal();
            Circle(draft, RingRadius, RingWire, around, white, green.Height);
            draft.Turned(new[] { new Vector2(0.24f, 0f), new Vector2(0.24f, 0.016f), new Vector2(0.234f, 0.022f), new Vector2(post + 0.014f, 0.03f), new Vector2(post, 0.045f), new Vector2(post, foot) }, 32, dark);
            var top = green.Height + RingRadius + RingWire + plate / 2f - 0.01f;
            draft.ChamferedBox(Vector3.up * top, new Vector3(plate, plate, 0.04f), 0.008f, (_, __) => dark);
            ExperimentParts.Part(ring, $"CatapultRing{index + 1}", draft, FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Words(ring, "Number", (index + 1).ToString(), 2f, ExperimentParts.OffWhite, new Vector3(0f, top, -0.022f), new Vector2(plate, plate), TextAlignmentOptions.Center);
            ExperimentParts.Solid(ring, "Post solid", Vector3.up * (foot / 2f), new Vector3(2f * post, foot, 2f * post));
            for (var part = 0; part < solids; part++)
            {
                var roll = Quaternion.Euler(0f, 0f, 360f * part / solids);
                ExperimentParts.Solid(ring, "Rim solid", Vector3.up * green.Height + roll * Vector3.up * RingRadius, new Vector3(2f * RingRadius * Mathf.Tan(Mathf.PI / solids), 2f * RingWire, 2f * RingWire));
                ring.GetChild(ring.childCount - 1).localRotation = roll;
            }
            var light = new MeshDraft();
            Circle(light, RingRadius - RingWire, 0.014f, around, new Rect(0f, 0f, 1f, 1f), 0f);
            var middle = ExperimentParts.Child(ring, "Middle", Vector3.up * green.Height).transform;
            var glow = ExperimentParts.Part(middle, "CatapultRingGlow", light, CourseGates.Glowing(), false);
            glow.name = "Glow";
            return (middle, glow);
        }

        static void Circle(MeshDraft draft, float radius, float wire, int around, Rect paint, float height)
        {
            Vector3 At(int part) => new Vector3(radius * Mathf.Sin(2f * Mathf.PI * part / around), height + radius * Mathf.Cos(2f * Mathf.PI * part / around), 0f);
            draft.Loop(Enumerable.Range(0, around).Select(At).ToArray(), wire, 10, paint);
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/CatapultGolf.asset");
            var playing = TimedGame.Rules(writer, "Three rings to go, in any order", SharedMarks.StartAgain(writer));
            SharedMarks.Follow(writer, Rings, "Rings: ", WorldSound.SecretFound, ring => writer.Read(typeof(Transform), "position", writer.Item(writer.Get("rings"), ring)));
            SharedMarks.Judge(writer, playing, Rings);
            // Aim is stored from 0 up, as a device's language may write a minus sign its own way.
            Setting(writer, "aim", "left", "right", -MostAim, MostAim, MostAim);
            Setting(writer, "power", "softer", "harder", 1, MostPower, 0);
            Fire(writer);
            Throw(writer);
            Watch(writer);
            Move(writer);
            return writer.Save();
        }

        static ControlOutput Pressed(GraphWriter writer, string button)
        {
            ControlParts.SinkWhenPressed(writer, button + "Button", button + "Cap");
            var click = writer.Add(new OnClick());
            writer.Feed(writer.Get(button + "Button"), click.banterPlayerEvents);
            return click.trigger;
        }

        static void Setting(GraphWriter writer, string name, string down, string up, float least, float most, float storedAbove)
        {
            foreach (var (button, step) in new[] { (down, -1f), (up, 1f) })
                writer.Flow(Pressed(writer, button), TimedGame.Store(writer, name, writer.Reading("", writer.Plus(writer.Maths("Clamp", writer.Plus(writer.Get(name), step), least, most), storedAbove), "")).inputTrigger);
            var (from, value) = TimedGame.Changed(writer, name);
            SoundGraphs.Play(writer, writer.InOrder(from, writer.Set(name, writer.Plus(TimedGame.Number(writer, value), -storedAbove)), Resting.Begin(writer, Moves), ShowSettings(writer, "powerText", writer.Reading("", writer.Get("power"), "")), ShowSettings(writer, "aimText", AimWords(writer))),
                "catapultSound", WorldSound.CatapultLoad.Name, WorldSound.CatapultLoad.Volume);
        }

        static SetMember ShowSettings(GraphWriter writer, string text, ValueOutput words) => writer.Write(typeof(TMP_Text), "text", writer.Get(text), words);

        static ValueOutput AimWords(GraphWriter writer)
        {
            var degrees = writer.Times(writer.Maths("Abs", writer.Get("aim")), DegreesAStep);
            return writer.Choose(writer.IsMore(0.5f, writer.Maths("Abs", writer.Get("aim"))), "Aim: straight ahead",
                writer.Choose(writer.IsMore(writer.Get("aim"), 0f), writer.Reading("Aim: ", degrees, "° right"), writer.Reading("Aim: ", degrees, "° left")));
        }

        // A synced thing lies fixed until its owner claims it, and the ball starts out owned but never claimed.
        static void Fire(GraphWriter writer)
        {
            writer.Flow(Pressed(writer, "fire"), TimedGame.Store(writer, "shot", TimedGame.Milliseconds(writer, "", TimedGame.Now(writer))).inputTrigger);
            var (from, value) = TimedGame.Changed(writer, "shot");
            var isNews = writer.When(writer.IsMore(ShotIsNews, writer.Maths("Abs", writer.Subtract(TimedGame.Now(writer), writer.Times(TimedGame.Number(writer, value), 0.001f)))));
            writer.Flow(from, isNews.enter);
            var heard = SoundGraphs.Play(writer, writer.InOrder(isNews.ifTrue, writer.Set("swungAt", SoundGraphs.Now(writer)), writer.Set("throwUntil", writer.Plus(SoundGraphs.Now(writer), ThrowsWithin)), Resting.Begin(writer, Moves), Resting.Begin(writer, Throws)),
                "catapultSound", WorldSound.CatapultFire.Name, WorldSound.CatapultFire.Volume);
            var owns = writer.When(writer.Call(typeof(BSSyncedObject), "_DoIOwn", System.Type.EmptyTypes, writer.Get("ballSync")).result);
            writer.Flow(heard, owns.enter);
            writer.InOrder(owns.ifTrue, writer.Call(typeof(BSSyncedObject), "_TakeOwnership", System.Type.EmptyTypes, writer.Get("ballSync")));
        }

        // Every copy tries, and only the owner's body is free to move.
        static void Throw(GraphWriter writer)
        {
            var due = Resting.FramesWhile(writer, Throws, writer.IsMore(writer.Get("throwUntil"), SoundGraphs.Now(writer)));
            const int things = ~(1 << LayerPanels.BodyLayer | 1 << LayerPanels.HandLayer);
            var search = writer.Call(typeof(Physics), "OverlapBox", new[] { typeof(Vector3), typeof(Vector3), typeof(Quaternion), typeof(int), typeof(QueryTriggerInteraction) },
                null, writer.Get("cup"), CupReach, Quaternion.identity, things, QueryTriggerInteraction.Ignore);
            var each = writer.Add(new ForEach());
            writer.Feed(search.result, each.collection);
            writer.Flow(writer.InOrder(due, writer.Set("found", false), search), each.enter);

            var body = writer.Read(typeof(Collider), "attachedRigidbody", each.currentItem);
            var loose = writer.Add(new NullCheck());
            writer.Feed(body, loose.input);
            writer.Flow(each.body, loose.enter);
            var free = writer.When(writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", body)));
            writer.Flow(loose.ifNotNull, free.enter);
            var release = writer.Add(new ReleaseGrab());
            writer.Feed(writer.Read(typeof(Component), "gameObject", body), release.target);
            var way = writer.Call(typeof(Transform), "TransformDirection", new[] { typeof(Vector3) }, writer.Get("frame"), Quaternion.Euler(-LiftDegrees, 0f, 0f) * Vector3.forward).result;
            writer.InOrder(free.ifTrue, release, writer.Write(typeof(Rigidbody), "linearVelocity", body, writer.Scaled(way, writer.Plus(writer.Times(writer.Get("power"), SpeedAStep), SlowestThrow))),
                writer.Set("thing", each.currentItem), writer.Set("was", writer.Read(typeof(Rigidbody), "worldCenterOfMass", body)), writer.Set("found", true));

            var threw = writer.When(writer.Get("found"));
            writer.Flow(each.exit, threw.enter);
            writer.InOrder(threw.ifTrue, writer.Set("throwUntil", 0f), writer.Set("watching", true), writer.Set("since", SoundGraphs.Now(writer)), Resting.Begin(writer, Watches));
        }

        // The thrower's copy alone looks for a ring the thing went through, then lays it back in the cup.
        static void Watch(GraphWriter writer)
        {
            var watching = Resting.FramesWhile(writer, Watches, writer.Get("watching"));
            // An item can be put away in mid-air.
            var there = writer.Add(new NullCheck());
            writer.Feed(writer.Get("thing"), there.input);
            writer.Flow(watching, there.enter);
            writer.Flow(there.ifNull, writer.Set("watching", false).assign);

            var body = writer.Read(typeof(Collider), "attachedRigidbody", writer.Get("thing"));
            var spot = writer.Read(typeof(Rigidbody), "worldCenterOfMass", body);
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get("rings"), each.collection);
            writer.Flow(there.ifNotNull, each.enter);
            ValueOutput Seen(ValueOutput place) => writer.Call(typeof(Transform), "InverseTransformPoint", new[] { typeof(Vector3) }, each.currentItem, place).result;
            var crossed = writer.Both(writer.IsMore(0f, writer.Read(typeof(Vector3), "z", Seen(writer.Get("was")))), writer.Not(writer.IsMore(0f, writer.Read(typeof(Vector3), "z", Seen(spot)))));
            var counts = writer.Both(writer.Both(writer.Get("running"), writer.Not(writer.Get("done"))), writer.Not(SharedMarks.IsMade(writer, each.currentIndex)));
            var through = writer.When(writer.Both(counts, writer.Both(crossed, writer.IsMore(RingRadius, writer.Length(Seen(spot))))));
            writer.Flow(each.body, through.enter);
            SharedMarks.Make(writer, through.ifTrue, each.currentIndex);

            var over = writer.When(writer.IsMore(writer.Subtract(SoundGraphs.Now(writer), writer.Get("since")), BackAfter));
            writer.Flow(writer.InOrder(each.exit, writer.Set("was", spot)), over.enter);
            var mine = writer.When(writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", body)));
            writer.Flow(writer.InOrder(over.ifTrue, writer.Set("watching", false)), mine.enter);
            TimedGame.PutBack(writer, mine.ifTrue, body, writer.Get("back"));
        }

        static void Move(GraphWriter writer)
        {
            var since = writer.Subtract(SoundGraphs.Now(writer), writer.Get("swungAt"));
            var up = SoundGraphs.Share(writer, 0f, SwingSeconds, since);
            var down = writer.Maths("SmoothStep", 0f, 1f, SoundGraphs.Share(writer, RestsFrom, RestsFrom + ReturnSeconds, since));
            ValueOutput Turn(ValueOutput degrees, Vector3 about) => writer.Call(typeof(Quaternion), "AngleAxis", new[] { typeof(float), typeof(Vector3) }, null, degrees, about).result;
            var moves = Resting.FramesWhile(writer, Moves, writer.Either(writer.IsMore(RestsFrom + ReturnSeconds + SettlesWithin, since), writer.Not(writer.IsSame(writer.Get("aimShown"), writer.Get("aim")))));
            writer.InOrder(moves, SoundGraphs.Ease(writer, "aimShown", writer.Get("aim"), TurnStepsASecond),
                writer.Write(typeof(Transform), "localRotation", writer.Get("frame"), Turn(writer.Times(writer.Get("aimShown"), DegreesAStep), Vector3.up)),
                writer.Write(typeof(Transform), "localRotation", writer.Get("arm"), Turn(writer.Times(writer.Subtract(up, down), SwingDegrees), Vector3.right)));
        }
    }
}
