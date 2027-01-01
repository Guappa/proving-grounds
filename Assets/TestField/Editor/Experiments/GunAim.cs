using System;
using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TestField.Building
{
    // Where a held gun shoots, for every gun alike: along the barrel in a headset, at the middle of the view on a flat screen. Turns the gun's look there and draws the holder's aiming line.
    static class GunAim
    {
        internal const string Name = "Aim", On = "gunAim", End = "end", Markless = "markless", Teleports = "teleports";
        const string Muzzle = "muzzle", Aims = "aims", Held = "held", IsLeft = "isLeft", Turned = "turned", Away = "away", Meets = "meets", Normal = "normal", Line = "line", Mark = "mark", Body = "body", Reach = "reach", SeesPlayers = "seesPlayers", From = "from", Along = "along", Wanted = "wanted", Length = "length";
        // The barrel turns to a spot no nearer than this, or it would point across the view at what stands right before the player.
        const float NearestSpot = 0.8f, MostTurn = 25f, TurnsPerSecond = 16f;
        // page/src/teleportAim.ts tells it, as the line would read as the teleport's own arc.
        const string TeleportMessage = "GunAim:teleport";
        const float ShortestLine = 0.05f, LongestBeam = 60f, MarkSize = 0.022f, MarkGrows = 0.008f, OffSurface = 0.004f;
        // A place is told in millimetres, moved up so that all of the world has six digits.
        internal const float PlaceStart = 500000f, PerUnit = 1000f;
        internal const int PlaceDigits = 6, SpotLength = 3 * PlaceDigits;

        [MenuItem("Tools/Test Field/Experiments/Fit Gun Aim")]
        internal static void FitAll()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before fitting the guns' aim: changes made while playing are thrown away.");
            PhaserRange.FitAim();
            Latchkey.FitAim();
            FrostGun.FitAim();
            Resizer.FitAim();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        // Whatever `parts` names turns with the barrel, about the middle of the grip. `under` is what the gun's look hangs on. A gun without a `look` has no aiming line.
        internal static void Fit(Transform gun, Transform under, Vector3 grip, Transform muzzle, float reach, bool seesPlayers, Material look, bool hasMark, params Transform[] parts)
        {
            var aim = under.Find(Name) ?? ExperimentParts.Child(under, Name, under.InverseTransformPoint(gun.TransformPoint(grip))).transform;
            aim.localRotation = Quaternion.identity;
            foreach (var part in parts) part.SetParent(aim, true);
            if (aim.TryGetComponent<ScriptMachine>(out var old)) UnityEngine.Object.DestroyImmediate(old);

            var hasLine = look != null;
            if (aim.TryGetComponent<Variables>(out var kept)) kept.declarations.Clear();
            var variables = ExperimentParts.Run(aim.gameObject, hasLine ? Graph() : LinelessGraph());
            variables.Set(PhaserGun.HeadsetGrip, gun.Find(GunGrips.Headset).gameObject);
            variables.Set(PhaserGun.FlatScreenGrip, gun.Find(GunGrips.FlatScreen).gameObject);
            variables.Set(Body, gun.GetComponent<Rigidbody>());
            variables.Set(Muzzle, muzzle);
            if (hasLine)
            {
                variables.Set(Line, AimLook.Show(aim, "Line", AimLook.Line(), look));
                variables.Set(Mark, AimLook.Show(aim, "Mark", AimLook.Cross(), look));
            }
            else foreach (var name in new[] { "Line", "Mark" }) if (aim.Find(name) is Transform left) UnityEngine.Object.DestroyImmediate(left.gameObject);
            variables.Set(Reach, reach);
            variables.Set(SeesPlayers, seesPlayers);
            foreach (var flag in new[] { Aims, Held, IsLeft, Turned, Meets, Teleports }) variables.Set(flag, false);
            variables.Set(Markless, !hasMark);
            foreach (var place in new[] { End, Normal, From, Along }) variables.Set(place, Vector3.up);
            foreach (var distance in new[] { Away, Length }) variables.Set(distance, reach);
            variables.Set(Wanted, Quaternion.identity);
            Variables.Object(gun.gameObject).Set(On, aim.gameObject);
        }

        internal static Transform[] Parts(Transform gun, params string[] names) => Array.ConvertAll(names, name => Part(gun, name));

        internal static Transform Part(Transform gun, string name) => gun.Find($"{Name}/{name}") ?? gun.Find(name);

        // Where a shot starts and which way it goes, for a gun's own graph as for the line. `aim` is the object the aim runs on, null for its own graph.
        internal static (ValueOutput from, ValueOutput along) Sight(GraphWriter writer, ValueOutput aim = null)
        {
            ValueOutput Own(string name) => aim == null ? writer.Get(name) : writer.Get(name, aim);
            var head = writer.Add(new GetLocalUserState());
            var look = writer.Call(typeof(Quaternion), "op_Multiply", new[] { typeof(Quaternion), typeof(Vector3) }, null, head.userRotation, Vector3.forward).result;
            var barrel = writer.Read(typeof(Transform), "forward", aim == null ? null : writer.Read(typeof(GameObject), "transform", aim));
            return (writer.Choose(Own(Aims), head.userPosition, writer.Read(typeof(Transform), "position", Own(Muzzle))), writer.Choose(Own(Aims), look, barrel));
        }

        // The nearest solid thing on the line.
        internal static (ControlInput enter, ControlOutput met, ControlOutput open, InvokeMember ray) Solid(GraphWriter writer, ValueOutput from, ValueOutput along, object reach) =>
            Cast(writer, from, along, reach, PhaserGraphs.Solid, QueryTriggerInteraction.Ignore);

        // Another player nearer than `reach` on the line.
        internal static (ControlInput enter, ControlOutput met, ControlOutput open, InvokeMember ray, UserFromCollider who) Player(GraphWriter writer, ValueOutput from, ValueOutput along, object reach)
        {
            var (enter, met, open, ray) = Cast(writer, from, along, reach, PhaserGraphs.Pointer, QueryTriggerInteraction.Collide);
            var who = writer.Add(new UserFromCollider());
            writer.Feed(writer.Read(typeof(RaycastHit), "collider", ray.outputParameters[2]), who.collider);
            var isOther = writer.When(writer.Both(who.isUser, writer.Not(who.isLocalUser)));
            writer.Flow(met, isOther.enter);
            return (enter, isOther.ifTrue, Resting.Joined(writer, open, isOther.ifFalse), ray, who);
        }

        static (ControlInput enter, ControlOutput met, ControlOutput open, InvokeMember ray) Cast(GraphWriter writer, ValueOutput from, ValueOutput along, object reach, int layers, QueryTriggerInteraction triggers)
        {
            var ray = PhaserGraphs.Ray(writer, from, along, reach, layers, triggers);
            var hit = writer.When(ray.result);
            writer.Flow(ray.exit, hit.enter);
            return (ray.enter, hit.ifTrue, hit.ifFalse, ray);
        }

        internal static ValueOutput Reached(GraphWriter writer, ValueOutput from, ValueOutput along, ValueOutput reach) => writer.Sum(from, writer.Scaled(along, reach));

        // A beam from the muzzle to the spot the shot was told to reach, on every player's copy, whichever way that copy's barrel points.
        internal static Unit[] Stretch(GraphWriter writer, ValueOutput beam, ValueOutput end, float thickness, ValueOutput share)
        {
            var span = writer.Less(end, writer.Read(typeof(Transform), "position", beam));
            var length = writer.Maths("Min", writer.Length(span), LongestBeam);
            return new Unit[]
            {
                writer.Write(typeof(Transform), "rotation", beam, Facing(writer, span)),
                writer.Write(typeof(Transform), "localScale", beam, writer.Sum(writer.Scaled(new Vector3(thickness, thickness, 0f), share), writer.Scaled(Vector3.forward, length))),
            };
        }

        internal static ValueOutput Digits(GraphWriter writer, ValueOutput number) =>
            writer.Reading("", writer.Maths("Clamp", writer.Plus(writer.Times(number, PerUnit), PlaceStart), 100000f, 999999f), "");

        internal static ValueOutput Told(GraphWriter writer, ValueOutput spot) =>
            TimedGame.Joined(writer, TimedGame.Joined(writer, Digits(writer, writer.Read(typeof(Vector3), "x", spot)), Digits(writer, writer.Read(typeof(Vector3), "y", spot))), Digits(writer, writer.Read(typeof(Vector3), "z", spot)));

        internal static ValueOutput Heard(GraphWriter writer, ValueOutput words, int start)
        {
            ValueOutput Read(int which) => writer.Times(writer.Subtract(TimedGame.Number(writer, TimedGame.Part(writer, words, start + which * PlaceDigits, PlaceDigits)), PlaceStart), 1f / PerUnit);
            return writer.Sum(writer.Scaled(Vector3.right, Read(0)), writer.Scaled(Vector3.up, Read(1)), writer.Scaled(Vector3.forward, Read(2)));
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/GunAim.asset");
            Hold(writer);
            HearTeleport(writer);
            // After the hand and the head have moved, so that the line is drawn from where they are.
            var frame = Resting.Ticks(writer, writer.Add(new LateUpdate()).trigger, 0f, writer.Either(writer.Get(Held), writer.Get(Turned)));
            // A value read twice is worked out twice, so what several steps share is kept.
            var sight = Sight(writer);
            var (from, along) = (writer.Get(From), writer.Get(Along));
            var held = writer.When(writer.Get(Held));
            writer.Flow(frame, held.enter);
            var seen = See(writer, writer.InOrder(held.ifTrue, writer.Set(From, sight.from), writer.Set(Along, sight.along)), from, along);
            var turns = writer.When(writer.Either(writer.Get(Aims), writer.Get(Turned)));
            writer.Flow(Resting.Joined(writer, seen, held.ifFalse), turns.enter);
            Draw(writer, Resting.Joined(writer, Turn(writer, turns.ifTrue, from, along), turns.ifFalse));
            return writer.Save();
        }

        // It looks for its spot on a flat screen alone: in a headset such a gun points where the hand does and has nothing to draw.
        static ScriptGraphAsset LinelessGraph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/GunAimLineless.asset");
            Hold(writer);
            var frame = Resting.Ticks(writer, writer.Add(new LateUpdate()).trigger, 0f, writer.Either(writer.Get(Held), writer.Get(Turned)));
            var sight = Sight(writer);
            var (from, along) = (writer.Get(From), writer.Get(Along));
            var aims = writer.When(writer.Get(Aims));
            writer.Flow(frame, aims.enter);
            var seen = See(writer, writer.InOrder(aims.ifTrue, writer.Set(From, sight.from), writer.Set(Along, sight.along)), from, along);
            var turns = writer.When(writer.Either(writer.Get(Aims), writer.Get(Turned)));
            writer.Flow(Resting.Joined(writer, seen, aims.ifFalse), turns.enter);
            Turn(writer, turns.ifTrue, from, along);
            return writer.Save();
        }

        static void Hold(GraphWriter writer)
        {
            foreach (var grip in new[] { PhaserGun.HeadsetGrip, PhaserGun.FlatScreenGrip })
            {
                var grabbed = writer.Add(new OnGrab());
                writer.Feed(writer.Get(grip), grabbed.banterHeldEvents);
                writer.InOrder(grabbed.trigger, writer.Set(Held, true), writer.Set(IsLeft, grabbed.isLeft), writer.Set(Aims, grip == PhaserGun.FlatScreenGrip), Resting.Wake(writer));
                var released = writer.Add(new OnRelease());
                writer.Feed(writer.Get(grip), released.banterHeldEvents);
                // Passing it from hand to hand grabs before it lets go.
                var last = writer.When(writer.IsSame(released.isLeft, writer.Get(IsLeft)));
                writer.Flow(released.trigger, last.enter);
                writer.InOrder(last.ifTrue, writer.Set(Held, false), writer.Set(Aims, false), writer.Set(Turned, true), Resting.Wake(writer));
            }
        }

        static void HearTeleport(GraphWriter writer)
        {
            var told = writer.Add(new OnJsReturnValue());
            told.id.SetDefaultValue(TeleportMessage);
            writer.Flow(told.trigger, writer.Set(Teleports, writer.IsSame(told.result, "1")).assign);
        }

        static ControlOutput See(GraphWriter writer, ControlOutput start, ValueOutput from, ValueOutput along)
        {
            var solid = Solid(writer, from, along, writer.Get(Reach));
            writer.Flow(start, solid.enter);
            var isItself = writer.When(writer.IsSame(writer.Read(typeof(RaycastHit), "rigidbody", solid.ray.outputParameters[2]), writer.Get(Body)));
            writer.Flow(solid.met, isItself.enter);
            Unit[] Note(InvokeMember ray) => new Unit[]
            {
                writer.Set(Meets, true), writer.Set(Away, writer.Read(typeof(RaycastHit), "distance", ray.outputParameters[2])), writer.Set(Normal, writer.Read(typeof(RaycastHit), "normal", ray.outputParameters[2])),
            };
            var seen = Resting.Joined(writer, isItself.ifTrue, writer.InOrder(isItself.ifFalse, Note(solid.ray)), writer.InOrder(solid.open, writer.Set(Meets, false), writer.Set(Away, writer.Get(Reach))));
            var looks = writer.When(writer.Get(SeesPlayers));
            writer.Flow(seen, looks.enter);
            var player = Player(writer, from, along, writer.Get(Away));
            writer.Flow(looks.ifTrue, player.enter);
            var last = Resting.Joined(writer, looks.ifFalse, writer.InOrder(player.met, Note(player.ray)), player.open);
            return writer.InOrder(last, writer.Set(End, Reached(writer, from, along, writer.Get(Away))));
        }

        static ControlOutput Turn(GraphWriter writer, ControlOutput start, ValueOutput from, ValueOutput along)
        {
            var itself = writer.Read(typeof(Component), "transform");
            var straight = writer.Read(typeof(Quaternion), "identity");
            ValueOutput Between(string name, ValueOutput first, ValueOutput second, ValueOutput amount) =>
                writer.Call(typeof(Quaternion), name, new[] { typeof(Quaternion), typeof(Quaternion), typeof(float) }, null, first, second, amount).result;
            ValueOutput Angle(ValueOutput first, ValueOutput second) => writer.Call(typeof(Quaternion), "Angle", new[] { typeof(Quaternion), typeof(Quaternion) }, null, first, second).result;

            var spot = Reached(writer, from, along, writer.Maths("Max", writer.Get(Away), NearestSpot));
            var way = writer.Call(typeof(Transform), "InverseTransformDirection", new[] { typeof(Vector3) }, writer.Read(typeof(Transform), "parent", itself), writer.Less(spot, writer.Read(typeof(Transform), "position", writer.Get(Muzzle)))).result;
            var most = writer.Add(new Literal(typeof(float), MostTurn)).output;
            var turn = writer.Choose(writer.Get(Aims), Between("RotateTowards", straight, Facing(writer, way), most), straight);
            var wanted = writer.Get(Wanted);
            var now = writer.Read(typeof(Transform), "localRotation", itself);
            var share = writer.Subtract(1f, writer.Maths("Exp", writer.Times(writer.Read(typeof(Time), "deltaTime"), -TurnsPerSecond)));
            var next = writer.Choose(writer.IsMore(Angle(now, wanted), 0f), Between("Slerp", now, wanted, share), wanted);
            return writer.InOrder(start, writer.Set(Wanted, turn), writer.Write(typeof(Transform), "localRotation", itself, next), writer.Set(Turned, writer.IsMore(Angle(now, straight), 0f)));
        }

        static void Draw(GraphWriter writer, ControlOutput start)
        {
            var line = writer.Get(Line);
            var mark = writer.Get(Mark);
            var muzzle = writer.Read(typeof(Transform), "position", writer.Get(Muzzle));
            var span = writer.Less(writer.Get(End), muzzle);
            var length = writer.Get(Length);
            var shown = writer.Both(writer.Get(Held), writer.Not(writer.Get(Teleports)));
            var marks = writer.Both(shown, writer.Both(writer.Get(Meets), writer.Not(writer.Get(Markless))));
            var shows = writer.When(shown);
            writer.Flow(writer.InOrder(start, writer.Set(Length, writer.Length(span)),
                writer.Write(typeof(Renderer), "enabled", line, writer.Both(shown, writer.IsMore(length, ShortestLine))),
                writer.Write(typeof(Renderer), "enabled", mark, marks)), shows.enter);
            var lineAt = writer.Read(typeof(Component), "transform", line);
            var markAt = writer.Read(typeof(Component), "transform", mark);
            var normal = writer.Get(Normal);
            var marked = writer.When(marks);
            writer.Flow(writer.InOrder(shows.ifTrue,
                Put(writer, lineAt, muzzle, Facing(writer, span)),
                writer.Write(typeof(Transform), "localScale", lineAt, writer.Sum(new Vector3(1f, 1f, 0f), writer.Scaled(Vector3.forward, length)))), marked.enter);
            writer.InOrder(marked.ifTrue,
                Put(writer, markAt, writer.Sum(writer.Get(End), writer.Scaled(normal, OffSurface)), Facing(writer, normal)),
                writer.Write(typeof(Transform), "localScale", markAt, writer.Scaled(Vector3.one, writer.Plus(writer.Times(writer.Get(Away), MarkGrows), MarkSize))));
        }

        internal static InvokeMember Put(GraphWriter writer, ValueOutput thing, ValueOutput spot, ValueOutput turn) =>
            writer.Call(typeof(Transform), "SetPositionAndRotation", new[] { typeof(Vector3), typeof(Quaternion) }, thing, spot, turn);

        static ValueOutput Facing(GraphWriter writer, ValueOutput way) => writer.Call(typeof(Quaternion), "LookRotation", new[] { typeof(Vector3) }, null, way).result;
    }
}
