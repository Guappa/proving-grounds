using System.Collections.Generic;
using System.Linq;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TestField.Building
{
    // Area 14: a lane with six gates of light, each a trigger zone. A touch sends a player back to the start line on foot; nothing
    // needs ducking, and no gate shuts the whole lane without showing its beams first.
    public static class LaserHall
    {
        const string RootName = "LaserHall";
        const int Rounds = 4, LaserLayer = 2;
        const float Limit = 60f, HalfLane = 2.3f, BeamTop = 2.42f, FirstGate = 1.9f, GateStep = 2f, StartDepth = 1.4f, FinishFrom = 12.7f, FinishTo = 14f;
        const float Rail = HalfLane + 0.22f, RailTop = 1.05f, GantryTop = 2.6f, Always = 2f;
        static readonly Vector3 Spot = new Vector3(-43.2f, 0f, -7f);
        static readonly Vector3 BoardSpot = new Vector3(-4.2f, 0f, -0.1f);

        // One curtain is half the lane wide. It is deadly for the first `Share` of its turn and shows its warning from `Warns` on.
        readonly struct Curtain
        {
            public readonly float Middle, Sway, Seconds, Offset, Share, Warns;
            public Curtain(float middle, float sway, float seconds, float offset, float share, float warns)
            { Middle = middle; Sway = sway; Seconds = seconds; Offset = offset; Share = share; Warns = warns; }
        }

        // Seconds divide the shared clock's hour, so its turn passes unseen.
        static Curtain[] Slides(float seconds, float offset) => new[] { new Curtain(0f, HalfLane / 2f, seconds, offset, Always, Always) };
        static Curtain[] Blinks(float seconds, float offset) => new[] { -1f, 1f }.Select(side => new Curtain(side * HalfLane / 2f, 0f, seconds, offset, 0.5f, 0.8f)).ToArray();
        static Curtain[] TakesTurns(float seconds) => new[] { -1f, 1f }.Select(side => new Curtain(side * HalfLane / 2f, 0f, seconds, side > 0f ? 0.5f : 0f, 0.5f, 0.8f)).ToArray();

        static readonly Curtain[][] Gates = { Slides(6f, 0f), Blinks(5f, 0f), TakesTurns(4.5f), Slides(5f, 0.5f), TakesTurns(4f), Blinks(4.5f, 0.3f) };

        [MenuItem("Tools/Test Field/Experiments/Build Laser Hall")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            root.position = Spot;
            WorldSound.ImportAll();
            ExperimentParts.Part(root, "LaserLane", Lane(), FacilityBuilder.MetalMaterial(), true);
            foreach (var side in new[] { -1f, 1f })
                ExperimentParts.Solid(root, "Rail", new Vector3(side * Rail, RailTop / 2f, FinishFrom / 2f), new Vector3(0.12f, RailTop, FinishFrom));
            Floor(root, "Start words", "START", -StartDepth / 2f);
            Floor(root, "Finish words", "FINISH", (FinishFrom + FinishTo) / 2f);
            ExperimentParts.Words(root, "Finish sign", "FINISH", 3.4f, ExperimentParts.Slate, new Vector3(0f, GantryTop + 0.24f, FinishTo - 0.034f), new Vector2(2.4f, 0.4f), TMPro.TextAlignmentOptions.Center);
            var sign = ExperimentParts.Words(root, "Lane words", "", 2.6f, ExperimentParts.Amber, new Vector3(0f, 2.2f, FinishTo - 0.03f), new Vector2(3f, 0.6f), TMPro.TextAlignmentOptions.Center);

            var lasers = ExperimentParts.Child(root, "Lasers", Vector3.zero);
            // One still body, so a touch on any curtain is told to this one object.
            lasers.AddComponent<Rigidbody>().isKinematic = true;
            var curtains = Gates.SelectMany((gate, index) => gate.Select(curtain => (curtain, place: new Vector3(0f, 0f, FirstGate + GateStep * index)))).ToArray();
            var made = curtains.Select((item, index) => Light(lasers.transform, $"Curtain {index + 1}", item.place + Vector3.right * item.curtain.Middle)).ToArray();
            var finish = Zone(root, "Finish zone", new Vector3(0f, 1.2f, (FinishFrom + FinishTo) / 2f), new Vector3(2f * HalfLane, 2.4f, FinishTo - FinishFrom));

            var board = TimedGame.Place(root, BoardSpot, 0f, "LASER HALL", "Walk from START to FINISH without touching a laser.\nTouched one? Go back to the start line.",
                "SHOWS: trigger zones. Each curtain is a collider you can walk through that tells a graph who came in. The shared clock moves them alike for everyone.");
            var variables = ExperimentParts.Run(ExperimentParts.Child(root, "Game", Vector3.zero), Graph());
            TimedGame.Tell(variables, "laser", board, Limit, Rounds);
            variables.Set("lane", root);
            variables.Set("lasers", lasers);
            variables.Set("finishZone", finish);
            variables.Set("signText", sign);
            variables.Set("curtains", made.Select(light => light.transform).ToList());
            variables.Set("zones", made.Select(light => (Collider)light.GetComponent<BoxCollider>()).ToList());
            Shine(variables);
            variables.Set("places", curtains.Select(item => item.place).ToList());
            void Numbers(string name, System.Func<Curtain, float> of) => variables.Set(name, curtains.Select(item => of(item.curtain)).ToList());
            Numbers("middles", curtain => curtain.Middle);
            Numbers("sways", curtain => curtain.Sway);
            Numbers("seconds", curtain => curtain.Seconds);
            Numbers("offsets", curtain => curtain.Offset);
            Numbers("shares", curtain => curtain.Share);
            Numbers("warnings", curtain => curtain.Warns);
            foreach (var flag in new[] { "armed", "hit", "home" }) variables.Set(flag, false);
            foreach (var number in new[] { "clock", "phase" }) variables.Set(number, 0f);
            foreach (var point in new[] { "spot", "lastHead" }) variables.Set(point, Vector3.zero);
            SoundGraphs.GiveTakes(variables, "trips", WorldSound.LaserTrip);
            variables.Set("tripSound", WorldSound.LaserTrip.SourceOn(root, "Trip sound", Vector3.up));
            variables.Set("hum", WorldSound.LaserHum.SourceOn(root, "Laser hum", new Vector3(0f, 1.4f, FinishFrom / 2f)));
            lasers.SetActive(false);
        });

        [MenuItem("Tools/Test Field/Experiments/Refresh Laser Hall")]
        public static void Refresh()
        {
            Graph();
            Lane().Save($"{ExperimentParts.MeshFolder}/LaserLane.asset", true);
            var root = GameObject.Find(RootName).transform;
            var lit = Variables.Object(root.Find("Game").gameObject);
            Shine(lit);
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        }

        static void Shine(VariableDeclarations variables)
        {
            var curtains = variables.Get<List<Transform>>("curtains");
            foreach (var old in curtains.SelectMany(curtain => curtain.Cast<Transform>()).ToArray()) Object.DestroyImmediate(old.gameObject);
            variables.Set("warningLights", curtains.Select(curtain => LaserLight.Warning(curtain, HalfLane, BeamTop)).ToList());
            variables.Set("deadlyLights", curtains.Select(curtain => LaserLight.Deadly(curtain, HalfLane, BeamTop)).ToList());
        }

        static MeshDraft Lane()
        {
            const float post = 0.09f, plate = 0.012f, strip = 0.1f, bar = 0.09f, under = GantryTop - 2f * bar + 0.01f;
            Rect dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel"), amber = ControlMeshes.Paint("amber");
            var draft = new MeshDraft();
            draft.StartMetal();
            foreach (var side in new[] { -1f, 1f })
            {
                draft.Box(new Vector3(side * Rail, 0.45f, FinishFrom / 2f), new Vector3(0.05f, 0.9f, FinishFrom), (_, __) => white);
                draft.ChamferedBox(new Vector3(side * Rail, RailTop - 0.08f, FinishFrom / 2f), new Vector3(0.12f, 0.16f, FinishFrom), 0.01f, (_, __) => dark);
            }
            for (var gate = 0; gate < Gates.Length; gate++)
            {
                Gantry(FirstGate + GateStep * gate, dark);
                Lenses(Gates[gate], FirstGate + GateStep * gate);
            }
            Gantry(FinishTo, amber);
            draft.ChamferedBox(new Vector3(0f, GantryTop + 0.24f, FinishTo), new Vector3(2.6f, 0.44f, 0.06f), 0.006f, (_, __) => amber);
            draft.ChamferedBox(new Vector3(0f, 2.2f, FinishTo), new Vector3(3.2f, 0.62f, 0.05f), 0.006f, (_, __) => dark);
            Plate(-StartDepth, 0f);
            Plate(FinishFrom, FinishTo - 0.1f);
            return draft;

            // The strip in the floor is where the beams end.
            void Gantry(float z, Rect paint)
            {
                foreach (var side in new[] { -1f, 1f })
                    draft.ChamferedBox(new Vector3(side * Rail, under / 2f, z), new Vector3(post + 0.05f, under, post), 0.006f, (_, __) => dark);
                draft.ChamferedBox(new Vector3(0f, GantryTop - bar, z), new Vector3(2f * Rail + post + 0.07f, 2f * bar, strip), 0.008f, (_, __) => paint);
                draft.Box(new Vector3(0f, 0.003f, z), new Vector3(2f * HalfLane, 0.006f, strip), (_, __) => paint);
            }

            // Where a gate slides, its beams leave from one long lens.
            void Lenses(Curtain[] gate, float z)
            {
                const float into = 0.01f, deep = LaserLight.LensDepth + into;
                foreach (var curtain in gate)
                    if (curtain.Sway > 0f) draft.ChamferedBox(new Vector3(curtain.Middle, BeamTop + into - deep / 2f, z), new Vector3(HalfLane + 2f * curtain.Sway, deep, 2f * LaserLight.LensRadius), 0.004f, (_, __) => white);
                    else for (var beam = 0; beam < LaserLight.Beams; beam++) draft.UprightCylinder(new Vector3(curtain.Middle + LaserLight.Across(beam, HalfLane), BeamTop - LaserLight.LensDepth, z), LaserLight.LensRadius, deep, 12, white);
            }

            void Plate(float from, float to) =>
                draft.ChamferedBox(new Vector3(0f, plate / 2f, (from + to) / 2f), new Vector3(2f * HalfLane, plate, to - from), 0.004f, (_, __) => amber);
        }

        static void Floor(Transform root, string name, string words, float z)
        {
            var text = ExperimentParts.Words(root, name, words, 5f, ExperimentParts.Slate, new Vector3(0f, 0.015f, z), new Vector2(3f, 0.8f), TMPro.TextAlignmentOptions.Center);
            text.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        static GameObject Light(Transform lasers, string name, Vector3 place)
        {
            var light = Zone(lasers, name, place, new Vector3(HalfLane, BeamTop, 0.1f));
            var zone = light.GetComponent<BoxCollider>();
            zone.center = Vector3.up * (BeamTop / 2f);
            return light;
        }

        static GameObject Zone(Transform parent, string name, Vector3 place, Vector3 size)
        {
            var zone = ExperimentParts.Child(parent, name, place);
            zone.layer = LaserLayer;
            var box = zone.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
            return zone;
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/LaserHall.asset");
            Notice(writer, "lasers", "hit");
            Notice(writer, "finishZone", "home");
            var running = writer.Get("running");
            var playing = TimedGame.Rules(writer, "Go to the start line", writer.Set("armed", false), writer.Set("hit", false), writer.Set("home", false),
                writer.Set("lastHead", Head(writer)), Sign(writer, writer.Choose(running, "Go to the start line", "")), SoundGraphs.Volume(writer, "hum", writer.Choose(running, WorldSound.LaserHum.Volume, 0f)),
                writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get("lasers"), running));
            Referee(writer, MoveCurtains(writer, playing));
            return writer.Save();
        }

        static ValueOutput Head(GraphWriter writer) => writer.Add(new GetLocalUserState()).userPosition;

        static SetMember Sign(GraphWriter writer, object words) => writer.Write(typeof(TMPro.TMP_Text), "text", writer.Get("signText"), words);

        // Every copy sees every player walk in, so each looks only for its own.
        static void Notice(GraphWriter writer, string zone, string flag)
        {
            var entered = writer.Add(new OnTriggerEnter());
            writer.Feed(writer.Get(zone), entered.target);
            var who = writer.Add(new UserFromCollider());
            writer.Feed(entered.collider, who.collider);
            var ours = writer.When(who.isLocalUser);
            writer.Flow(entered.trigger, ours.enter);
            writer.Flow(ours.ifTrue, writer.Set(flag, true).assign);
        }

        static ControlOutput MoveCurtains(GraphWriter writer, ControlOutput playing)
        {
            const float turnShift = 0.25f;
            var clock = writer.Set("clock", TimedGame.Now(writer));
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get("curtains"), each.collection);
            writer.Flow(writer.InOrder(playing, clock), each.enter);
            ValueOutput Of(string list) => writer.Item(writer.Get(list), each.currentIndex);
            var turned = writer.Plus(writer.Plus(writer.Over(writer.Get("clock"), Of("seconds")), Of("offsets")), writer.Times(writer.Get("round"), turnShift));
            var phase = writer.Set("phase", writer.Maths("Repeat", turned, 1f));
            var across = writer.Plus(Of("middles"), writer.Product(Of("sways"), writer.Maths("Sin", writer.Times(writer.Get("phase"), 2f * Mathf.PI))));
            var shines = writer.IsMore(Of("shares"), writer.Get("phase"));
            InvokeMember Turn(string list, ValueOutput when) => writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, Of(list), when);
            writer.InOrder(each.body, phase, writer.Write(typeof(Transform), "localPosition", each.currentItem, writer.Sum(Of("places"), writer.Scaled(Vector3.right, across))),
                writer.Write(typeof(Collider), "enabled", Of("zones"), shines), Turn("deadlyLights", shines), Turn("warningLights", writer.Either(shines, writer.IsMore(writer.Get("phase"), Of("warnings")))));
            return each.exit;
        }

        // Each player's own copy judges its own player. A teleport past a curtain that shines counts as a touch.
        static void Referee(GraphWriter writer, ControlOutput from)
        {
            var spot = writer.Set("spot", writer.Call(typeof(Transform), "InverseTransformPoint", new[] { typeof(Vector3) }, writer.Get("lane"), Head(writer)).result);
            var across = writer.Maths("Abs", writer.Read(typeof(Vector3), "x", writer.Get("spot")));
            var along = writer.Read(typeof(Vector3), "z", writer.Get("spot"));
            var atStart = writer.When(writer.Both(writer.IsMore(HalfLane + 0.1f, across), writer.Both(writer.IsMore(along, -StartDepth), writer.IsMore(0.3f, along))));
            writer.Flow(writer.InOrder(from, spot), atStart.enter);

            var ready = writer.When(writer.Not(writer.Get("armed")));
            writer.Flow(atStart.ifTrue, ready.enter);
            var armed = writer.InOrder(ready.ifTrue, writer.Set("armed", true), Sign(writer, "Go!"), TimedGame.Say(writer, "Through the gaps to FINISH"));

            var strays = writer.When(writer.Both(writer.Get("armed"), writer.Either(writer.IsMore(across, Rail + 0.1f), writer.Either(writer.IsMore(-StartDepth, along), writer.IsMore(along, FinishTo + 0.3f)))));
            writer.Flow(atStart.ifFalse, strays.enter);
            var left = SendBack(writer, strays.ifTrue, "You left the lane");

            var crossed = writer.Call(typeof(Physics), "Linecast", new[] { typeof(Vector3), typeof(Vector3), typeof(int), typeof(QueryTriggerInteraction) }, null,
                writer.Get("lastHead"), Head(writer), 1 << LaserLayer, QueryTriggerInteraction.Collide);
            var struck = writer.Set("hit", writer.Either(writer.Get("hit"), crossed.result));
            foreach (var way in new[] { ready.ifFalse, strays.ifFalse, left }) writer.Flow(way, crossed.enter);
            writer.Flow(crossed.exit, struck.assign);
            var touched = writer.When(writer.Both(writer.Get("armed"), writer.Get("hit")));
            writer.Flow(struck.assigned, touched.enter);
            var caught = SendBack(writer, touched.ifTrue, "Touched a laser");
            var heard = SoundGraphs.Play(writer, writer.InOrder(caught, writer.Write(typeof(Transform), "position", SoundGraphs.TransformOf(writer, "tripSound"), Head(writer))),
                "tripSound", "trips", WorldSound.LaserTrip.Volume);

            var finished = writer.Set("home", writer.Both(writer.Get("home"), writer.Get("armed")));
            // The way back to the start line may lead through a curtain, so a start is not judged by how it was reached.
            foreach (var way in new[] { armed, touched.ifFalse, heard }) writer.Flow(way, finished.assign);
            var won = writer.When(writer.Get("home"));
            writer.Flow(writer.InOrder(finished.assigned, writer.Set("lastHead", Head(writer)), writer.Set("hit", false)), won.enter);
            TimedGame.Win(writer, writer.InOrder(won.ifTrue, writer.Set("home", false)));
        }

        static ControlOutput SendBack(GraphWriter writer, ControlOutput from, string why) =>
            writer.InOrder(from, writer.Set("armed", false), Sign(writer, why + "\nBack to the start line"), TimedGame.Say(writer, why + ". Go back to the start line"));
    }
}
