using System.Linq;
using AltspaceVRKit.SceneColliders;
using BS;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // One-seat carts that drive on the flat and up slopes. All share one mesh, material and graph; what tells them apart is in their variables.
    public static class HillCart
    {
        const string Model = "HillCart", FarModel = "HillCartFar";
        // page/src/vehicles.ts lists the same names.
        public static readonly string[] Names = { "HillCart", "HillCart2", "HillCart3", "HillCart4" };
        // Two in each half of the road, in its middle, noses down the road: a rider gets off on either side, and a lap passes between them.
        static readonly Vector3[] Spots = { new Vector3(36.8f, 0f, 87f), new Vector3(36.8f, 0f, 91f), new Vector3(32.4f, 0f, 87f), new Vector3(32.4f, 0f, 91f) };
        const float Facing = 90f;
        // About 15 m away on a Quest.
        const float FarFromHeight = 0.06f;
        // A label can't be read from further away: about 10 m on a Quest.
        const float LabelFromHeight = 0.045f;
        // About 40 m on a Quest.
        const float LampsFromHeight = 0.011f;
        // About 60 m.
        const float ShadowFromHeight = 0.0075f;
        const float ShadeDepth = 3f;
        const int HandLayer = 24;
        const float WheelRadius = 0.16f, AxleAlong = 0.42f, Floor = 0.3f;

        internal const float TopSpeed = 3f, BurstSpeed = 7.5f;
        const float BackSpeed = 1.5f, Push = 3.5f, Brake = 12f, SideHold = 12f, StandTurn = 0.9f, TightestTurn = 1.5f, TurnGrip = 5f;
        const float ProbeHeight = 0.6f, ProbeReach = 1f;

        [MenuItem("Tools/Test Field/Experiments/Refresh Cart Graph")]
        public static void Refresh() => Graph();

        // Parks the carts that are missing and puts each home on its own spot.
        public static void ParkAll(Transform root)
        {
            for (var index = 0; index < Names.Length; index++)
            {
                if (root.Find(Names[index]) == null) Park(root, Names[index], Spots[index]);
                foreach (var place in new[] { Names[index], Names[index] + "Home" }) root.Find(place).SetLocalPositionAndRotation(Spots[index], Quaternion.Euler(0f, Facing, 0f));
            }
            FitAll();
        }

        [MenuItem("Tools/Test Field/Experiments/Park Carts")]
        public static void ParkInScene()
        {
            var root = GameObject.Find("CartTrial").transform;
            ParkAll(root);
            CartTrial.NoticeCarts(root.Find("Game").GetComponent<Variables>().declarations);
        }

        // What every cart in the scene has besides its body and drive.
        [MenuItem("Tools/Test Field/Experiments/Fit Carts")]
        public static void FitAll()
        {
            WorldSound.ImportAll();
            ScriptGraphAsset horn = CartHorn.Graph(), lamps = CartLamps.Graph(), dash = CartDash.Graph();
            foreach (var cart in All())
            {
                Mounts.NameCalls(cart);
                Shape(cart.GetComponent<CapsuleCollider>());
                if (cart.transform.Find("Look/HillCartMark") == null) BrandMarks.OnVehicle($"CartTrial/{cart.name}/Look");
                CartHorn.Fit(cart, horn);
                CartLamps.Fit(cart, lamps);
                CartDash.Fit(cart, dash);
                LayShadow(cart.transform.Find("Look"));
                FitLevels(cart);
                EditorUtility.SetDirty(cart);
            }
            VehicleSounds.Fit();
            HitSounds.Fit(All().Select(cart => cart.GetComponent<Rigidbody>()));
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        // Past the near level one simple part stands for the body, the axles, the mark and the dash.
        public static void FitLevels(GameObject cart)
        {
            var look = cart.transform.Find("Look");
            var far = look.Find(FarModel);
            if (far == null) far = VehicleModels.Part(look, Model, FarModel, FarModel);
            var near = new[] { "HillCartBody", "Front axle", "Rear axle", "HillCartMark", CartDash.Name }.Select(look.Find).Where(part => part != null)
                .SelectMany(part => part.GetComponentsInChildren<Renderer>(true)).Where(part => !CastsFromAfar(part)).ToArray();
            VehicleModels.SetLevels(look, FarFromHeight, near, far);

            var label = look.Find("Label").gameObject;
            HideFrom(label, LabelFromHeight, label.GetComponent<Renderer>());
            var shadow = look.Find(OutlineShadows.Name).gameObject;
            HideFrom(shadow, ShadowFromHeight, shadow.GetComponent<Renderer>());
            HideFrom(cart.transform.Find("Headlights").gameObject, LampsFromHeight, look.Find("HillCartLampGlow").GetComponent<Renderer>(), cart.transform.Find("Headlights/Road light").GetComponent<Renderer>());
        }

        // The body's live shadow stays when the far part takes over.
        static bool CastsFromAfar(Renderer part) => part.name == LiveShadows.CasterName && part.transform.parent.name == "HillCartBody";

        // Measured as if it were a metre tall.
        static void HideFrom(GameObject holder, float height, params Renderer[] shown)
        {
            var levels = holder.TryGetComponent<LODGroup>(out var there) ? there : holder.AddComponent<LODGroup>();
            levels.SetLODs(new[] { new LOD(height, shown) });
            levels.localReferencePoint = Vector3.zero;
            levels.size = 1f;
            EditorUtility.SetDirty(levels);
        }

        public static GameObject[] All() => SoundFitter.All<BSSyncedObject>(SceneManager.GetActiveScene()).Select(sync => sync.gameObject)
            .Where(item => Names.Contains(item.name)).OrderBy(item => item.name).ToArray();

        // As long and nearly as wide as the shell, so carts meet bumper to bumper, and high enough that a slope ahead passes under it.
        static void Shape(CapsuleCollider hull)
        {
            hull.direction = 2;
            hull.radius = 0.42f;
            hull.height = 1.98f;
            hull.center = new Vector3(0f, 0.84f, 0.02f);
            // Hands are solid, and the grips lie inside the hull.
            hull.excludeLayers = 1 << HandLayer;
        }

        static void LayShadow(Transform look) => OutlineShadows.AddTo(look.gameObject, onGround: true, shadeDepth: ShadeDepth);

        static void Park(Transform root, string name, Vector3 spot)
        {
            var cart = Mounts.Body(root, name, spot, RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ);
            var variables = cart.GetComponent<Variables>().declarations;
            // A round foot rides up a rise; the body itself is carried clear of the slope ahead.
            var foot = cart.AddComponent<SphereCollider>();
            foot.radius = 0.3f;
            foot.center = Vector3.up * foot.radius;
            var hull = cart.AddComponent<CapsuleCollider>();
            Shape(hull);
            foot.sharedMaterial = hull.sharedMaterial = Mounts.Sliding();

            // Leans with the ground while the body stays upright.
            var look = ExperimentParts.Child(cart.transform, "Look", Vector3.zero).transform;
            VehicleModels.Part(look, Model, "HillCartBody");
            var axles = new[] { AxleAlong, -AxleAlong }.Select((along, index) =>
            {
                var axle = VehicleModels.Part(look, Model, "HillCartAxle");
                axle.name = index == 0 ? "Front axle" : "Rear axle";
                axle.localPosition = new Vector3(0f, WheelRadius, along);
                return axle;
            }).ToArray();
            LayShadow(look);

            RiderPost.Fit(look, variables, Model, name, Floor, new Vector3(-1f, 0.05f, 0f), new Pose(new Vector3(-0.35f, 0.545f, -0.02f), Quaternion.Euler(6.5f, 90f, 0f)));

            variables.Set("look", look);
            variables.Set("frontAxle", axles[0]);
            variables.Set("rearAxle", axles[1]);
            foreach (var place in new[] { "normal", "ahead", "front", "rear", "lastSpot" }) variables.Set(place, place == "normal" ? Vector3.up : Vector3.zero);
            variables.Set("grounded", false);
            variables.Set("wanted", 0f);
            variables.Set("travelled", 0f);
            var machine = cart.AddComponent<ScriptMachine>();
            machine.nest.source = GraphSource.Macro;
            machine.nest.macro = Graph();
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/HillCart.asset");
            Mounts.WriteRide(writer);
            Drive(writer);
            Follow(writer);
            return writer.Save();
        }

        static InvokeMember GroundUnder(GraphWriter writer, float along)
        {
            var from = writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(Vector3) }, writer.Get("root"), new Vector3(0f, ProbeHeight, along)).result;
            return writer.Ray(from, Vector3.down, writer.Times(Mounts.Scale(writer), ProbeReach), 1 << ColliderRoles.LayerOf(ColliderRole.Floor));
        }

        // Drives along the ground it stands on, with gravity's pull along the slope held off.
        static void Drive(GraphWriter writer)
        {
            var step = writer.Add(new FixedUpdate());
            var driven = writer.When(Mounts.IsDriven(writer));
            writer.Flow(step.trigger, driven.enter);
            var ground = GroundUnder(writer, 0f);
            var pull = Mounts.Forward(writer);
            ValueOutput body = writer.Get("body"), root = writer.Get("root");
            var forward = writer.Read(typeof(Transform), "forward", root);
            var right = writer.Read(typeof(Transform), "right", root);
            var speed = writer.Read(typeof(Rigidbody), "linearVelocity", body);
            var ready = writer.InOrder(driven.ifTrue, ground, writer.Set("grounded", ground.result),
                writer.Set("normal", writer.Choose(ground.result, writer.Read(typeof(RaycastHit), "normal", ground.outputParameters[2]), Vector3.up)),
                writer.Set("ahead", writer.Read(typeof(Vector3), "normalized", OnGround(forward))),
                writer.Set("wanted", writer.Product(pull, writer.Choose(writer.IsMore(pull, 0f), writer.Choose(Mounts.SpeedingUp(writer), BurstSpeed, TopSpeed), BackSpeed))));

            var perSecond = writer.Over(1f, writer.Read(typeof(Time), "fixedDeltaTime"));
            var ahead = writer.Get("ahead");
            var drive = Limited(writer.Product(writer.Subtract(writer.Get("wanted"), writer.Dot(speed, ahead)), perSecond), writer.Choose(Mounts.Braking(writer), Brake, Push));
            // On the level axis only, so it never works against the climb.
            var grip = Limited(writer.Product(writer.Subtract(0f, writer.Dot(speed, right)), perSecond), writer.Choose(writer.Get("grounded"), SideHold, 0f));
            var hold = writer.Scaled(OnGround(writer.Read(typeof(Physics), "gravity")), -1f);
            var push = writer.Choose(writer.Get("grounded"), writer.Sum(writer.Scaled(ahead, drive), writer.Scaled(right, grip), hold), Vector3.zero);
            var pace = Mounts.Size(writer, writer.Dot(speed, ahead));
            var tight = Larger(writer.Over(pace, TightestTurn), StandTurn);
            var most = writer.Over(TurnGrip, Larger(pace, 0.1f));
            var rate = writer.Call(typeof(Mathf), "Min", new[] { typeof(float), typeof(float) }, null, tight, most).result;
            var yaw = writer.Product(Mounts.Turn(writer), rate);
            writer.InOrder(ready,
                writer.Call(typeof(Rigidbody), "AddForce", new[] { typeof(Vector3), typeof(ForceMode) }, body, push, ForceMode.Acceleration),
                writer.Write(typeof(Rigidbody), "angularVelocity", body, writer.Scaled(Vector3.up, yaw)));

            ValueOutput OnGround(ValueOutput way) => writer.Call(typeof(Vector3), "ProjectOnPlane", new[] { typeof(Vector3), typeof(Vector3) }, null, way, writer.Get("normal")).result;
            ValueOutput Limited(ValueOutput value, ValueOutput limit) => writer.Maths("Clamp", value, writer.Times(limit, -1f), limit);
            ValueOutput Larger(ValueOutput value, float least) => writer.Call(typeof(Mathf), "Max", new[] { typeof(float), typeof(float) }, null, value, least).result;
        }

        // On every copy: both axles rest on the ground below them and roll as far as the cart has moved.
        static void Follow(GraphWriter writer)
        {
            var root = writer.Get("root");
            var spot = writer.Read(typeof(Transform), "position", root);
            var moved = writer.Less(spot, writer.Get("lastSpot"));
            var forward = writer.Read(typeof(Transform), "forward", writer.Get("look"));
            var hasMoved = writer.IsMore(writer.Length(moved), 0.0001f);
            var moves = writer.When(hasMoved);
            writer.Flow(Resting.Frames(writer, 0f, writer.Either(Mounts.IsTaken(writer, writer.Get("seat")), hasMoved)), moves.enter);
            var middle = GroundUnder(writer, 0f);
            var front = GroundUnder(writer, AxleAlong);
            var rear = GroundUnder(writer, -AxleAlong);
            var along = writer.Less(writer.Get("front"), writer.Get("rear"));
            var up = writer.Choose(middle.result, writer.Read(typeof(RaycastHit), "normal", middle.outputParameters[2]), Vector3.up);
            var lean = writer.Call(typeof(Quaternion), "LookRotation", new[] { typeof(Vector3), typeof(Vector3) }, null, along, up).result;
            var between = writer.Call(typeof(Vector3), "Lerp", new[] { typeof(Vector3), typeof(Vector3), typeof(float) }, null, writer.Get("rear"), writer.Get("front"), 0.5f).result;
            var degrees = writer.Over(writer.Times(writer.Get("travelled"), Mathf.Rad2Deg / WheelRadius), Mounts.Scale(writer));
            writer.InOrder(moves.ifTrue, writer.Set("travelled", writer.Dot(moved, forward)), middle, front, writer.Set("front", Foot(front, AxleAlong)), rear, writer.Set("rear", Foot(rear, -AxleAlong)),
                writer.Call(typeof(Transform), "SetPositionAndRotation", new[] { typeof(Vector3), typeof(Quaternion) }, writer.Get("look"), between, lean),
                Roll("frontAxle"), Roll("rearAxle"), writer.Set("lastSpot", spot));

            ValueOutput Foot(InvokeMember ray, float where) => writer.Choose(ray.result, writer.Read(typeof(RaycastHit), "point", ray.outputParameters[2]),
                writer.Call(typeof(Transform), "TransformPoint", new[] { typeof(Vector3) }, root, Vector3.forward * where).result);

            InvokeMember Roll(string axle) => writer.Call(typeof(Transform), "Rotate", new[] { typeof(Vector3), typeof(Space) }, writer.Get(axle), writer.Scaled(Vector3.right, degrees), Space.Self);
        }
    }
}
