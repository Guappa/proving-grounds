using System.Linq;
using AltspaceVRKit.SceneColliders;
using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;

namespace TestField.Building
{
    // Headlights with no live light: glowing lamp faces, and a band of light laid along the ground ahead. Whether they are lit is
    // space state, so everyone sees the same, a late joiner too. They stay as the rider leaves them and go off with the trip home.
    static class CartLamps
    {
        internal const string HolderName = "Headlights", Lit = "lit";
        const string Cart = "cart", Look = "look", Key = "key", HomeCall = "homeCall", Glow = "glow", Road = "road";
        const string Source = "lampSource", Takes = "lampTakes", SettledAt = "settledAt", Was = "was", Reach = "reach", GrippedAt = "GrippedAt", TappedAt = "TappedAt", Shines = "shines";
        // Two squeezes this quick switch the lights; a longer one only brakes.
        const float SqueezeSeconds = 0.3f, BetweenSqueezesSeconds = 0.35f, LongAgo = -100f;
        const string On = "1", Off = "0";
        const int Points = 7;
        const float Starts = 1.05f, Farthest = 7.5f, Shortest = 0.4f, FromHeight = 0.62f, NearWidth = 0.9f, FarWidth = 3.6f;
        const float ProbeAbove = 1.2f, ProbeReach = 3f, OffGround = 0.02f, Moved = 0.004f;
        const float HaloShare = 3.2f, ClickVolume = 0.25f, SettlingSeconds = 3f;

        // page/src/games.ts names the same path.
        public static void Fit(GameObject cart, ScriptGraphAsset graph)
        {
            var look = cart.transform.Find("Look");
            var holder = SoundFitter.FindOrMake(cart.transform, HolderName);
            var variables = SoundGraphs.Attach(holder.gameObject, graph);
            HandsInUse.Tell(variables);
            variables.Set(Cart, cart);
            variables.Set(Look, look);
            variables.Set(Key, $"try.lamps.{cart.name}");
            variables.Set(HomeCall, $"{cart.name}:home");
            variables.Set(Lit, false);
            variables.Set(Glow, Faces(look));
            variables.Set(Road, Band(holder));
            variables.Set(Source, WorldSound.TorchClick.SourceOn(holder, "Switch", Vector3.up * 0.8f));
            SoundGraphs.GiveTakes(variables, Takes, WorldSound.TorchClick);
            variables.Set(SettledAt, 0f);
            variables.Set(Was, Vector3.zero);
            variables.Set(Reach, Farthest);
            foreach (var side in new[] { "left", "right" })
                foreach (var when in new[] { GrippedAt, TappedAt }) variables.Set(side + when, LongAgo);
        }

        static MeshRenderer Faces(Transform look)
        {
            const string name = "HillCartLampGlow";
            var made = look.Find(name);
            if (made != null) return made.GetComponent<MeshRenderer>();
            var draft = new MeshDraft();
            foreach (var lamp in CraftSpots.Of("HillCart").lamps)
            {
                var way = lamp.way.normalized;
                var side = lamp.radius * HaloShare * 2f;
                draft.Face(lamp.at + way * 0.014f, way, Vector3.ProjectOnPlane(Vector3.up, way).normalized, side, side, new Rect(0f, 0f, 1f, 1f));
            }
            var renderer = ExperimentParts.Part(look, name, draft, ExperimentParts.MaterialOnce("CartLampGlow", "TestField/LampGlow", _ => { }), false).GetComponent<MeshRenderer>();
            renderer.enabled = false;
            return renderer;
        }

        static LineRenderer Band(Transform holder)
        {
            var place = SoundFitter.FindOrMake(holder, "Road light");
            // The band lies across its own Z, which points up.
            place.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            if (!place.TryGetComponent<LineRenderer>(out var band)) band = place.gameObject.AddComponent<LineRenderer>();
            band.useWorldSpace = true;
            band.alignment = LineAlignment.TransformZ;
            band.textureMode = LineTextureMode.Stretch;
            band.positionCount = Points;
            band.SetPositions(Enumerable.Range(0, Points).Select(point => holder.position + holder.forward * Along(point, Farthest)).ToArray());
            band.widthCurve = AnimationCurve.Linear(0f, NearWidth, 1f, FarWidth);
            band.sharedMaterial = ExperimentParts.MaterialOnce("CartRoadLight", "TestField/RoadLight", _ => { });
            band.shadowCastingMode = ShadowCastingMode.Off;
            band.receiveShadows = false;
            band.lightProbeUsage = LightProbeUsage.Off;
            band.reflectionProbeUsage = ReflectionProbeUsage.Off;
            band.enabled = false;
            return band;
        }

        static float Along(int point, float reach) => Mathf.Lerp(Starts, reach, point / (Points - 1f));

        public static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/CartLamps.asset");
            var now = SoundGraphs.Now(writer);
            writer.InOrder(writer.Add(new Start()).trigger, writer.Set(SettledAt, writer.Plus(now, SettlingSeconds)));
            HearSwitch(writer, now);
            Show(writer, now);
            LayBand(writer);
            return writer.Save();
        }

        static void HearSwitch(GraphWriter writer, ValueOutput now)
        {
            var riding = writer.GetFrom(writer.Get(Cart), "riding");
            var turn = TimedGame.StoreAt(writer, writer.Get(Key), writer.Choose(writer.Get(Lit), Off, On));
            var key = writer.When(riding);
            writer.Flow(Mounts.HearId(writer, "Ride:lights").trigger, key.enter);
            writer.InOrder(key.ifTrue, turn);

            var pressed = writer.Add(new OnControllerButtonPressed());
            foreach (var (side, way) in GripsByHand(pressed.trigger, pressed.buttonType, pressed.handSide)) writer.InOrder(way, writer.Set(side + GrippedAt, now));
            var released = writer.Add(new OnControllerButtonReleased());
            foreach (var (side, way) in GripsByHand(released.trigger, released.buttonType, released.handSide))
            {
                var quick = writer.When(writer.IsMore(SqueezeSeconds, writer.Subtract(now, writer.Get(side + GrippedAt))));
                writer.Flow(way, quick.enter);
                writer.InOrder(quick.ifFalse, writer.Set(side + TappedAt, LongAgo));
                var second = writer.When(writer.IsMore(BetweenSqueezesSeconds, writer.Subtract(writer.Get(side + GrippedAt), writer.Get(side + TappedAt))));
                HandsInUse.WhenNoGun(writer, quick.ifTrue, second.enter, side);
                writer.InOrder(second.ifFalse, writer.Set(side + TappedAt, now));
                writer.Flow(writer.InOrder(second.ifTrue, writer.Set(side + TappedAt, LongAgo)), turn.controlInputs[0]);
            }

            // The host's page alone sends a cart home.
            writer.InOrder(Mounts.HearId(writer, writer.Get(HomeCall)).trigger, TimedGame.StoreAt(writer, writer.Get(Key), Off));

            (string Hand, ControlOutput Way)[] GripsByHand(ControlOutput from, ValueOutput button, ValueOutput hand)
            {
                var grip = writer.When(writer.Both(riding, writer.IsSame(button, (int)ButtonType.GRIP)));
                writer.Flow(from, grip.enter);
                return Mounts.Sides(writer, grip.ifTrue, hand);
            }
        }

        static void Show(GraphWriter writer, ValueOutput now)
        {
            var (from, value) = TimedGame.ChangedAt(writer, writer.Get(Key));
            var lit = writer.IsSame(value, On);
            var changes = writer.When(writer.Either(writer.Both(lit, writer.Not(writer.Get(Lit))), writer.Both(writer.Get(Lit), writer.Not(lit))));
            writer.Flow(from, changes.enter);
            var heard = writer.When(writer.IsMore(now, writer.Get(SettledAt)));
            writer.Flow(writer.InOrder(changes.ifTrue, writer.Set(Lit, lit), Resting.Begin(writer, Shines), writer.Set(Was, Vector3.zero),
                writer.Write(typeof(Renderer), "enabled", writer.Get(Glow), writer.Get(Lit)), writer.Write(typeof(Renderer), "enabled", writer.Get(Road), writer.Get(Lit))), heard.enter);
            SoundGraphs.Play(writer, heard.ifTrue, Source, Takes, ClickVolume);
        }

        // On every copy, and only while the cart moves with its lamps lit. A wall ahead shortens the band.
        static void LayBand(GraphWriter writer)
        {
            var look = writer.Get(Look);
            var farEnd = InFront(0f, Farthest);
            var moved = writer.When(writer.IsMore(writer.Length(writer.Less(farEnd, writer.Get(Was))), Moved));
            writer.Flow(Resting.FramesWhile(writer, Shines, writer.Get(Lit)), moved.enter);
            var wall = writer.Ray(InFront(FromHeight, Starts), writer.Read(typeof(Transform), "forward", look), Farthest - Starts, 1 << ColliderRoles.LayerOf(ColliderRole.Wall));
            var open = writer.Choose(wall.result, writer.Maths("Max", writer.Read(typeof(RaycastHit), "distance", wall.outputParameters[2]), Shortest), Farthest - Starts);
            var from = writer.InOrder(moved.ifTrue, writer.Set(Was, farEnd), wall, writer.Set(Reach, writer.Plus(open, Starts)));
            for (var point = 0; point < Points; point++)
            {
                var share = point / (Points - 1f);
                var along = writer.Plus(writer.Times(writer.Get(Reach), share), Starts * (1f - share));
                var over = writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(float), typeof(float), typeof(float) }, look, 0f, ProbeAbove, along).result;
                var ground = writer.RayDown(over, ProbeReach, 1 << ColliderRoles.LayerOf(ColliderRole.Floor));
                var level = writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(float), typeof(float), typeof(float) }, look, 0f, 0f, along).result;
                var laid = writer.Sum(writer.Choose(ground.result, writer.Read(typeof(RaycastHit), "point", ground.outputParameters[2]), level), Vector3.up * OffGround);
                from = writer.InOrder(from, ground, writer.Call(typeof(LineRenderer), "SetPosition", new[] { typeof(int), typeof(Vector3) }, writer.Get(Road), point, laid));
            }

            ValueOutput InFront(float height, float along) =>
                writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(Vector3) }, look, new Vector3(0f, height, along)).result;
        }
    }
}
