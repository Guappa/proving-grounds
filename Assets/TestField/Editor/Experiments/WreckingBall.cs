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
    // Area 01: a heavy ball on a chain and ten crates on a stand. Whoever has the ball owns the crates too, so one device works
    // out the whole crash and everyone sees the same one.
    public static class WreckingBall
    {
        const string RootName = "WreckingBall", CratePrefab = "Assets/TestField/Prefabs/Crate2Kg.prefab";
        const float Limit = 60f;
        const float NearMetres = 18f;
        // The hook under the roof beam, and the ball hanging still under it.
        const float HookHeight = 8.08f, RestHeight = 0.72f, Radius = 0.3f, Kilograms = 30f, HeldKilograms = 3f, WidestSwing = 48f;
        const float StandAhead = 1.3f, StandDeep = 0.5f, StandWide = 2.1f, StandTop = 0.42f, Overhang = 0.05f;
        const float PushSpeed = 2.6f, SideShare = 0.42f;
        internal const string StandOffUntil = "standOffUntil";
        const float AskEvery = 0.5f, AskSeconds = 6f, SettleSeconds = 0.4f, HandsOffSeconds = 1f, OwnerFirstSeconds = 0.3f, OffHome = 0.3f;
        const int Crates = 10;
        // Under the hall's truss at x -32, clear of the lamps in the middle.
        static readonly Vector3 Spot = new Vector3(-32f, 0f, 5f);

        // Each row of a tower as how far aside its crates lie, in crates.
        static readonly float[][][] Towers =
        {
            new[] { new[] { -1.5f, -0.5f, 0.5f, 1.5f }, new[] { -1f, 0f, 1f }, new[] { -0.5f, 0.5f }, new[] { 0f } },
            new[] { new[] { -1.7f, 1.7f }, new[] { -1.7f, 1.7f }, new[] { -1.7f, 1.7f }, new[] { -1.7f, 1.7f }, new[] { -1.7f, 1.7f } },
            new[] { new[] { -2f, -1f, 0f, 1f, 2f }, new[] { -2f, -1f, 0f, 1f, 2f } },
        };

        [MenuItem("Tools/Test Field/Experiments/Build Wrecking Ball")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            root.position = Spot;
            WorldSound.ImportAll();
            PlaceStand(root);
            FloorPaint.Lay(root, "WreckingSweep", Sweep());
            ExperimentParts.Part(root, "WreckingHook", Hook(), FacilityBuilder.MetalMaterial(), true);

            var ball = Ball(root);
            var homes = Towers.SelectMany(rows => rows.SelectMany((row, level) => row.Select(across => HomeOf(level, across)))).Select(root.TransformPoint).ToList();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CratePrefab);
            var crates = Enumerable.Range(0, Crates).Select(index => Crate(root, prefab, $"Crate2Kg {index + 1}", homes[index])).ToArray();

            var board = TimedGame.Place(root, new Vector3(-2.6f, 0f, 4.4f), ExperimentParts.FacingWestAreaEntrance, "WRECKING BALL", "Knock every crate off the stand before the time is up.\nPull the ball back and let go, or PUSH in time with its swing.",
                "SHOWS: joints and weight. A joint pins the chain to the beam and lets the rest swing. Weight does the work: 30 kg against 2 kg crates.");
            const float spread = 0.24f;
            var console = ControlParts.Console(root, "PushConsole", new Vector3(1.1f, 0f, 2.6f), 0.84f, new[] { -spread, 0f, spread });
            console.localRotation = Quaternion.Euler(0f, ExperimentParts.FacingWestAreaEntrance, 0f);

            var variables = ExperimentParts.Run(ExperimentParts.Child(root, "Game", Vector3.zero), Graph());
            TimedGame.Tell(variables, "wreck", board, Limit, Towers.Length);
            foreach (var (name, label, across, way) in new[] { ("left", "PUSH LEFT", -spread, -1f), ("ahead", "PUSH", 0f, 0f), ("right", "PUSH RIGHT", spread, 1f) })
            {
                var button = ControlParts.Button(console, name, label, across, "amber", ControlMeshes.Icon.Plain);
                variables.Set(name + "Button", button.Target);
                variables.Set(name + "Cap", button.Cap);
            }
            var pieces = crates.Append(ball).ToArray();
            variables.Set("ball", ball);
            variables.Set("ballBody", ball.GetComponent<Rigidbody>());
            variables.Set("ballSync", ball.GetComponent<BSSyncedObject>());
            variables.Set("ballHome", ball.transform.position);
            variables.Set("crates", crates.ToList());
            variables.Set("bodies", pieces.Select(piece => piece.GetComponent<Rigidbody>()).ToList());
            variables.Set("syncs", pieces.Select(piece => piece.GetComponent<BSSyncedObject>()).ToList());
            variables.Set("homes", homes);
            variables.Set("standTop", root.TransformPoint(new Vector3(-StandAhead, StandTop, 0f)));
            foreach (var flag in new[] { "allMine", "asks", "placing", "ready", "fell" }) variables.Set(flag, false);
            foreach (var number in new[] { "askUntil", "nextAsk", "placeAt", "handsOffUntil", "readyFrom", "standing", "lastStanding", "swing" }) variables.Set(number, 0f);
            foreach (var vector in new[] { "kick", "was", "pace" }) variables.Set(vector, Vector3.zero);
            SoundGraphs.GiveTakes(variables, "falls", WorldSound.TowerFall);
            variables.Set("fallSound", WorldSound.TowerFall.SourceOn(root, "Fall sound", new Vector3(-StandAhead, StandTop, 0f)));
            variables.Set("chainSound", WorldSound.ChainSwing.SourceOn(root, "Chain sound", new Vector3(0f, 3f, 0f)));
        });

        [MenuItem("Tools/Test Field/Experiments/Refresh Wrecking Ball")]
        public static void Refresh() => Graph();

        // Area 08's crates stand on one like it.
        internal static void PlaceStand(Transform root)
        {
            ExperimentParts.Part(root, "WreckingStand", Stand(), FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Solid(root, "Stand solid", new Vector3(-StandAhead, StandTop / 2f, 0f), new Vector3(StandDeep, StandTop, StandWide));
        }

        // A hair above what it lies on, so nothing starts inside its neighbour.
        internal static Vector3 HomeOf(int level, float across)
        {
            const float step = FacilityMeshes.LightCrateSize + 0.015f, lift = 0.002f;
            return new Vector3(-StandAhead, StandTop + lift + level * (FacilityMeshes.LightCrateSize + lift), across * step);
        }

        static MeshDraft Stand()
        {
            Rect dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel"), amber = ControlMeshes.Paint("amber");
            const float plate = 0.05f, foot = 0.08f, inset = 0.03f;
            var draft = new MeshDraft();
            draft.StartMetal();
            var middle = Vector3.left * StandAhead;
            draft.ChamferedBox(middle + Vector3.up * (foot / 2f), new Vector3(StandDeep, foot, StandWide), 0.008f, (_, __) => dark);
            draft.ChamferedBox(middle + Vector3.up * ((foot + StandTop - plate) / 2f), new Vector3(StandDeep - 2f * inset, StandTop - plate - foot + 0.01f, StandWide - 2f * inset), 0.008f, (_, __) => white);
            draft.ChamferedBox(middle + Vector3.up * (StandTop - plate / 2f), new Vector3(StandDeep, plate, StandWide), 0.008f, (_, __) => dark);
            draft.Box(middle + new Vector3(StandDeep / 2f - 0.002f, StandTop - plate / 2f, 0f), new Vector3(0.008f, 0.016f, StandWide - 0.06f), (_, __) => amber);
            return draft;
        }

        // A line round the ground the ball sweeps.
        static MeshDraft Sweep()
        {
            const float half = 0.03f, ahead = 3.4f, behind = 2.4f, aside = 1.5f;
            var draft = new MeshDraft();
            foreach (var side in new[] { -aside, aside }) FloorPaint.Line(draft, Rect.MinMaxRect(-ahead + half, side - half, behind - half, side + half));
            foreach (var x in new[] { -ahead, behind }) FloorPaint.Line(draft, Rect.MinMaxRect(x - half, -aside - half, x + half, aside + half));
            return draft;
        }

        // A clamp round the roof beam's lower chord, with the eye the chain hangs from.
        static MeshDraft Hook()
        {
            var beam = HallParts.TrussFootIn(FacilityLayout.HallHeight);
            Rect dark = ControlMeshes.Paint("steelLight"), amber = ControlMeshes.Paint("amber");
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(new Vector3(0f, beam + 0.09f, 0f), new Vector3(0.24f, 0.24f, 0.3f), 0.012f, (_, __) => amber);
            draft.ChamferedBox(new Vector3(0f, (HookHeight + beam) / 2f, 0f), new Vector3(0.05f, beam - HookHeight + 0.08f, 0.12f), 0.008f, (_, __) => dark);
            return draft;
        }

        static GameObject Ball(Transform root)
        {
            var ball = ExperimentParts.Child(root, "WreckingBall", Vector3.up * RestHeight);
            var body = ball.AddComponent<Rigidbody>();
            body.mass = Kilograms;
            body.angularDamping = 0.4f;
            body.solverIterations = 20;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            ball.AddComponent<BSWorldObject>();
            OwnedByHandAlone(ball.AddComponent<BSSyncedObject>());

            var joint = ball.AddComponent<ConfigurableJoint>();
            joint.anchor = Vector3.up * (HookHeight - RestHeight);
            // Turning about the chain is the joint's first axis and free; the other two are the swing.
            joint.axis = Vector3.up;
            joint.secondaryAxis = Vector3.right;
            joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Locked;
            joint.angularXMotion = ConfigurableJointMotion.Free;
            joint.angularYMotion = joint.angularZMotion = ConfigurableJointMotion.Limited;
            joint.angularYLimit = joint.angularZLimit = new SoftJointLimit { limit = WidestSwing };

            var grip = ExperimentParts.Child(ball.transform, "Ball", Vector3.zero);
            grip.layer = ColliderRoles.GrabbableLayer;
            grip.AddComponent<SphereCollider>().radius = Radius;
            FacilityBuilder.MakeHandle(grip, BSGrabType.Soft, 0.01f);
            Rect dark = ControlMeshes.Paint("steelDark"), amber = ControlMeshes.Paint("amber"), light = ControlMeshes.Paint("steelLight");
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.Sphere(Vector3.zero, Radius, 40, 24, dark);
            const float band = 0.04f, proud = Radius + 0.006f;
            draft.Turned(new[] { new Vector2(Radius - 0.01f, -band - 0.004f), new Vector2(proud, -band), new Vector2(proud, band), new Vector2(Radius - 0.01f, band + 0.004f) }, 40, amber);
            draft.Turned(new[] { new Vector2(0.09f, Radius - 0.03f), new Vector2(0.09f, Radius + 0.03f), new Vector2(0.05f, Radius + 0.05f), new Vector2(0f, Radius + 0.05f) }, 20, light);
            ExperimentParts.Part(grip.transform, "WreckingBallBody", draft, FacilityBuilder.MetalMaterial(), false);
            foreach (var turn in new[] { 0f, 90f, 180f, 270f })
            {
                var facing = Quaternion.Euler(0f, turn, 0f);
                ExperimentParts.Weight(grip.transform, $"{Kilograms:0} KG", 0.75f, facing * Vector3.back * (proud + 0.002f), new Vector2(0.3f, 0.08f))
                    .transform.localRotation = facing;
            }
            ContactShadows.AddTo(grip);
            // Beside the ball and not on it, as the ball's soft shadow takes its shape from everything on it.
            ExperimentParts.Part(ball.transform, "Chain", Chain(Radius + 0.04f, HookHeight - RestHeight), FacilityBuilder.MetalMaterial(), false);
            return ball;
        }

        static MeshDraft Chain(float from, float to)
        {
            const float length = 0.24f, half = 0.045f, wire = 0.014f;
            const int bends = 3, sides = 6;
            var links = Mathf.RoundToInt((to - from) / (length - 4f * wire));
            var step = (to - from - length + wire) / (links - 1);
            var paint = ControlMeshes.Paint("steelLight");
            var draft = new MeshDraft();
            draft.StartMetal();
            // Laid along X and stood up by the placement, as a tube can't be drawn straight up.
            for (var link = 0; link < links; link++)
            {
                draft.Placement = Matrix4x4.TRS(Vector3.up * (from + length / 2f + step * link), Quaternion.Euler(0f, link % 2 * 90f, 90f), Vector3.one);
                var straight = length / 2f - wire - half;
                var loop = new[] { 1f, -1f }.SelectMany(end => Enumerable.Range(0, bends + 1).Select(bend =>
                {
                    var angle = Mathf.PI * bend / bends;
                    return new Vector3(end * (straight + half * Mathf.Sin(angle)), end * half * Mathf.Cos(angle), 0f);
                })).ToArray();
                draft.Loop(loop, wire, sides, paint);
            }
            draft.Placement = Matrix4x4.identity;
            return draft;
        }

        internal static GameObject Crate(Transform root, GameObject prefab, string name, Vector3 home)
        {
            var crate = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            crate.name = name;
            crate.transform.SetPositionAndRotation(home, Quaternion.Euler(0f, 90f, 0f));
            OwnedByHandAlone(crate.GetComponent<BSSyncedObject>());
            return crate;
        }

        // Someone walking past would take a crate from the player whose ball is about to hit it.
        static void OwnedByHandAlone(BSSyncedObject piece) => FacilityBuilder.Set(piece, synced =>
        {
            synced.FindProperty("takeOwnershipOnCollision").boolValue = false;
            synced.FindProperty("takeOwnershipOnProximity").boolValue = false;
            synced.FindProperty("kinematicIfNotOwned").boolValue = true;
            synced.FindProperty("resetAfterSeconds").floatValue = ExperimentParts.LeftBehindSeconds;
        });

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/WreckingBall.asset");
            TimedGame.Rules(writer, "Knock every crate off the stand", writer.Set("ready", false), writer.Set("fell", false), writer.Set("lastStanding", (float)Crates),
                writer.Set("handsOffUntil", In(writer, HandsOffSeconds)));
            foreach (var button in new[] { "startButton", "resetButton" })
                writer.InOrder(Asks(writer, Pressed(writer, button), OwnerFirstSeconds), writer.Set("placing", true), writer.Set("placeAt", In(writer, Homecoming.LettingGoSeconds)));
            writer.InOrder(Homecoming.OnReset(writer), writer.Set("handsOffUntil", In(writer, HandsOffSeconds)));
            foreach (var (name, aside) in new[] { ("left", -1f), ("ahead", 0f), ("right", 1f) })
            {
                ControlParts.SinkWhenPressed(writer, name + "Button", name + "Cap");
                writer.InOrder(Asks(writer, Pressed(writer, name + "Button")), Homecoming.Call(writer, "push"), writer.Set("kick", new Vector3(-1f, 0f, aside * SideShare).normalized * PushSpeed));
            }
            writer.InOrder(Homecoming.OnCall(writer, "push"), Homecoming.LetGo(writer, writer.Get("ball")), StandOff(writer));
            Hands(writer);
            var frame = writer.Add(new Sequence { outputCount = 3 });
            var now = SoundGraphs.Now(writer);
            var busy = writer.Either(writer.Get("running"), writer.Either(writer.IsMore(writer.Get("askUntil"), now), writer.Either(writer.IsMore(writer.Get("handsOffUntil"), now), writer.IsMore(writer.Get(StandOffUntil), now))));
            writer.Flow(Resting.Frames(writer, NearMetres, writer.Either(busy, writer.IsMore(writer.Get("swing"), 0f))), frame.enter);
            TakeOver(writer, frame.multiOutputs[0]);
            Judge(writer, frame.multiOutputs[1]);
            SoundOfChain(writer, frame.multiOutputs[2]);
            return writer.Save();
        }

        static ValueOutput In(GraphWriter writer, float seconds) => writer.Plus(SoundGraphs.Now(writer), seconds);

        // The first request waits until every copy has let go, and `later` until the owners have put their crates home.
        static ControlOutput Asks(GraphWriter writer, ControlOutput from, float later = 0f) =>
            writer.InOrder(from, writer.Set("askUntil", In(writer, AskSeconds)), writer.Set("nextAsk", In(writer, Homecoming.LettingGoSeconds + later)));

        static SetVariable StandOff(GraphWriter writer) => writer.Set(StandOffUntil, In(writer, HandsOffSeconds));

        // Counts a crate held over the stand too.
        static ValueOutput IsOnStand(GraphWriter writer, ValueOutput transform)
        {
            var place = writer.Less(writer.Read(typeof(Transform), "position", transform), writer.Get("standTop"));
            ValueOutput Within(string axis, float half) => writer.IsMore(half + Overhang, writer.Maths("Abs", writer.Read(typeof(Vector3), axis, place)));
            return writer.Both(writer.IsMore(writer.Read(typeof(Vector3), "y", place), -Overhang), writer.Both(Within("x", StandDeep / 2f), Within("z", StandWide / 2f)));
        }

        static ControlOutput Pressed(GraphWriter writer, string button)
        {
            var click = writer.Add(new OnClick());
            writer.Feed(writer.Get(button), click.banterPlayerEvents);
            return click.trigger;
        }

        // Light in the hand, so an arm can aim it, and heavy from the moment it is let go.
        static void Hands(GraphWriter writer)
        {
            SetMember Weigh(float kilograms) => writer.Write(typeof(Rigidbody), "mass", writer.Get("ballBody"), kilograms);
            var grabbed = writer.Add(new OnGrab());
            writer.Feed(writer.Get("ball"), grabbed.banterHeldEvents);
            writer.InOrder(Asks(writer, grabbed.trigger), Weigh(HeldKilograms), Homecoming.Call(writer, "grab"));
            writer.InOrder(Homecoming.OnCall(writer, "grab"), StandOff(writer));
            var released = writer.Add(new OnRelease());
            writer.Feed(writer.Get("ball"), released.banterHeldEvents);
            writer.InOrder(released.trigger, Weigh(Kilograms));
        }

        // A request can be refused or lost, so it is made again until every piece has come. Then the tower goes up in one go:
        // a crate that came later would find its neighbours fallen.
        static void TakeOver(GraphWriter writer, ControlOutput from)
        {
            var now = SoundGraphs.Now(writer);
            var asking = writer.When(writer.IsMore(writer.Get("askUntil"), now));
            var late = writer.When(writer.Get("placing"));
            writer.Flow(from, asking.enter);
            writer.Flow(asking.ifFalse, late.enter);

            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get("syncs"), each.collection);
            writer.Flow(writer.InOrder(asking.ifTrue, writer.Set("allMine", true), writer.Set("asks", writer.IsMore(now, writer.Get("nextAsk")))), each.enter);
            var comes = writer.When(writer.Both(writer.Call(typeof(BSSyncedObject), "_DoIOwn", System.Type.EmptyTypes, each.currentItem).result,
                writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", writer.Item(writer.Get("bodies"), each.currentIndex)))));
            // A push or a grab leaves the crates away from the stand to whoever carries them.
            var isBall = writer.IsMore(each.currentIndex, Crates - 0.5f);
            var counts = writer.When(writer.Either(writer.Either(writer.Get("placing"), isBall), IsOnStand(writer, writer.Read(typeof(Component), "transform", each.currentItem))));
            writer.Flow(each.body, counts.enter);
            writer.Flow(counts.ifTrue, comes.enter);
            var asksNow = writer.When(writer.Get("asks"));
            writer.Flow(writer.InOrder(comes.ifFalse, writer.Set("allMine", false)), asksNow.enter);
            writer.InOrder(asksNow.ifTrue, writer.Call(typeof(BSSyncedObject), "_TakeOwnership", System.Type.EmptyTypes, each.currentItem));

            var asked = writer.When(writer.Get("asks"));
            var kicks = writer.When(writer.Both(writer.IsMore(writer.Length(writer.Get("kick")), 0f),
                writer.Both(writer.Call(typeof(BSSyncedObject), "_DoIOwn", System.Type.EmptyTypes, writer.Get("ballSync")).result, writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", writer.Get("ballBody"))))));
            writer.Flow(each.exit, asked.enter);
            writer.Flow(asked.ifFalse, kicks.enter);
            writer.Flow(writer.InOrder(asked.ifTrue, writer.Set("nextAsk", writer.Plus(now, AskEvery))), kicks.enter);
            var kicked = writer.InOrder(kicks.ifTrue, writer.Call(typeof(Rigidbody), "AddForce", new[] { typeof(Vector3), typeof(ForceMode) }, writer.Get("ballBody"), writer.Get("kick"), ForceMode.VelocityChange),
                writer.Set("kick", Vector3.zero));

            var done = writer.When(writer.Both(writer.Get("allMine"), writer.IsMore(now, writer.Get("placeAt"))));
            foreach (var way in new[] { kicks.ifFalse, kicked }) writer.Flow(way, done.enter);
            var builds = writer.When(writer.Get("placing"));
            writer.Flow(writer.InOrder(done.ifTrue, writer.Set("askUntil", 0f)), builds.enter);

            var pieces = writer.Add(new ForEach());
            writer.Feed(writer.Get("crates"), pieces.collection);
            var starts = writer.Set("placing", false);
            var settles = writer.InOrder(starts.assigned, writer.Set("ready", false), writer.Set("readyFrom", writer.Plus(now, SettleSeconds)));
            foreach (var way in new[] { builds.ifTrue, late.ifTrue }) writer.Flow(way, starts.assign);
            writer.Flow(settles, pieces.enter);
            Put(writer, pieces.body, writer.Item(writer.Get("bodies"), pieces.currentIndex), writer.Read(typeof(GameObject), "transform", pieces.currentItem), Home(writer, pieces.currentIndex), Quaternion.Euler(0f, 90f, 0f));
            Put(writer, pieces.exit, writer.Get("ballBody"), writer.Read(typeof(GameObject), "transform", writer.Get("ball")), writer.Get("ballHome"), Quaternion.identity);
        }

        static ValueOutput Home(GraphWriter writer, ValueOutput crate) =>
            writer.Item(writer.Get("homes"), writer.Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, writer.Plus(writer.Times(writer.Get("round"), Crates), crate)).result);

        // Another player's piece is theirs to move.
        static void Put(GraphWriter writer, ControlOutput when, ValueOutput body, ValueOutput transform, ValueOutput place, Quaternion turn)
        {
            var free = writer.When(writer.Not(writer.Read(typeof(Rigidbody), "isKinematic", body)));
            writer.Flow(when, free.enter);
            writer.InOrder(free.ifTrue, Homecoming.Place(writer, transform, body, place, turn).Concat(new Unit[]
            {
                writer.Write(typeof(Rigidbody), "linearVelocity", body, Vector3.zero), writer.Write(typeof(Rigidbody), "angularVelocity", body, Vector3.zero),
            }).ToArray());
        }

        // Every copy counts what stands; the ball's owner alone says that it is over.
        static void Judge(GraphWriter writer, ControlOutput from)
        {
            var handsOff = writer.IsMore(writer.Get("handsOffUntil"), SoundGraphs.Now(writer));
            var allOff = writer.Either(writer.Get("running"), handsOff);
            var plays = writer.When(writer.Either(allOff, writer.IsMore(writer.Get(StandOffUntil), SoundGraphs.Now(writer))));
            writer.Flow(from, plays.enter);
            var clears = writer.When(handsOff);
            writer.Flow(writer.InOrder(plays.ifTrue, writer.Set("standing", 0f)), clears.enter);
            var each = writer.Add(new ForEach());
            writer.Feed(writer.Get("crates"), each.collection);
            writer.Flow(writer.InOrder(clears.ifTrue, Homecoming.LetGo(writer, writer.Get("ball"))), each.enter);
            writer.Flow(clears.ifFalse, each.enter);

            var isOnStand = IsOnStand(writer, writer.Read(typeof(GameObject), "transform", each.currentItem));
            var stands = writer.When(isOnStand);
            // Hands stay off every crate while the clock runs.
            var frees = writer.When(writer.Either(allOff, isOnStand));
            writer.Flow(each.body, frees.enter);
            // On the copy that had it in hand a crate is loose, so its way home pushes nobody there.
            var transform = writer.Read(typeof(GameObject), "transform", each.currentItem);
            var isOff = writer.IsMore(SoundGraphs.Now(writer), writer.Subtract(writer.Get("handsOffUntil"), HandsOffSeconds - Homecoming.LettingGoSeconds));
            var isAway = writer.IsMore(writer.Length(writer.Less(writer.Read(typeof(Transform), "position", transform), Home(writer, each.currentIndex))), OffHome);
            var homing = writer.When(writer.Both(handsOff, isOff));
            var goes = writer.When(isAway);
            var counts = writer.Add(new Sequence { outputCount = 2 });
            writer.Flow(writer.InOrder(frees.ifTrue, Homecoming.LetGo(writer, each.currentItem)), counts.enter);
            writer.Flow(counts.multiOutputs[0], homing.enter);
            writer.Flow(homing.ifTrue, goes.enter);
            Put(writer, goes.ifTrue, writer.Item(writer.Get("bodies"), each.currentIndex), transform, Home(writer, each.currentIndex), Quaternion.Euler(0f, 90f, 0f));
            writer.Flow(counts.multiOutputs[1], stands.enter);
            writer.InOrder(stands.ifTrue, writer.Set("standing", writer.Plus(writer.Get("standing"), 1f)));

            var up = writer.When(writer.Both(writer.IsMore(SoundGraphs.Now(writer), writer.Get("readyFrom")), writer.IsMore(writer.Get("standing"), Crates - 0.5f)));
            writer.Flow(each.exit, up.enter);
            writer.InOrder(up.ifTrue, writer.Set("ready", true));
            var falling = writer.When(writer.Both(writer.Get("ready"), writer.Both(writer.Get("running"), writer.IsMore(writer.Get("lastStanding"), writer.Get("standing")))));
            writer.Flow(up.ifFalse, falling.enter);
            var said = writer.InOrder(falling.ifTrue, writer.Set("lastStanding", writer.Get("standing")), TimedGame.Say(writer, writer.Reading("Crates still up: ", writer.Get("standing"), "")));
            var half = writer.When(writer.Both(writer.IsMore(Crates / 2f + 0.5f, writer.Get("standing")), writer.Not(writer.Get("fell"))));
            writer.Flow(said, half.enter);
            var crashed = SoundGraphs.Play(writer, writer.InOrder(half.ifTrue, writer.Set("fell", true)), "fallSound", "falls", WorldSound.TowerFall.Volume);

            var won = writer.When(writer.Both(writer.Both(writer.Get("ready"), writer.IsMore(0.5f, writer.Get("standing"))), writer.Both(writer.Both(writer.Get("running"), writer.Not(writer.Get("done"))), writer.Call(typeof(BSSyncedObject), "_DoIOwn", System.Type.EmptyTypes, writer.Get("ballSync")).result)));
            foreach (var way in new[] { falling.ifFalse, half.ifFalse, crashed }) writer.Flow(way, won.enter);
            TimedGame.Win(writer, won.ifTrue);
        }

        static void SoundOfChain(GraphWriter writer, ControlOutput from)
        {
            const float silentPace = 0.3f, loudPace = 3f, jump = 1.5f, easePerSecond = 2f;
            var spot = writer.Read(typeof(Transform), "position", writer.Read(typeof(GameObject), "transform", writer.Get("ball")));
            writer.InOrder(from, writer.Set("pace", SoundGraphs.PaceOf(writer, writer.Less(spot, writer.Get("was")), jump)), writer.Set("was", spot),
                SoundGraphs.Ease(writer, "swing", SoundGraphs.Mix(writer, 0f, WorldSound.ChainSwing.Volume, SoundGraphs.Share(writer, silentPace, loudPace, writer.Length(writer.Get("pace")))), easePerSecond),
                SoundGraphs.Volume(writer, "chainSound", writer.Get("swing")));
        }
    }
}
